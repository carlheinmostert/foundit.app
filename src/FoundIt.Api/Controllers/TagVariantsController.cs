using System.Text.Json;
using FoundIt.Api.Data;
using FoundIt.Shared.Models;
using FoundIt.Shared.Models.DTOs.TagVariants;
using FoundIt.Shared.Models.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FoundIt.Api.Controllers;

[ApiController]
[Route("v1/tag-variants")]
public sealed class TagVariantsController(AppDbContext db) : ControllerBase
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    [HttpGet]
    [AllowAnonymous]
    public async Task<IActionResult> GetAll()
    {
        var variants = await db.TagVariants
            .Where(v => v.IsActive)
            .OrderBy(v => v.SortOrder)
            .AsNoTracking()
            .ToListAsync();

        return Ok(variants.Select(ToDto));
    }

    /// <summary>
    /// Returns the active, self-print-eligible tag variants. SelfPrintPage
    /// caches this once on load and filters client-side per active sheet
    /// layout, which avoids a round trip on every layout switch and lets
    /// the page auto-select the first layout that has matches.
    /// </summary>
    [HttpGet("self-print-compatible")]
    public async Task<IActionResult> GetSelfPrintCompatible()
    {
        var eligible = await db.TagVariants
            .Where(v => v.IsActive && v.IsSelfPrintEligible)
            .OrderBy(v => v.SortOrder)
            .AsNoTracking()
            .ToListAsync();

        return Ok(eligible.Select(ToDto));
    }

    [HttpGet("{id:guid}")]
    [AllowAnonymous]
    public async Task<IActionResult> GetById(Guid id)
    {
        var variant = await db.TagVariants
            .AsNoTracking()
            .FirstOrDefaultAsync(v => v.Id == id);

        if (variant is null)
            return NotFound();

        return Ok(ToDto(variant));
    }

    [HttpPost]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Create([FromBody] SaveTagVariantRequest request)
    {
        var variant = new TagVariant
        {
            Id = Guid.NewGuid(),
            Name = request.Name,
            Description = request.Description,
            ConfigJson = JsonSerializer.Serialize(request.Config, JsonOptions),
            IsActive = request.IsActive,
            IsSelfPrintEligible = request.IsSelfPrintEligible,
            IsPrePrintEligible = request.IsPrePrintEligible,
            IsOrderPrintEligible = request.IsOrderPrintEligible,
            IsIronOnEligible = request.IsIronOnEligible,
            IsClothingLabelEligible = request.IsClothingLabelEligible,
            SortOrder = request.SortOrder,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        db.TagVariants.Add(variant);
        await db.SaveChangesAsync();

        return CreatedAtAction(nameof(GetById), new { id = variant.Id }, ToDto(variant));
    }

    [HttpPatch("{id:guid}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Update(Guid id, [FromBody] SaveTagVariantRequest request)
    {
        var variant = await db.TagVariants.FindAsync(id);
        if (variant is null)
            return NotFound();

        variant.Name = request.Name;
        variant.Description = request.Description;
        variant.ConfigJson = JsonSerializer.Serialize(request.Config, JsonOptions);
        variant.IsActive = request.IsActive;
        variant.IsSelfPrintEligible = request.IsSelfPrintEligible;
        variant.IsPrePrintEligible = request.IsPrePrintEligible;
        variant.IsOrderPrintEligible = request.IsOrderPrintEligible;
        variant.IsIronOnEligible = request.IsIronOnEligible;
        variant.IsClothingLabelEligible = request.IsClothingLabelEligible;
        variant.SortOrder = request.SortOrder;
        variant.UpdatedAt = DateTime.UtcNow;

        await db.SaveChangesAsync();

        return Ok(ToDto(variant));
    }

    [HttpDelete("{id:guid}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Delete(Guid id)
    {
        var variant = await db.TagVariants.FindAsync(id);
        if (variant is null)
            return NotFound();

        variant.IsActive = false;
        variant.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync();

        return NoContent();
    }

    private static TagVariantDto ToDto(TagVariant v) => new()
    {
        Id = v.Id,
        Name = v.Name,
        Description = v.Description,
        Config = JsonSerializer.Deserialize<TagVariantConfig>(v.ConfigJson, JsonOptions) ?? new(),
        IsActive = v.IsActive,
        IsSelfPrintEligible = v.IsSelfPrintEligible,
        IsPrePrintEligible = v.IsPrePrintEligible,
        IsOrderPrintEligible = v.IsOrderPrintEligible,
        IsIronOnEligible = v.IsIronOnEligible,
        IsClothingLabelEligible = v.IsClothingLabelEligible,
        SortOrder = v.SortOrder
    };
}
