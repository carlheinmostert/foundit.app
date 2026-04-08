using FoundIt.Api.Data;
using FoundIt.Shared.Models.DTOs.Admin;
using FoundIt.Shared.Models.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FoundIt.Api.Controllers.Admin;

[ApiController, Authorize, Route("v1/admin/print-templates")]
public sealed class AdminPrintTemplatesController(AppDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var items = await db.PrintTemplates
            .OrderBy(t => t.WidthMm).ThenBy(t => t.HeightMm)
            .Select(t => new PrintTemplateAdminDto
            {
                Id = t.Id, Name = t.Name, WidthMm = t.WidthMm, HeightMm = t.HeightMm, Shape = t.Shape,
                ShowBrandText = t.ShowBrandText, ShowTagline = t.ShowTagline, AllowName = t.AllowName,
                BleedMm = t.BleedMm, IsActive = t.IsActive, SortOrder = t.SortOrder, CreatedAt = t.CreatedAt
            })
            .AsNoTracking().ToListAsync();
        return Ok(items);
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Get(Guid id)
    {
        var t = await db.PrintTemplates.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id);
        if (t is null) return NotFound();
        return Ok(new PrintTemplateAdminDto
        {
            Id = t.Id, Name = t.Name, WidthMm = t.WidthMm, HeightMm = t.HeightMm, Shape = t.Shape,
            ShowBrandText = t.ShowBrandText, ShowTagline = t.ShowTagline, AllowName = t.AllowName,
            BleedMm = t.BleedMm, IsActive = t.IsActive, SortOrder = t.SortOrder, CreatedAt = t.CreatedAt
        });
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] SavePrintTemplateRequest req)
    {
        var entity = new PrintTemplate
        {
            Id = Guid.NewGuid(), Name = req.Name, WidthMm = req.WidthMm, HeightMm = req.HeightMm,
            Shape = req.Shape, ShowBrandText = req.ShowBrandText, ShowTagline = req.ShowTagline,
            AllowName = req.AllowName, BleedMm = req.BleedMm, IsActive = req.IsActive,
            SortOrder = req.SortOrder, CreatedAt = DateTime.UtcNow
        };
        db.PrintTemplates.Add(entity);
        await db.SaveChangesAsync();
        return Ok(new PrintTemplateAdminDto
        {
            Id = entity.Id, Name = entity.Name, WidthMm = entity.WidthMm, HeightMm = entity.HeightMm,
            Shape = entity.Shape, ShowBrandText = entity.ShowBrandText, ShowTagline = entity.ShowTagline,
            AllowName = entity.AllowName, BleedMm = entity.BleedMm, IsActive = entity.IsActive,
            SortOrder = entity.SortOrder, CreatedAt = entity.CreatedAt
        });
    }

    [HttpPatch("{id:guid}")]
    public async Task<IActionResult> Update(Guid id, [FromBody] SavePrintTemplateRequest req)
    {
        var entity = await db.PrintTemplates.FindAsync(id);
        if (entity is null) return NotFound();
        entity.Name = req.Name; entity.WidthMm = req.WidthMm; entity.HeightMm = req.HeightMm;
        entity.Shape = req.Shape; entity.ShowBrandText = req.ShowBrandText; entity.ShowTagline = req.ShowTagline;
        entity.AllowName = req.AllowName; entity.BleedMm = req.BleedMm; entity.IsActive = req.IsActive;
        entity.SortOrder = req.SortOrder;
        await db.SaveChangesAsync();
        return Ok(new PrintTemplateAdminDto
        {
            Id = entity.Id, Name = entity.Name, WidthMm = entity.WidthMm, HeightMm = entity.HeightMm,
            Shape = entity.Shape, ShowBrandText = entity.ShowBrandText, ShowTagline = entity.ShowTagline,
            AllowName = entity.AllowName, BleedMm = entity.BleedMm, IsActive = entity.IsActive,
            SortOrder = entity.SortOrder, CreatedAt = entity.CreatedAt
        });
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id)
    {
        var entity = await db.PrintTemplates.FindAsync(id);
        if (entity is null) return NotFound();
        db.PrintTemplates.Remove(entity);
        await db.SaveChangesAsync();
        return NoContent();
    }
}
