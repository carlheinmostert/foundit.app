using FoundIt.Api.Data;
using FoundIt.Shared.Models.DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FoundIt.Api.Controllers;

[ApiController]
[AllowAnonymous]
[Route("v1/print-templates")]
public sealed class PrintTemplatesController(AppDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var templates = await db.PrintTemplates
            .Where(t => t.IsActive)
            .OrderBy(t => t.SortOrder)
            .Select(t => new PrintTemplateDto
            {
                Id = t.Id,
                Name = t.Name,
                WidthMm = t.WidthMm,
                HeightMm = t.HeightMm,
                Shape = t.Shape,
                ShowBrandText = t.ShowBrandText,
                ShowTagline = t.ShowTagline,
                AllowName = t.AllowName,
                BleedMm = t.BleedMm,
                SortOrder = t.SortOrder,
            })
            .AsNoTracking()
            .ToListAsync();

        return Ok(templates);
    }
}
