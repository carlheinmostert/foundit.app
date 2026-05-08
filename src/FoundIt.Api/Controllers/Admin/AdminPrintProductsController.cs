using FoundIt.Api.Data;
using FoundIt.Shared.Models.DTOs.Admin;
using FoundIt.Shared.Models.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FoundIt.Api.Controllers.Admin;

[ApiController, Authorize(Roles = "Admin"), Route("v1/admin/print-products")]
public sealed class AdminPrintProductsController(AppDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var items = await db.PrintProducts
            .OrderBy(p => p.SortOrder).ThenBy(p => p.Name)
            .Select(p => new PrintProductDto
            {
                Id = p.Id, Name = p.Name, Description = p.Description, ImageUrl = p.ImageUrl,
                IsActive = p.IsActive, SortOrder = p.SortOrder, CreatedAt = p.CreatedAt
            })
            .AsNoTracking().ToListAsync();
        return Ok(items);
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Get(Guid id)
    {
        var p = await db.PrintProducts.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id);
        if (p is null) return NotFound();
        return Ok(new PrintProductDto
        {
            Id = p.Id, Name = p.Name, Description = p.Description, ImageUrl = p.ImageUrl,
            IsActive = p.IsActive, SortOrder = p.SortOrder, CreatedAt = p.CreatedAt
        });
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] SavePrintProductRequest req)
    {
        var entity = new PrintProduct
        {
            Id = Guid.NewGuid(), Name = req.Name, Description = req.Description, ImageUrl = req.ImageUrl,
            IsActive = req.IsActive, SortOrder = req.SortOrder, CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow
        };
        db.PrintProducts.Add(entity);
        await db.SaveChangesAsync();
        return Ok(new PrintProductDto
        {
            Id = entity.Id, Name = entity.Name, Description = entity.Description, ImageUrl = entity.ImageUrl,
            IsActive = entity.IsActive, SortOrder = entity.SortOrder, CreatedAt = entity.CreatedAt
        });
    }

    [HttpPatch("{id:guid}")]
    public async Task<IActionResult> Update(Guid id, [FromBody] SavePrintProductRequest req)
    {
        var entity = await db.PrintProducts.FindAsync(id);
        if (entity is null) return NotFound();
        entity.Name = req.Name; entity.Description = req.Description; entity.ImageUrl = req.ImageUrl;
        entity.IsActive = req.IsActive; entity.SortOrder = req.SortOrder; entity.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync();
        return Ok(new PrintProductDto
        {
            Id = entity.Id, Name = entity.Name, Description = entity.Description, ImageUrl = entity.ImageUrl,
            IsActive = entity.IsActive, SortOrder = entity.SortOrder, CreatedAt = entity.CreatedAt
        });
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id)
    {
        var entity = await db.PrintProducts.FindAsync(id);
        if (entity is null) return NotFound();
        db.PrintProducts.Remove(entity);
        await db.SaveChangesAsync();
        return NoContent();
    }
}
