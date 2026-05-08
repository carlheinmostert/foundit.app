using FoundIt.Api.Data;
using FoundIt.Shared.Models.DTOs.Admin;
using FoundIt.Shared.Models.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FoundIt.Api.Controllers.Admin;

[ApiController, Authorize(Roles = "Admin"), Route("v1/admin/product-categories")]
public sealed class AdminProductCategoriesController(AppDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var items = await db.ProductCategories
            .Join(db.Categories, pc => pc.CategoryId, c => c.Id,
                (pc, c) => new { pc.CategoryId, CategoryName = c.Name, pc.PrintProductId })
            .Join(db.PrintProducts, x => x.PrintProductId, pp => pp.Id,
                (x, pp) => new ProductCategoryDto
                {
                    CategoryId = x.CategoryId, CategoryName = x.CategoryName,
                    PrintProductId = x.PrintProductId, PrintProductName = pp.Name
                })
            .OrderBy(x => x.CategoryName).ThenBy(x => x.PrintProductName)
            .AsNoTracking().ToListAsync();
        return Ok(items);
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] SaveProductCategoryRequest req)
    {
        var exists = await db.ProductCategories.AnyAsync(pc =>
            pc.CategoryId == req.CategoryId && pc.PrintProductId == req.PrintProductId);
        if (exists) return Ok(true); // Idempotent

        db.ProductCategories.Add(new ProductCategory
        {
            CategoryId = req.CategoryId, PrintProductId = req.PrintProductId
        });
        await db.SaveChangesAsync();
        return Ok(true);
    }

    [HttpDelete("{categoryId:guid}/{productId:guid}")]
    public async Task<IActionResult> Delete(Guid categoryId, Guid productId)
    {
        var entity = await db.ProductCategories
            .FirstOrDefaultAsync(pc => pc.CategoryId == categoryId && pc.PrintProductId == productId);
        if (entity is null) return NotFound();
        db.ProductCategories.Remove(entity);
        await db.SaveChangesAsync();
        return NoContent();
    }
}
