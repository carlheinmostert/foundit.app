using FoundIt.Api.Data;
using FoundIt.Shared.Models.DTOs.Admin;
using FoundIt.Shared.Models.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FoundIt.Api.Controllers.Admin;

[ApiController, Authorize(Roles = "Admin"), Route("v1/admin/product-templates")]
public sealed class AdminProductTemplatesController(AppDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var items = await db.ProductTemplates
            .Join(db.PrintProducts, pt => pt.PrintProductId, pp => pp.Id,
                (pt, pp) => new { pt, ProductName = pp.Name })
            .Join(db.PrintTemplates, x => x.pt.PrintTemplateId, t => t.Id,
                (x, t) => new ProductTemplateDto
                {
                    Id = x.pt.Id, PrintProductId = x.pt.PrintProductId, PrintProductName = x.ProductName,
                    PrintTemplateId = x.pt.PrintTemplateId, PrintTemplateName = t.Name,
                    WidthMm = t.WidthMm, HeightMm = t.HeightMm,
                    Price = x.pt.Price, Currency = x.pt.Currency, IsActive = x.pt.IsActive, CreatedAt = x.pt.CreatedAt
                })
            .OrderBy(x => x.PrintProductName).ThenBy(x => x.WidthMm)
            .AsNoTracking().ToListAsync();
        return Ok(items);
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] SaveProductTemplateRequest req)
    {
        var entity = new ProductTemplate
        {
            Id = Guid.NewGuid(), PrintProductId = req.PrintProductId, PrintTemplateId = req.PrintTemplateId,
            Price = req.Price, Currency = req.Currency, IsActive = req.IsActive, CreatedAt = DateTime.UtcNow
        };
        db.ProductTemplates.Add(entity);
        await db.SaveChangesAsync();

        var pp = await db.PrintProducts.FindAsync(req.PrintProductId);
        var t = await db.PrintTemplates.FindAsync(req.PrintTemplateId);
        return Ok(new ProductTemplateDto
        {
            Id = entity.Id, PrintProductId = entity.PrintProductId, PrintProductName = pp?.Name ?? "",
            PrintTemplateId = entity.PrintTemplateId, PrintTemplateName = t?.Name ?? "",
            WidthMm = t?.WidthMm ?? 0, HeightMm = t?.HeightMm ?? 0,
            Price = entity.Price, Currency = entity.Currency, IsActive = entity.IsActive, CreatedAt = entity.CreatedAt
        });
    }

    [HttpPatch("{id:guid}")]
    public async Task<IActionResult> Update(Guid id, [FromBody] SaveProductTemplateRequest req)
    {
        var entity = await db.ProductTemplates.FindAsync(id);
        if (entity is null) return NotFound();
        entity.Price = req.Price; entity.Currency = req.Currency; entity.IsActive = req.IsActive;
        await db.SaveChangesAsync();

        var pp = await db.PrintProducts.FindAsync(entity.PrintProductId);
        var t = await db.PrintTemplates.FindAsync(entity.PrintTemplateId);
        return Ok(new ProductTemplateDto
        {
            Id = entity.Id, PrintProductId = entity.PrintProductId, PrintProductName = pp?.Name ?? "",
            PrintTemplateId = entity.PrintTemplateId, PrintTemplateName = t?.Name ?? "",
            WidthMm = t?.WidthMm ?? 0, HeightMm = t?.HeightMm ?? 0,
            Price = entity.Price, Currency = entity.Currency, IsActive = entity.IsActive, CreatedAt = entity.CreatedAt
        });
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id)
    {
        var entity = await db.ProductTemplates.FindAsync(id);
        if (entity is null) return NotFound();
        db.ProductTemplates.Remove(entity);
        await db.SaveChangesAsync();
        return NoContent();
    }
}
