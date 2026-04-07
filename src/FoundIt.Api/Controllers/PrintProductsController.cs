using FoundIt.Api.Data;
using FoundIt.Shared.Models.DTOs.Orders;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FoundIt.Api.Controllers;

[ApiController]
[AllowAnonymous]
[Route("v1/print-products")]
public sealed class PrintProductsController(AppDbContext db) : ControllerBase
{
    /// <summary>Get available print products for a specific template, with pricing and categories.</summary>
    [HttpGet("by-template/{templateId:guid}")]
    public async Task<IActionResult> GetByTemplate(Guid templateId)
    {
        var options = await db.ProductTemplates
            .Where(pt => pt.PrintTemplateId == templateId && pt.IsActive)
            .Join(db.PrintProducts.Where(pp => pp.IsActive),
                pt => pt.PrintProductId,
                pp => pp.Id,
                (pt, pp) => new
                {
                    pp.Name,
                    pp.Description,
                    pp.ImageUrl,
                    pt.Price,
                    pt.Currency,
                    ProductId = pp.Id,
                    ProductTemplateId = pt.Id,
                })
            .OrderBy(o => o.Price)
            .AsNoTracking()
            .ToListAsync();

        // Batch-load categories for all products
        var productIds = options.Select(o => o.ProductId).Distinct().ToList();
        var categoryMap = await db.ProductCategories
            .Where(pc => productIds.Contains(pc.PrintProductId))
            .Join(db.Categories, pc => pc.CategoryId, c => c.Id, (pc, c) => new { pc.PrintProductId, c.Name, c.ParentId })
            .Where(x => x.ParentId == null) // L1 categories only
            .AsNoTracking()
            .ToListAsync();

        var categoriesByProduct = categoryMap
            .GroupBy(x => x.PrintProductId)
            .ToDictionary(g => g.Key, g => g.Select(x => x.Name).Distinct().ToList());

        var result = options.Select(o => new PrintProductOptionDto
        {
            ProductTemplateId = o.ProductTemplateId,
            PrintProductId = o.ProductId,
            Name = o.Name,
            Description = o.Description,
            ImageUrl = o.ImageUrl,
            Price = o.Price,
            Currency = o.Currency,
            Categories = categoriesByProduct.GetValueOrDefault(o.ProductId, []),
        }).ToList();

        return Ok(result);
    }
}
