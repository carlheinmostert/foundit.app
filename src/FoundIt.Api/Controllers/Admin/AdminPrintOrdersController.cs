using FoundIt.Api.Data;
using FoundIt.Shared.Helpers;
using FoundIt.Shared.Models.DTOs.Admin;
using FoundIt.Shared.Models.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FoundIt.Api.Controllers.Admin;

[ApiController, Authorize(Roles = "Admin"), Route("v1/admin/print-orders")]
public sealed class AdminPrintOrdersController(AppDbContext db) : ControllerBase
{
    private static string? ResolveItemDescription(FoundIt.Shared.Models.Entities.Item? item)
    {
        if (item is null) return null;
        var leaf = item.Categories.FirstOrDefault();
        return ItemDescriptionResolver.Resolve(
            item.Description,
            item.FamilyMember?.Name,
            leaf?.Parent?.Name,
            leaf?.Name);
    }


    /// <summary>
    /// Returns Orders grouped with their print items for fulfillment.
    /// Only returns orders that have at least one PrintOrder record.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] PrintOrderStatus? status = null)
    {
        // Load all print orders with their parent order + account + item
        var printOrders = await db.PrintOrders
            .Include(po => po.OrderItem)
                .ThenInclude(oi => oi.Order)
                    .ThenInclude(o => o.Account)
            .Include(po => po.OrderItem)
                .ThenInclude(oi => oi.Item)
                    .ThenInclude(i => i!.FamilyMember)
            .Include(po => po.OrderItem)
                .ThenInclude(oi => oi.Item)
                    .ThenInclude(i => i!.Categories)
                        .ThenInclude(c => c.Parent)
            .AsNoTracking()
            .ToListAsync();

        if (printOrders.Count == 0) return Ok(Array.Empty<FulfillmentOrderDto>());

        // Batch-load invoice numbers, variant and template names
        var orderIds = printOrders.Select(po => po.OrderItem.OrderId).Distinct().ToList();
        var invoices = await db.Invoices.Where(i => orderIds.Contains(i.OrderId))
            .Select(i => new { i.OrderId, i.InvoiceNumber, i.PdfUrl, i.Total }).ToDictionaryAsync(i => i.OrderId);

        var variantIds = printOrders.Select(po => po.OrderItem.TagVariantId).Where(v => v.HasValue).Select(v => v!.Value).Distinct().ToList();
        var templateIds = printOrders.Select(po => po.OrderItem.PrintTemplateId).Where(t => t.HasValue).Select(t => t!.Value).Distinct().ToList();
        var variants = await db.TagVariants.Where(v => variantIds.Contains(v.Id)).Select(v => new { v.Id, v.Name }).ToDictionaryAsync(v => v.Id);
        var templates = await db.PrintTemplates.Where(t => templateIds.Contains(t.Id)).Select(t => new { t.Id, t.Name }).ToDictionaryAsync(t => t.Id);

        // Group by Order and build DTOs
        var grouped = printOrders
            .GroupBy(po => po.OrderItem.OrderId)
            .Select(g =>
            {
                var items = g.OrderBy(po => po.CreatedAt).Select(po => new FulfillmentPrintItemDto
                {
                    PrintOrderId = po.Id,
                    OrderItemId = po.OrderItemId,
                    TagId = po.TagId,
                    Format = po.Format,
                    Status = po.Status.ToString(),
                    TrackingNumber = po.TrackingNumber,
                    Quantity = po.OrderItem.Quantity,
                    ItemDescription = ResolveItemDescription(po.OrderItem.Item),
                    VariantName = po.OrderItem.TagVariantId.HasValue && variants.TryGetValue(po.OrderItem.TagVariantId.Value, out var v) ? v.Name : null,
                    TemplateName = po.OrderItem.PrintTemplateId.HasValue && templates.TryGetValue(po.OrderItem.PrintTemplateId.Value, out var t) ? t.Name : null,
                }).ToList();

                var order = g.First().OrderItem.Order;
                invoices.TryGetValue(order.Id, out var invoiceInfo);

                return new FulfillmentOrderDto
                {
                    OrderId = order.Id,
                    Status = order.Status.ToString(),
                    CreatedAt = order.CreatedAt,
                    UpdatedAt = order.UpdatedAt,
                    TotalAmount = order.TotalAmount,
                    Currency = order.Currency,
                    OwnerName = order.Account.DisplayName,
                    OwnerEmail = order.Account.Email,
                    ShippingAddress = order.Account.ShippingAddress,
                    InvoiceNumber = invoiceInfo?.InvoiceNumber,
                    InvoicePdfUrl = invoiceInfo?.PdfUrl,
                    InvoiceTotal = invoiceInfo?.Total,
                    PrintItems = items,
                };
            })
            .OrderByDescending(o => o.CreatedAt)
            .ToList();

        // Optional status filter — show orders that have at least one item matching
        if (status.HasValue)
        {
            var statusStr = status.Value.ToString();
            grouped = grouped.Where(o => o.PrintItems.Any(pi => pi.Status == statusStr)).ToList();
        }

        return Ok(grouped);
    }

    [HttpPatch("{id:guid}")]
    public async Task<IActionResult> UpdateStatus(Guid id, [FromBody] UpdatePrintOrderStatusRequest request)
    {
        var po = await db.PrintOrders.FindAsync(id);
        if (po is null) return NotFound();

        po.Status = request.Status;
        if (request.TrackingNumber is not null)
            po.TrackingNumber = request.TrackingNumber;
        po.UpdatedAt = DateTime.UtcNow;

        await db.SaveChangesAsync();
        return Ok();
    }

    [HttpGet("counts")]
    public async Task<IActionResult> GetCounts()
    {
        var counts = await db.PrintOrders
            .GroupBy(po => po.Status)
            .Select(g => new { Status = g.Key.ToString(), Count = g.Count() })
            .ToListAsync();

        return Ok(counts);
    }
}
