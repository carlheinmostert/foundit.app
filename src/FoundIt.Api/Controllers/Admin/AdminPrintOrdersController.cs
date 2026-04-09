using FoundIt.Api.Data;
using FoundIt.Shared.Models.DTOs.Admin;
using FoundIt.Shared.Models.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FoundIt.Api.Controllers.Admin;

[ApiController, Authorize, Route("v1/admin/print-orders")]
public sealed class AdminPrintOrdersController(AppDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] PrintOrderStatus? status = null)
    {
        var query = db.PrintOrders
            .Include(po => po.OrderItem)
                .ThenInclude(oi => oi.Order)
                    .ThenInclude(o => o.Account)
            .Include(po => po.OrderItem)
                .ThenInclude(oi => oi.Item)
            .Include(po => po.Tag)
            .AsNoTracking()
            .AsQueryable();

        if (status.HasValue)
            query = query.Where(po => po.Status == status.Value);

        var orders = await query
            .OrderByDescending(po => po.CreatedAt)
            .ToListAsync();

        // Batch-load variant and template names
        var variantIds = orders.Select(po => po.OrderItem.TagVariantId).Where(v => v.HasValue).Select(v => v!.Value).Distinct();
        var templateIds = orders.Select(po => po.OrderItem.PrintTemplateId).Where(t => t.HasValue).Select(t => t!.Value).Distinct();
        var variants = await db.TagVariants.Where(v => variantIds.Contains(v.Id)).Select(v => new { v.Id, v.Name }).ToDictionaryAsync(v => v.Id);
        var templates = await db.PrintTemplates.Where(t => templateIds.Contains(t.Id)).Select(t => new { t.Id, t.Name }).ToDictionaryAsync(t => t.Id);

        var result = orders.Select(po => new PrintOrderAdminDto
        {
            Id = po.Id,
            OrderItemId = po.OrderItemId,
            TagId = po.TagId,
            Format = po.Format,
            Status = po.Status.ToString(),
            TrackingNumber = po.TrackingNumber,
            CreatedAt = po.CreatedAt,
            UpdatedAt = po.UpdatedAt,
            OwnerName = po.OrderItem.Order.Account.DisplayName,
            OwnerEmail = po.OrderItem.Order.Account.Email,
            ItemName = po.OrderItem.Item?.Name,
            ShippingAddress = po.OrderItem.Order.ShippingAddress ?? po.OrderItem.Order.Account.ShippingAddress,
            Quantity = po.OrderItem.Quantity,
            VariantName = po.OrderItem.TagVariantId.HasValue && variants.TryGetValue(po.OrderItem.TagVariantId.Value, out var v) ? v.Name : null,
            TemplateName = po.OrderItem.PrintTemplateId.HasValue && templates.TryGetValue(po.OrderItem.PrintTemplateId.Value, out var t) ? t.Name : null,
        }).ToList();

        return Ok(result);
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
