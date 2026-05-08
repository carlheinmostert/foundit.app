using FoundIt.Api.Data;
using FoundIt.Shared.Models.DTOs.Admin;
using FoundIt.Shared.Models.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FoundIt.Api.Controllers.Admin;

[ApiController, Authorize(Roles = "Admin"), Route("v1/admin/credit-bundles")]
public sealed class AdminCreditBundlesController(AppDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var items = await db.CreditBundles
            .OrderBy(b => b.SortOrder).ThenBy(b => b.Name)
            .Select(b => new CreditBundleDto
            {
                Id = b.Id, Name = b.Name, Credits = b.Credits, Price = b.Price,
                Currency = b.Currency, IsActive = b.IsActive, SortOrder = b.SortOrder, CreatedAt = b.CreatedAt
            })
            .AsNoTracking().ToListAsync();
        return Ok(items);
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Get(Guid id)
    {
        var b = await db.CreditBundles.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id);
        if (b is null) return NotFound();
        return Ok(new CreditBundleDto
        {
            Id = b.Id, Name = b.Name, Credits = b.Credits, Price = b.Price,
            Currency = b.Currency, IsActive = b.IsActive, SortOrder = b.SortOrder, CreatedAt = b.CreatedAt
        });
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] SaveCreditBundleRequest req)
    {
        var entity = new CreditBundle
        {
            Id = Guid.NewGuid(), Name = req.Name, Credits = req.Credits, Price = req.Price,
            Currency = req.Currency, IsActive = req.IsActive, SortOrder = req.SortOrder, CreatedAt = DateTime.UtcNow
        };
        db.CreditBundles.Add(entity);
        await db.SaveChangesAsync();
        return Ok(new CreditBundleDto
        {
            Id = entity.Id, Name = entity.Name, Credits = entity.Credits, Price = entity.Price,
            Currency = entity.Currency, IsActive = entity.IsActive, SortOrder = entity.SortOrder, CreatedAt = entity.CreatedAt
        });
    }

    [HttpPatch("{id:guid}")]
    public async Task<IActionResult> Update(Guid id, [FromBody] SaveCreditBundleRequest req)
    {
        var entity = await db.CreditBundles.FindAsync(id);
        if (entity is null) return NotFound();
        entity.Name = req.Name; entity.Credits = req.Credits; entity.Price = req.Price;
        entity.Currency = req.Currency; entity.IsActive = req.IsActive; entity.SortOrder = req.SortOrder;
        await db.SaveChangesAsync();
        return Ok(new CreditBundleDto
        {
            Id = entity.Id, Name = entity.Name, Credits = entity.Credits, Price = entity.Price,
            Currency = entity.Currency, IsActive = entity.IsActive, SortOrder = entity.SortOrder, CreatedAt = entity.CreatedAt
        });
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id)
    {
        var entity = await db.CreditBundles.FindAsync(id);
        if (entity is null) return NotFound();
        db.CreditBundles.Remove(entity);
        await db.SaveChangesAsync();
        return NoContent();
    }
}
