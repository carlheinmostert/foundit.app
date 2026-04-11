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
    [HttpGet("cart")]
    public async Task<IActionResult> GetCart()
    {
        var accountId = GetAccountId();
        if (accountId is null) return Unauthorized();
        var order = await db.Orders.Where(o => o.AccountId == accountId && o.Status == OrderStatus.Draft)
            .Include(o => o.OrderItems).AsNoTracking().FirstOrDefaultAsync();
        if (order is null) return Ok((OrderDto?)null);
        return Ok(await MapToDto(order));
    }

    [HttpGet("cart/item/{itemId:guid}")]
    public async Task<IActionResult> GetCartForItem(Guid itemId)
    {
        var accountId = GetAccountId();
        if (accountId is null) return Unauthorized();
        var order = await db.Orders.Where(o => o.AccountId == accountId && o.Status == OrderStatus.Draft)
            .Include(o => o.OrderItems.Where(oi => oi.ItemId == itemId)).AsNoTracking().FirstOrDefaultAsync();
        if (order is null || order.OrderItems.Count == 0) return NotFound();
        return Ok(await MapToDto(order));
    }

    [HttpGet("cart/count")]
    public async Task<IActionResult> GetCartCount()
    {
        var accountId = GetAccountId();
        if (accountId is null) return Unauthorized();
        var count = await db.OrderItems.Where(oi => oi.Order.AccountId == accountId && oi.Order.Status == OrderStatus.Draft).CountAsync();
        return Ok(new { count });
    }

    [HttpPost]
    public async Task<IActionResult> AddPrintItems([FromBody] CreateDraftOrderRequest request)
    {
        var accountId = GetAccountId();
        if (accountId is null) return Unauthorized();
        var item = await db.Items.Where(i => i.Id == request.ItemId && i.AccountId == accountId)
            .Select(i => new { i.Id, TagId = db.Tags.Where(t => t.ItemId == i.Id).Select(t => (Guid?)t.Id).FirstOrDefault() })
            .FirstOrDefaultAsync();
        if (item is null) return NotFound("Item not found");

        var cart = await GetOrCreateCartAsync(accountId.Value);

        // Remove existing items for this ItemId, then save to flush deletes
        var existing = cart.OrderItems.Where(oi => oi.ItemId == request.ItemId).ToList();
        if (existing.Count > 0)
        {
            db.OrderItems.RemoveRange(existing);
            cart.UpdatedAt = DateTime.UtcNow;
            await db.SaveChangesAsync();
            // Reload cart to get clean change tracker state
            cart = await db.Orders.Where(o => o.Id == cart.Id).Include(o => o.OrderItems).FirstAsync();
        }

        // Add new items
        foreach (var line in request.Lines)
            db.OrderItems.Add(new OrderItem { Id = Guid.NewGuid(), OrderId = cart.Id, ItemId = request.ItemId,
                TagId = item.TagId, TagVariantId = line.TagVariantId, PrintTemplateId = line.PrintTemplateId,
                Type = OrderItemType.Print, Quantity = line.Quantity, UnitPrice = 0, CreatedAt = DateTime.UtcNow });

        cart.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync();
        // Reload with all items for DTO mapping
        cart = await db.Orders.Where(o => o.Id == cart.Id).Include(o => o.OrderItems).FirstAsync();
        return Ok(await MapToDto(cart));
    }

    [HttpPost("credit-bundle")]
    public async Task<IActionResult> AddCreditBundleToCart([FromBody] AddCreditBundleRequest request)
    {
        var accountId = GetAccountId();
        if (accountId is null) return Unauthorized();
        var bundle = await db.CreditBundles.AsNoTracking().FirstOrDefaultAsync(b => b.Id == request.CreditBundleId && b.IsActive);
        if (bundle is null) return NotFound("Credit bundle not found");

        var cart = await GetOrCreateCartAsync(accountId.Value);
        db.OrderItems.Add(new OrderItem { Id = Guid.NewGuid(), OrderId = cart.Id, CreditBundleId = bundle.Id,
            Type = OrderItemType.CreditBundle, Quantity = request.Quantity, UnitPrice = bundle.Price, CreatedAt = DateTime.UtcNow });
        cart.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync();
        cart = await db.Orders.Where(o => o.Id == cart.Id).Include(o => o.OrderItems).FirstAsync();
        return Ok(await MapToDto(cart));
    }

    [HttpPatch("{orderId:guid}/items/{itemId:guid}")]
    public async Task<IActionResult> UpdateOrderItem(Guid orderId, Guid itemId, [FromBody] UpdateOrderItemRequest request)
    {
        var accountId = GetAccountId();
        if (accountId is null) return Unauthorized();
        var oi = await db.OrderItems.Where(x => x.Id == itemId && x.Order.AccountId == accountId && x.Order.Status == OrderStatus.Draft).FirstOrDefaultAsync();
        if (oi is null) return NotFound();
        if (request.Quantity.HasValue) oi.Quantity = request.Quantity.Value;
        if (request.ProductTemplateId.HasValue) oi.ProductTemplateId = request.ProductTemplateId.Value;
        if (request.UnitPrice.HasValue) oi.UnitPrice = request.UnitPrice.Value;
        await db.SaveChangesAsync();
        var order = await db.Orders.Where(o => o.Id == orderId).Include(o => o.OrderItems).AsNoTracking().FirstOrDefaultAsync();
        return Ok(order is not null ? await MapToDto(order) : null);
    }

    [HttpDelete("{orderId:guid}/items/{itemId:guid}")]
    public async Task<IActionResult> DeleteOrderItem(Guid orderId, Guid itemId)
    {
        var accountId = GetAccountId();
        if (accountId is null) return Unauthorized();
        var oi = await db.OrderItems.Where(x => x.Id == itemId && x.OrderId == orderId && x.Order.AccountId == accountId && x.Order.Status == OrderStatus.Draft).FirstOrDefaultAsync();
        if (oi is null) return NotFound();
        db.OrderItems.Remove(oi);
        await db.SaveChangesAsync();
        if (!await db.OrderItems.AnyAsync(x => x.OrderId == orderId))
        { var order = await db.Orders.FindAsync(orderId); if (order is not null) db.Orders.Remove(order); await db.SaveChangesAsync(); }
        return NoContent();
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id)
    {
        var accountId = GetAccountId();
        if (accountId is null) return Unauthorized();
        var order = await db.Orders.Where(o => o.Id == id && o.AccountId == accountId && o.Status == OrderStatus.Draft).FirstOrDefaultAsync();
        if (order is null) return NotFound();
        db.Orders.Remove(order);
        await db.SaveChangesAsync();
        return NoContent();
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Get(Guid id)
    {
        var accountId = GetAccountId();
        if (accountId is null) return Unauthorized();
        var order = await db.Orders.Where(o => o.Id == id && o.AccountId == accountId).Include(o => o.OrderItems).AsNoTracking().FirstOrDefaultAsync();
        if (order is null) return NotFound();
        return Ok(await MapToDto(order));
    }

    [HttpGet("history")]
    public async Task<IActionResult> GetHistory()
    {
        var accountId = GetAccountId();
        if (accountId is null) return Unauthorized();
        var orders = await db.Orders.Where(o => o.AccountId == accountId && o.Status != OrderStatus.Draft && o.Status != OrderStatus.Pending)
            .Include(o => o.OrderItems).Include(o => o.Invoice).OrderByDescending(o => o.UpdatedAt).AsNoTracking().ToListAsync();

        var result = new List<OrderDto>();
        foreach (var order in orders)
        {
            var dto = await MapToDto(order);
            dto.InvoiceNumber = order.Invoice?.InvoiceNumber;
            dto.InvoicePdfUrl = order.Invoice?.PdfUrl;
            dto.PaidAt = order.Status == OrderStatus.Paid ? order.UpdatedAt : null;
            result.Add(dto);
        }
        return Ok(result);
    }

    // Legacy compat
    [HttpGet("drafts")]
    public async Task<IActionResult> GetDrafts()
    {
        var accountId = GetAccountId();
        if (accountId is null) return Unauthorized();
        var order = await db.Orders.Where(o => o.AccountId == accountId && o.Status == OrderStatus.Draft)
            .Include(o => o.OrderItems).AsNoTracking().FirstOrDefaultAsync();
        return Ok(order is null ? new List<OrderDto>() : new List<OrderDto> { await MapToDto(order) });
    }

    [HttpGet("drafts/item/{itemId:guid}")]
    public async Task<IActionResult> GetDraftForItem(Guid itemId) => await GetCartForItem(itemId);

    [HttpGet("drafts/count")]
    public async Task<IActionResult> GetDraftCount() => await GetCartCount();

    [HttpPost("{id:guid}/add-to-cart")]
    public IActionResult AddToCart(Guid id) => Ok();

    // Helpers
    private async Task<Order> GetOrCreateCartAsync(Guid accountId)
    {
        var cart = await db.Orders.Where(o => o.AccountId == accountId && o.Status == OrderStatus.Draft)
            .Include(o => o.OrderItems).FirstOrDefaultAsync();
        if (cart is not null) return cart;
        cart = new Order { Id = Guid.NewGuid(), AccountId = accountId, Status = OrderStatus.Draft,
            Currency = "ZAR", CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow };
        db.Orders.Add(cart);
        return cart;
    }

    private async Task<OrderDto> MapToDto(Order order)
    {
        var itemIds = order.OrderItems.Where(oi => oi.ItemId.HasValue).Select(oi => oi.ItemId!.Value).Distinct();
        var variantIds = order.OrderItems.Where(oi => oi.TagVariantId.HasValue).Select(oi => oi.TagVariantId!.Value).Distinct();
        var templateIds = order.OrderItems.Where(oi => oi.PrintTemplateId.HasValue).Select(oi => oi.PrintTemplateId!.Value).Distinct();
        var items = await db.Items
            .Where(i => itemIds.Contains(i.Id))
            .Select(i => new
            {
                i.Id,
                i.Description,
                FirstName = i.FamilyMember != null ? i.FamilyMember.Name : null,
                L1 = i.Categories.Select(c => c.Parent != null ? c.Parent.Name : c.Name).FirstOrDefault(),
                L2 = i.Categories.Select(c => c.Name).FirstOrDefault(),
            })
            .ToDictionaryAsync(i => i.Id);
        var variants = await db.TagVariants.Where(v => variantIds.Contains(v.Id)).Select(v => new { v.Id, v.Name }).ToDictionaryAsync(v => v.Id);
        var templates = await db.PrintTemplates.Where(t => templateIds.Contains(t.Id)).Select(t => new { t.Id, t.Name, t.WidthMm, t.HeightMm }).ToDictionaryAsync(t => t.Id);
        var ptIds = order.OrderItems.Where(oi => oi.ProductTemplateId.HasValue).Select(oi => oi.ProductTemplateId!.Value).Distinct();
        var productInfo = await db.ProductTemplates.Where(pt => ptIds.Contains(pt.Id))
            .Join(db.PrintProducts, pt => pt.PrintProductId, pp => pp.Id, (pt, pp) => new { pt.Id, pp.Name, pp.ImageUrl }).ToDictionaryAsync(x => x.Id);
        var bundleIds = order.OrderItems.Where(oi => oi.CreditBundleId.HasValue).Select(oi => oi.CreditBundleId!.Value).Distinct();
        var bundleInfo = await db.CreditBundles.Where(b => bundleIds.Contains(b.Id)).Select(b => new { b.Id, b.Name, b.Credits }).ToDictionaryAsync(b => b.Id);

        return new OrderDto {
            Id = order.Id, Status = order.Status.ToString(), TotalAmount = order.OrderItems.Sum(oi => oi.Quantity * oi.UnitPrice),
            Currency = order.Currency, CreatedAt = order.CreatedAt,
            Items = order.OrderItems.Select(oi => new OrderItemDto {
                Id = oi.Id, ItemId = oi.ItemId,
                ItemDescription = oi.ItemId.HasValue && items.TryGetValue(oi.ItemId.Value, out var item)
                    ? FoundIt.Shared.Helpers.ItemDescriptionResolver.Resolve(item.Description, item.FirstName, item.L1, item.L2)
                    : null,
                TagId = oi.TagId, TagVariantId = oi.TagVariantId,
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
                Type = oi.Type.ToString(), Quantity = oi.Quantity, UnitPrice = oi.UnitPrice,
            }).ToList()
        };
    }

    private Guid? GetAccountId()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue(JwtRegisteredClaimNames.Sub);
        return userId is not null ? Guid.Parse(userId) : null;
    }
}
