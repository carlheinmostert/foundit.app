using FoundIt.Api.Data;
using FoundIt.Shared.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace FoundIt.Api.Services;

public sealed class InvoiceService(AppDbContext db, ILogger<InvoiceService> logger) : IInvoiceService
{
    private const decimal VatRate = 0.15m;

    public async Task CreateInvoiceAsync(Guid orderId)
    {
        // Check if invoice already exists
        var existing = await db.Invoices.AnyAsync(i => i.OrderId == orderId);
        if (existing) return;

        var order = await db.Orders
            .Include(o => o.OrderItems)
            .FirstOrDefaultAsync(o => o.Id == orderId);

        if (order is null) return;

        var subtotal = order.OrderItems.Sum(oi => oi.Quantity * oi.UnitPrice);
        var vat = Math.Round(subtotal * VatRate, 2);
        var total = subtotal + vat;

        // Generate invoice number: FI-YYYYMMDD-SEQ
        var today = DateTime.UtcNow.ToString("yyyyMMdd");
        var count = await db.Invoices.CountAsync(i => i.InvoiceNumber.StartsWith($"FI-{today}"));
        var invoiceNumber = $"FI-{today}-{(count + 1):D3}";

        var invoice = new Invoice
        {
            Id = Guid.NewGuid(),
            OrderId = orderId,
            InvoiceNumber = invoiceNumber,
            SubTotal = subtotal,
            VatAmount = vat,
            Total = total,
            IssuedAt = DateTime.UtcNow,
            CreatedAt = DateTime.UtcNow,
        };

        db.Invoices.Add(invoice);
        await db.SaveChangesAsync();

        logger.LogInformation("Invoice {InvoiceNumber} created for order {OrderId}, total R{Total:N2}",
            invoiceNumber, orderId, total);
    }
}
