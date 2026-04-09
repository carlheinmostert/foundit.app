using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using FoundIt.Api.Data;
using FoundIt.Shared.Models.DTOs.Orders;
using FoundIt.Shared.Models.Entities;
using FoundIt.Shared.Models.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FoundIt.Api.Controllers;

[ApiController]
[Authorize]
[Route("v1/orders")]
public sealed class OrdersController(AppDbContext db, ILogger<OrdersController> logger) : ControllerBase
{
    /// <summary>Get all draft orders for the current account (the "cart").</summary>
    [HttpGet("drafts")]
    public async Task<IActionResult> GetDrafts()
    {
        var accountId = GetAccountId();
        if (accountId is null) return Unauthorized();

        var orders = await db.Orders
            .Where(o => o.AccountId == accountId && o.Status == OrderStatus.Draft && o.IsInCart)
            .Include(o => o.OrderItems)
            .OrderByDescending(o => o.CreatedAt)
            .AsNoTracking()
            .ToListAsync();

        var result = new List<OrderDto>();
        foreach (var order in orders)
        {
            result.Add(await MapToDto(order));
        }

        return Ok(result);
    }

    /// <summary>Get a specific order.</summary>
    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Get(Guid id)
    {
        var accountId = GetAccountId();
        if (accountId is null) return Unauthorized();

        var order = await db.Orders
            .Where(o => o.Id == id && o.AccountId == accountId)
            .Include(o => o.OrderItems)
            .AsNoTracking()
            .FirstOrDefaultAsync();

        if (order is null) return NotFound();

        return Ok(await MapToDto(order));
    }

    /// <summary>Get the draft order for a specific item (if one exists).</summary>
    [HttpGet("drafts/item/{itemId:guid}")]
    public async Task<IActionResult> GetDraftForItem(Guid itemId)
    {
        var accountId = GetAccountId();
        if (accountId is null) return Unauthorized();

        var order = await db.Orders
            .Where(o => o.AccountId == accountId
                     && o.Status == OrderStatus.Draft
                     && o.OrderItems.Any(oi => oi.ItemId == itemId))
            .Include(o => o.OrderItems)
            .AsNoTracking()
            .FirstOrDefaultAsync();

        if (order is null) return NotFound();

        return Ok(await MapToDto(order));
    }

    /// <summary>Create a draft order from print preview selections.</summary>
    [HttpPost]
    public async Task<IActionResult> CreateDraft([FromBody] CreateDraftOrderRequest request)
    {
        var accountId = GetAccountId();
        if (accountId is null) return Unauthorized();

        // Verify item belongs to account and has a tag
        var item = await db.Items
            .Where(i => i.Id == request.ItemId && i.AccountId == accountId)
            .Select(i => new { i.Id, i.Name, TagId = db.Tags.Where(t => t.ItemId == i.Id).Select(t => (Guid?)t.Id).FirstOrDefault() })
            .FirstOrDefaultAsync();

        if (item is null) return NotFound("Item not found");

        // Remove any existing draft order for this item
        var existingDraft = await db.Orders
            .Where(o => o.AccountId == accountId
                     && o.Status == OrderStatus.Draft
                     && o.OrderItems.Any(oi => oi.ItemId == request.ItemId))
            .Include(o => o.OrderItems)
            .FirstOrDefaultAsync();

        if (existingDraft is not null)
        {
            db.Orders.Remove(existingDraft);
        }

        var order = new Order
        {
            Id = Guid.NewGuid(),
            AccountId = accountId.Value,
            Status = OrderStatus.Draft,
            Currency = "ZAR",
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow,
        };

        foreach (var line in request.Lines)
        {
            order.OrderItems.Add(new OrderItem
            {
                Id = Guid.NewGuid(),
                OrderId = order.Id,
                ItemId = request.ItemId,
                TagId = item.TagId,
                TagVariantId = line.TagVariantId,
                PrintTemplateId = line.PrintTemplateId,
                Type = OrderItemType.Print,
                Quantity = line.Quantity,
                UnitPrice = 0, // TODO: lookup from ProductTemplate pricing
                CreatedAt = DateTime.UtcNow,
            });
        }

        db.Orders.Add(order);
        await db.SaveChangesAsync();

        return Ok(await MapToDto(order));
    }

