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
[AllowAnonymous]
[Route("v1/tag-variants")]
public sealed class TagVariantsController(AppDbContext db) : ControllerBase
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    [HttpGet]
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
    /// Returns the active, self-print-eligible tag variants whose
    /// configured aspect ratio is within the requested tolerance of the
    /// caller's cell shape. Used by SelfPrintPage to populate its variant
    /// picker once the user has chosen a sheet layout.
    /// </summary>
    [HttpGet("self-print-compatible")]
    public async Task<IActionResult> GetSelfPrintCompatible(
        [FromQuery] double aspectRatio = 1.0,
        [FromQuery] double tolerance = 0.10,
        [FromQuery] string? shape = null)
    {
        if (aspectRatio <= 0) aspectRatio = 1.0;
        if (tolerance < 0 || tolerance > 1) tolerance = 0.10;

        // We need to filter on a value inside ConfigJson, so pull all eligible
        // rows first and filter in memory. The set is small (a handful of
        // variants), so this is fine.
        var eligible = await db.TagVariants
            .Where(v => v.IsActive && v.IsSelfPrintEligible)
            .OrderBy(v => v.SortOrder)
            .AsNoTracking()
            .ToListAsync();

        var dtos = eligible.Select(ToDto).ToList();

        var matches = dtos
            .Where(v =>
            {
                var variantRatio = v.Config.AspectRatio > 0 ? v.Config.AspectRatio : 1.0;

                // Square cell (1.0) accepts circular variants too — a circle
                // sits naturally inside a 1:1 bounding box.
                if (string.Equals(shape, "Circle", StringComparison.OrdinalIgnoreCase)
                    && string.Equals(v.Config.Layout, "circular", StringComparison.OrdinalIgnoreCase))
                    return true;

                if (string.Equals(shape, "Square", StringComparison.OrdinalIgnoreCase)
                    && string.Equals(v.Config.Layout, "circular", StringComparison.OrdinalIgnoreCase))
                    return true;

                var diff = Math.Abs(variantRatio - aspectRatio);
                return diff / aspectRatio <= tolerance;
            })
            .ToList();

        return Ok(matches);
    }

    [HttpGet("{id:guid}")]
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
            SortOrder = request.SortOrder,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        db.TagVariants.Add(variant);
        await db.SaveChangesAsync();

        return CreatedAtAction(nameof(GetById), new { id = variant.Id }, ToDto(variant));
    }

    [HttpPatch("{id:guid}")]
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
        variant.SortOrder = request.SortOrder;
        variant.UpdatedAt = DateTime.UtcNow;

        await db.SaveChangesAsync();

        return Ok(ToDto(variant));
    }

    [HttpDelete("{id:guid}")]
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
        SortOrder = v.SortOrder
    };
}
