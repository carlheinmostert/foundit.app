using System.Globalization;
using FoundIt.Api.Data;
using FoundIt.Shared.Models.Entities;
using Microsoft.EntityFrameworkCore;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace FoundIt.Api.Services;

public sealed class InvoiceService(
    AppDbContext db,
    IFileStorageService fileStorage,
    ILogger<InvoiceService> logger) : IInvoiceService
{
    private const decimal VatRate = 0.15m;

    public async Task CreateInvoiceAsync(Guid orderId)
    {
        var existing = await db.Invoices.AnyAsync(i => i.OrderId == orderId);
        if (existing) return;

        var order = await db.Orders
            .Include(o => o.OrderItems)
            .Include(o => o.Account)
            .FirstOrDefaultAsync(o => o.Id == orderId);

        if (order is null) return;

        var subtotal = order.OrderItems.Sum(oi => oi.Quantity * oi.UnitPrice);
        var vat = Math.Round(subtotal * VatRate, 2);
        var total = subtotal + vat;

        var today = DateTime.UtcNow.ToString("yyyyMMdd");
        var count = await db.Invoices.CountAsync(i => i.InvoiceNumber.StartsWith($"FI-{today}"));
        var invoiceNumber = $"FI-{today}-{(count + 1):D3}";

        // Generate PDF
        string? pdfUrl = null;
        try
        {
            pdfUrl = await GeneratePdfAsync(invoiceNumber, order, subtotal, vat, total);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Failed to generate PDF for invoice {InvoiceNumber}", invoiceNumber);
        }

        var invoice = new Invoice
        {
            Id = Guid.NewGuid(),
            OrderId = orderId,
            InvoiceNumber = invoiceNumber,
            SubTotal = subtotal,
            VatAmount = vat,
            Total = total,
            PdfUrl = pdfUrl,
            IssuedAt = DateTime.UtcNow,
            CreatedAt = DateTime.UtcNow,
        };

        db.Invoices.Add(invoice);
        await db.SaveChangesAsync();

        logger.LogInformation("Invoice {InvoiceNumber} created for order {OrderId}, total R{Total:N2}, PDF: {HasPdf}",
            invoiceNumber, orderId, total, pdfUrl is not null);
    }

    public async Task CreateInvoiceForPaymentAsync(List<Guid> orderIds)
    {
        if (orderIds.Count == 0) return;

        // Check if any of these orders already have an invoice
        var existingAny = await db.Invoices.AnyAsync(i => orderIds.Contains(i.OrderId));
        if (existingAny) return;

        var orders = await db.Orders
            .Where(o => orderIds.Contains(o.Id))
            .Include(o => o.OrderItems)
            .Include(o => o.Account)
            .ToListAsync();

        if (orders.Count == 0) return;

        // Merge all items from all orders for the invoice
        var allItems = orders.SelectMany(o => o.OrderItems).ToList();
        var subtotal = allItems.Sum(oi => oi.Quantity * oi.UnitPrice);
        var vat = Math.Round(subtotal * VatRate, 2);
        var total = subtotal + vat;

        var today = DateTime.UtcNow.ToString("yyyyMMdd");
        var count = await db.Invoices.CountAsync(i => i.InvoiceNumber.StartsWith($"FI-{today}"));
        var invoiceNumber = $"FI-{today}-{(count + 1):D3}";

        // Build a virtual order with all items for PDF generation
        var primaryOrder = orders[0];
        var mergedOrder = new Order
        {
            Id = primaryOrder.Id,
            AccountId = primaryOrder.AccountId,
            Account = primaryOrder.Account,
            ShippingAddress = primaryOrder.ShippingAddress,
            OrderItems = allItems,
        };

        string? pdfUrl = null;
        try
        {
            pdfUrl = await GeneratePdfAsync(invoiceNumber, mergedOrder, subtotal, vat, total);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Failed to generate PDF for invoice {InvoiceNumber}", invoiceNumber);
        }

        // Attach invoice to the primary order
        var invoice = new Invoice
        {
            Id = Guid.NewGuid(),
            OrderId = primaryOrder.Id,
            InvoiceNumber = invoiceNumber,
            SubTotal = subtotal,
            VatAmount = vat,
            Total = total,
            PdfUrl = pdfUrl,
            IssuedAt = DateTime.UtcNow,
            CreatedAt = DateTime.UtcNow,
        };

        db.Invoices.Add(invoice);
        await db.SaveChangesAsync();

        logger.LogInformation("Invoice {InvoiceNumber} created for payment ({OrderCount} orders), total R{Total:N2}, PDF: {HasPdf}",
            invoiceNumber, orders.Count, total, pdfUrl is not null);
    }

    private static string? _logoSvg;

    private static string GetLogoSvg()
    {
        if (_logoSvg is not null) return _logoSvg;
        var logoPath = Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "Resources", "logo-inline.svg");
        if (!File.Exists(logoPath))
            logoPath = Path.Combine(AppContext.BaseDirectory, "Resources", "logo-inline.svg");
        _logoSvg = File.Exists(logoPath) ? File.ReadAllText(logoPath) : "";
        return _logoSvg;
    }

    private async Task<string> GeneratePdfAsync(string invoiceNumber, Order order, decimal subtotal, decimal vat, decimal total)
    {
        var inv = CultureInfo.InvariantCulture;
        var logoSvg = GetLogoSvg();

        // Batch-load item names, variant names, template info for descriptions
        var itemIds = order.OrderItems.Where(oi => oi.ItemId.HasValue).Select(oi => oi.ItemId!.Value).Distinct().ToList();
        var variantIds = order.OrderItems.Where(oi => oi.TagVariantId.HasValue).Select(oi => oi.TagVariantId!.Value).Distinct().ToList();
        var templateIds = order.OrderItems.Where(oi => oi.PrintTemplateId.HasValue).Select(oi => oi.PrintTemplateId!.Value).Distinct().ToList();
        var ptIds = order.OrderItems.Where(oi => oi.ProductTemplateId.HasValue).Select(oi => oi.ProductTemplateId!.Value).Distinct().ToList();
        var bundleIds = order.OrderItems.Where(oi => oi.CreditBundleId.HasValue).Select(oi => oi.CreditBundleId!.Value).Distinct().ToList();

        var items = await db.Items.Where(i => itemIds.Contains(i.Id)).Select(i => new { i.Id, i.Name }).ToDictionaryAsync(i => i.Id);
        var variants = await db.TagVariants.Where(v => variantIds.Contains(v.Id)).Select(v => new { v.Id, v.Name }).ToDictionaryAsync(v => v.Id);
        var templates = await db.PrintTemplates.Where(t => templateIds.Contains(t.Id)).Select(t => new { t.Id, t.Name, t.WidthMm, t.HeightMm }).ToDictionaryAsync(t => t.Id);
        var products = await db.ProductTemplates.Where(pt => ptIds.Contains(pt.Id))
            .Join(db.PrintProducts, pt => pt.PrintProductId, pp => pp.Id, (pt, pp) => new { pt.Id, pp.Name })
            .ToDictionaryAsync(x => x.Id);
        var bundles = await db.CreditBundles.Where(b => bundleIds.Contains(b.Id)).Select(b => new { b.Id, b.Name, b.Credits }).ToDictionaryAsync(b => b.Id);

        var doc = Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(0);
                page.DefaultTextStyle(x => x.FontSize(10).FontColor("#333333"));

                page.Header().Column(col =>
                {
                    // Navy header band — compact, vertically centered
                    col.Item().Background("#0d1f3c").PaddingHorizontal(24).PaddingVertical(14).Row(row =>
                    {
                        row.RelativeItem().AlignMiddle().Column(left =>
                        {
                            if (!string.IsNullOrEmpty(logoSvg))
                            {
                                left.Item().Height(28).Svg(logoSvg);
                            }
                            else
                            {
                                left.Item().Text("FOUNDLY").Bold().FontSize(18).FontColor("#7fff4f");
                            }
                        });
                        row.ConstantItem(160).AlignRight().AlignMiddle().Column(right =>
                        {
                            right.Item().Text("TAX INVOICE").Bold().FontSize(12).FontColor("#ffffff");
                            right.Item().Text(invoiceNumber).FontSize(9).FontColor("#8a8f9a");
                            right.Item().Text($"{DateTime.UtcNow:dd MMM yyyy}").FontSize(8).FontColor("#8a8f9a");
                        });
                    });

                    // Bill To section
                    col.Item().PaddingHorizontal(40).PaddingTop(20).Column(bill =>
                    {
                        bill.Item().Text("Bill To:").Bold().FontSize(9).FontColor("#8a8f9a");
                        bill.Item().Text(order.Account?.DisplayName ?? "Customer").Bold().FontColor("#0d1f3c");
                        bill.Item().Text(order.Account?.Email ?? "").FontSize(9).FontColor("#8a8f9a");
                        if (!string.IsNullOrEmpty(order.ShippingAddress ?? order.Account?.ShippingAddress))
                            bill.Item().Text(order.ShippingAddress ?? order.Account!.ShippingAddress!).FontSize(9).FontColor("#8a8f9a");
                    });

                    col.Item().PaddingHorizontal(40).PaddingTop(12).PaddingBottom(8).LineHorizontal(1).LineColor("#e0ddd8");
                });

                page.Content().PaddingHorizontal(40).Column(col =>
                {
                    // Table header
                    col.Item().Background("#0d1f3c").Padding(8).Row(row =>
                    {
                        row.RelativeItem(4).Text("Description").Bold().FontSize(9).FontColor("#ffffff");
                        row.ConstantItem(50).AlignCenter().Text("Qty").Bold().FontSize(9).FontColor("#ffffff");
                        row.ConstantItem(80).AlignRight().Text("Unit Price").Bold().FontSize(9).FontColor("#ffffff");
                        row.ConstantItem(80).AlignRight().Text("Total").Bold().FontSize(9).FontColor("#ffffff");
                    });

                    // Line items with 3-line descriptions matching checkout
                    var odd = false;
                    foreach (var oi in order.OrderItems)
                    {
                        odd = !odd;
                        var bg = odd ? "#f9f8f6" : "#ffffff";
                        col.Item().Background(bg).Padding(8).Row(row =>
                        {
                            row.RelativeItem(4).Column(desc =>
                            {
                                if (oi.Type == Shared.Models.Enums.OrderItemType.CreditBundle)
                                {
                                    var bName = oi.CreditBundleId.HasValue && bundles.TryGetValue(oi.CreditBundleId.Value, out var b) ? b.Name : "Credit Bundle";
                                    var bCredits = oi.CreditBundleId.HasValue && bundles.TryGetValue(oi.CreditBundleId.Value, out var b2) ? b2.Credits : 0;
                                    desc.Item().Text(bName).FontSize(9).Bold();
                                    desc.Item().Text($"{bCredits} credits").FontSize(8).FontColor("#8a8f9a");
                                }
                                else
                                {
                                    var itemName = oi.ItemId.HasValue && items.TryGetValue(oi.ItemId.Value, out var it) ? it.Name : "Item";
                                    var productName = oi.ProductTemplateId.HasValue && products.TryGetValue(oi.ProductTemplateId.Value, out var p) ? p.Name : "Print";
                                    var variantName = oi.TagVariantId.HasValue && variants.TryGetValue(oi.TagVariantId.Value, out var v) ? v.Name : "Standard";
                                    var tmpl = oi.PrintTemplateId.HasValue && templates.TryGetValue(oi.PrintTemplateId.Value, out var t) ? t : null;
                                    desc.Item().Text(itemName).FontSize(9).Bold();
                                    desc.Item().Text($"{productName} \u00B7 {variantName}").FontSize(8).FontColor("#8a8f9a");
                                    if (tmpl is not null)
                                        desc.Item().Text($"{tmpl.WidthMm}\u00D7{tmpl.HeightMm}mm").FontSize(8).FontColor("#8a8f9a");
                                }
                            });
                            row.ConstantItem(50).AlignCenter().AlignMiddle().Text(oi.Quantity.ToString()).FontSize(9);
                            row.ConstantItem(80).AlignRight().AlignMiddle().Text($"R {oi.UnitPrice.ToString("N2", inv)}").FontSize(9);
                            row.ConstantItem(80).AlignRight().AlignMiddle().Text($"R {(oi.Quantity * oi.UnitPrice).ToString("N2", inv)}").FontSize(9);
                        });
                    }

                    col.Item().PaddingTop(8).LineHorizontal(1).LineColor("#e0ddd8");

                    // Totals
                    col.Item().PaddingTop(8).AlignRight().Width(220).Column(totals =>
                    {
                        totals.Item().Row(row =>
                        {
                            row.RelativeItem().Text("Subtotal").FontSize(10).FontColor("#8a8f9a");
                            row.ConstantItem(80).AlignRight().Text($"R {subtotal.ToString("N2", inv)}").FontSize(10);
                        });
                        totals.Item().PaddingTop(4).Row(row =>
                        {
                            row.RelativeItem().Text("VAT (15%)").FontSize(10).FontColor("#8a8f9a");
                            row.ConstantItem(80).AlignRight().Text($"R {vat.ToString("N2", inv)}").FontSize(10);
                        });
                        totals.Item().PaddingTop(6).LineHorizontal(1).LineColor("#0d1f3c");
                        totals.Item().PaddingTop(6).Row(row =>
                        {
                            row.RelativeItem().Text("Total").Bold().FontSize(12).FontColor("#0d1f3c");
                            row.ConstantItem(80).AlignRight().Text($"R {total.ToString("N2", inv)}").Bold().FontSize(12).FontColor("#0d1f3c");
                        });
                    });
                });

                page.Footer().PaddingHorizontal(40).PaddingBottom(20).AlignCenter().Text(text =>
                {
                    text.Span("foundly.app").FontSize(8).FontColor("#8a8f9a");
                    text.Span(" — Thank you for your order").FontSize(8).FontColor("#8a8f9a");
                });
            });
        });

        using var stream = new MemoryStream();
        doc.GeneratePdf(stream);
        stream.Position = 0;

        var fileName = $"invoices/{invoiceNumber}.pdf";
        var url = await fileStorage.SaveAsync(stream, fileName, "application/pdf");
        return fileStorage.GetUrl(url);
    }
}