    /// <summary>Update an order item (quantity, product selection, price).</summary>
    [HttpPatch("{orderId:guid}/items/{itemId:guid}")]
    public async Task<IActionResult> UpdateOrderItem(Guid orderId, Guid itemId, [FromBody] UpdateOrderItemRequest request)
    {
        var accountId = GetAccountId();
        if (accountId is null) return Unauthorized();

        var orderItem = await db.OrderItems
            .Where(oi => oi.Id == itemId && oi.Order.AccountId == accountId && oi.Order.Status == OrderStatus.Draft)
            .FirstOrDefaultAsync();

        if (orderItem is null) return NotFound();

        if (request.Quantity.HasValue)
            orderItem.Quantity = request.Quantity.Value;
        if (request.ProductTemplateId.HasValue)
            orderItem.ProductTemplateId = request.ProductTemplateId.Value;
        if (request.UnitPrice.HasValue)
            orderItem.UnitPrice = request.UnitPrice.Value;

        await db.SaveChangesAsync();

        var order = await db.Orders
            .Where(o => o.Id == orderId && o.AccountId == accountId)
            .Include(o => o.OrderItems)
            .AsNoTracking()
            .FirstOrDefaultAsync();

        return Ok(order is not null ? await MapToDto(order) : null);
    }

    /// <summary>Add a draft order to the cart.</summary>
    [HttpPost("{id:guid}/add-to-cart")]
    public async Task<IActionResult> AddToCart(Guid id)
    {
        var accountId = GetAccountId();
        if (accountId is null) return Unauthorized();

        var order = await db.Orders
            .Where(o => o.Id == id && o.AccountId == accountId && o.Status == OrderStatus.Draft)
            .FirstOrDefaultAsync();

        if (order is null) return NotFound();

        order.IsInCart = true;
        order.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync();

        return Ok();
    }

    /// <summary>Create a draft order for a credit bundle and add it to the cart.</summary>
    [HttpPost("credit-bundle")]
    public async Task<IActionResult> AddCreditBundleToCart([FromBody] AddCreditBundleRequest request)
    {
        var accountId = GetAccountId();
        if (accountId is null) return Unauthorized();

        var bundle = await db.CreditBundles
            .AsNoTracking()
            .FirstOrDefaultAsync(b => b.Id == request.CreditBundleId && b.IsActive);

        if (bundle is null) return NotFound("Credit bundle not found");

        var order = new Order
        {
            Id = Guid.NewGuid(),
            AccountId = accountId.Value,
            Status = OrderStatus.Draft,
            IsInCart = true,
            Currency = bundle.Currency,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow,
        };

        order.OrderItems.Add(new OrderItem
        {
            Id = Guid.NewGuid(),
            OrderId = order.Id,
            CreditBundleId = bundle.Id,
            Type = OrderItemType.CreditBundle,
            Quantity = request.Quantity,
            UnitPrice = bundle.Price,
            CreatedAt = DateTime.UtcNow,
        });

        db.Orders.Add(order);
        await db.SaveChangesAsync();

        return Ok(await MapToDto(order));
    }

    /// <summary>Delete a single line item from a draft order. If it was the last item, deletes the order.</summary>
    [HttpDelete("{orderId:guid}/items/{itemId:guid}")]
    public async Task<IActionResult> DeleteOrderItem(Guid orderId, Guid itemId)
    {
        var accountId = GetAccountId();
        if (accountId is null) return Unauthorized();

        var orderItem = await db.OrderItems
            .Where(oi => oi.Id == itemId && oi.OrderId == orderId && oi.Order.AccountId == accountId && oi.Order.Status == OrderStatus.Draft)
            .FirstOrDefaultAsync();

        if (orderItem is null) return NotFound();

        db.OrderItems.Remove(orderItem);
        await db.SaveChangesAsync();

        // If no items left, delete the order too
        var remaining = await db.OrderItems.CountAsync(oi => oi.OrderId == orderId);
        if (remaining == 0)
        {
            var order = await db.Orders.FindAsync(orderId);
            if (order is not null) db.Orders.Remove(order);
            await db.SaveChangesAsync();
        }

        return NoContent();
    }

