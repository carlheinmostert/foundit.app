using FoundIt.Api.Data;
using FoundIt.Shared.Models.DTOs.Admin;
using FoundIt.Shared.Models.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FoundIt.Api.Controllers.Admin;

[ApiController, Authorize(Roles = "Admin"), Route("v1/admin/categories")]
public sealed class AdminCategoriesController(AppDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var items = await db.Categories
            .Where(c => c.AccountId == null) // System categories only
            .OrderBy(c => c.ParentId).ThenBy(c => c.Name)
            .Select(c => new CategoryAdminDto
            {
                Id = c.Id, ParentId = c.ParentId, AccountId = c.AccountId, Name = c.Name, CreatedAt = c.CreatedAt
            })
            .AsNoTracking().ToListAsync();
        return Ok(items);
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] SaveCategoryRequest req)
    {
        var entity = new Category
        {
            Id = Guid.NewGuid(), Name = req.Name, ParentId = req.ParentId, CreatedAt = DateTime.UtcNow
        };
        db.Categories.Add(entity);
        await db.SaveChangesAsync();
        return Ok(new CategoryAdminDto
        {
            Id = entity.Id, ParentId = entity.ParentId, Name = entity.Name, CreatedAt = entity.CreatedAt
        });
    }

    [HttpPatch("{id:guid}")]
    public async Task<IActionResult> Update(Guid id, [FromBody] SaveCategoryRequest req)
    {
        var entity = await db.Categories.FindAsync(id);
        if (entity is null) return NotFound();
        entity.Name = req.Name;
        if (req.ParentId.HasValue) entity.ParentId = req.ParentId;
        await db.SaveChangesAsync();
        return Ok(new CategoryAdminDto
        {
            Id = entity.Id, ParentId = entity.ParentId, Name = entity.Name, CreatedAt = entity.CreatedAt
        });
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id)
    {
        var hasChildren = await db.Categories.AnyAsync(c => c.ParentId == id);
        if (hasChildren) return BadRequest(new { message = "Cannot delete a category that has subcategories. Delete the subcategories first." });

        var entity = await db.Categories.FindAsync(id);
        if (entity is null) return NotFound();
        db.Categories.Remove(entity);
        await db.SaveChangesAsync();
        return NoContent();
    }
}