    /// <summary>Delete a draft order.</summary>
    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id)
    {
        var accountId = GetAccountId();
        if (accountId is null) return Unauthorized();

        var order = await db.Orders
            .Where(o => o.Id == id && o.AccountId == accountId && o.Status == OrderStatus.Draft)
            .FirstOrDefaultAsync();

        if (order is null) return NotFound();

        db.Orders.Remove(order);
        await db.SaveChangesAsync();

        return NoContent();
    }

    /// <summary>Get completed orders (paid, failed, refunded) for order history, grouped by payment.</summary>
    [HttpGet("history")]
    public async Task<IActionResult> GetHistory()
    {
        var accountId = GetAccountId();
        if (accountId is null) return Unauthorized();

        var orders = await db.Orders
            .Where(o => o.AccountId == accountId && o.Status != OrderStatus.Draft && o.Status != OrderStatus.Pending)
            .Include(o => o.OrderItems)
            .Include(o => o.Invoice)
            .OrderByDescending(o => o.UpdatedAt)
            .AsNoTracking()
            .ToListAsync();

        // Group by PaymentId so one checkout = one history entry
        var grouped = orders
            .GroupBy(o => o.PaymentId ?? o.Id) // Fallback to own Id for legacy orders without PaymentId
            .OrderByDescending(g => g.Max(o => o.UpdatedAt));

        var result = new List<OrderDto>();
        foreach (var group in grouped)
        {
            // Merge all order items from the group
            var allItems = group.SelectMany(o => o.OrderItems).ToList();
            var firstOrder = group.First();
            var invoice = group.Select(o => o.Invoice).FirstOrDefault(i => i is not null);

            // Build a merged DTO using the first order as base
            var mergedOrder = new Order
            {
                Id = firstOrder.Id,
                AccountId = firstOrder.AccountId,
                Status = firstOrder.Status,
                Currency = firstOrder.Currency,
                CreatedAt = group.Min(o => o.CreatedAt),
                UpdatedAt = group.Max(o => o.UpdatedAt),
                OrderItems = allItems,
            };

            var dto = await MapToDto(mergedOrder);
            dto.InvoiceNumber = invoice?.InvoiceNumber;
            dto.InvoicePdfUrl = invoice?.PdfUrl;
            dto.PaidAt = firstOrder.Status == OrderStatus.Paid ? group.Max(o => o.UpdatedAt) : null;
            result.Add(dto);
        }

        return Ok(result);
    }

    /// <summary>Get count of draft orders (for cart badge).</summary>
    [HttpGet("drafts/count")]
    public async Task<IActionResult> GetDraftCount()
    {
        var accountId = GetAccountId();
        if (accountId is null) return Unauthorized();

        var count = await db.Orders
            .Where(o => o.AccountId == accountId && o.Status == OrderStatus.Draft && o.IsInCart)
            .CountAsync();

        return Ok(new { count });
    }

    private async Task<OrderDto> MapToDto(Order order)
    {
        // Batch-load related names
        var itemIds = order.OrderItems.Where(oi => oi.ItemId.HasValue).Select(oi => oi.ItemId!.Value).Distinct();
        var variantIds = order.OrderItems.Where(oi => oi.TagVariantId.HasValue).Select(oi => oi.TagVariantId!.Value).Distinct();
        var templateIds = order.OrderItems.Where(oi => oi.PrintTemplateId.HasValue).Select(oi => oi.PrintTemplateId!.Value).Distinct();

        var items = await db.Items.Where(i => itemIds.Contains(i.Id)).Select(i => new { i.Id, i.Name }).ToDictionaryAsync(i => i.Id);
        var variants = await db.TagVariants.Where(v => variantIds.Contains(v.Id)).Select(v => new { v.Id, v.Name }).ToDictionaryAsync(v => v.Id);
        var templates = await db.PrintTemplates.Where(t => templateIds.Contains(t.Id)).Select(t => new { t.Id, t.Name, t.WidthMm, t.HeightMm }).ToDictionaryAsync(t => t.Id);

        // Load product names via ProductTemplate → PrintProduct
        var ptIds = order.OrderItems.Where(oi => oi.ProductTemplateId.HasValue).Select(oi => oi.ProductTemplateId!.Value).Distinct();
        var productInfo = await db.ProductTemplates
            .Where(pt => ptIds.Contains(pt.Id))
            .Join(db.PrintProducts, pt => pt.PrintProductId, pp => pp.Id, (pt, pp) => new { pt.Id, pp.Name, pp.ImageUrl })
            .ToDictionaryAsync(x => x.Id);

        // Load credit bundle names
        var bundleIds = order.OrderItems.Where(oi => oi.CreditBundleId.HasValue).Select(oi => oi.CreditBundleId!.Value).Distinct();
        var bundleInfo = await db.CreditBundles
            .Where(b => bundleIds.Contains(b.Id))
            .Select(b => new { b.Id, b.Name, b.Credits })
            .ToDictionaryAsync(b => b.Id);

        return new OrderDto
        {
            Id = order.Id,
            Status = order.Status.ToString(),
            TotalAmount = order.OrderItems.Sum(oi => oi.Quantity * oi.UnitPrice),
            Currency = order.Currency,
            CreatedAt = order.CreatedAt,
            Items = order.OrderItems.Select(oi => new OrderItemDto
            {
                Id = oi.Id,
                ItemId = oi.ItemId,
                ItemName = oi.ItemId.HasValue && items.TryGetValue(oi.ItemId.Value, out var item) ? item.Name : null,
                TagId = oi.TagId,
                TagVariantId = oi.TagVariantId,
                TagVariantName = oi.TagVariantId.HasValue && variants.TryGetValue(oi.TagVariantId.Value, out var v) ? v.Name : null,
                PrintTemplateId = oi.PrintTemplateId,
                PrintTemplateName = oi.PrintTemplateId.HasValue && templates.TryGetValue(oi.PrintTemplateId.Value, out var t) ? t.Name : null,
                PrintTemplateWidthMm = oi.PrintTemplateId.HasValue && templates.TryGetValue(oi.PrintTemplateId.Value, out var t2) ? t2.WidthMm : null,
                PrintTemplateHeightMm = oi.PrintTemplateId.HasValue && templates.TryGetValue(oi.PrintTemplateId.Value, out var t3) ? t3.HeightMm : null,
                ProductTemplateId = oi.ProductTemplateId,
                ProductName = oi.ProductTemplateId.HasValue && productInfo.TryGetValue(oi.ProductTemplateId.Value, out var pi) ? pi.Name : null,
                ProductImageUrl = oi.ProductTemplateId.HasValue && productInfo.TryGetValue(oi.ProductTemplateId.Value, out var pi2) ? pi2.ImageUrl : null,
                CreditBundleId = oi.CreditBundleId,
                CreditBundleName = oi.CreditBundleId.HasValue && bundleInfo.TryGetValue(oi.CreditBundleId.Value, out var cb) ? cb.Name : null,
                CreditBundleCredits = oi.CreditBundleId.HasValue && bundleInfo.TryGetValue(oi.CreditBundleId.Value, out var cb2) ? cb2.Credits : null,
                Type = oi.Type.ToString(),
                Quantity = oi.Quantity,
                UnitPrice = oi.UnitPrice,
            }).ToList()
        };
    }

    private Guid? GetAccountId()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? User.FindFirstValue(JwtRegisteredClaimNames.Sub);
        return userId is not null ? Guid.Parse(userId) : null;
    }
}
