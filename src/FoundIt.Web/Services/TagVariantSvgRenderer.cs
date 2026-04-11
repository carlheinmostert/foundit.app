using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using FoundIt.Shared.Models;
using FoundIt.Web.Components.Shared;
using Microsoft.AspNetCore.Hosting;

namespace FoundIt.Web.Services;

/// <summary>
/// Single entry point for every place in the app that needs a rendered tag
/// variant SVG — variant chips, printable sheet cells, pre-print batch
/// previews, whatever comes next. Wraps <see cref="TagVariantPdfExporter"/>
/// (the same renderer the admin TagVariantEditor uses) and memoises results
/// per Blazor circuit so a chip list with 20 variants doesn't pay the
/// QuestPDF + QR encode cost on every render.
///
/// There is intentionally no second rendering path anywhere in the code
/// base — if you need a tag variant picture, come through here. If you find
/// yourself writing a DOM composition of divs and imgs to approximate a
/// variant, stop and use this instead.
/// </summary>
public sealed class TagVariantSvgRenderer
{
    private readonly IWebHostEnvironment _env;
    private readonly Dictionary<string, string> _cache = new();

    public TagVariantSvgRenderer(IWebHostEnvironment env)
    {
        _env = env;
    }

    /// <summary>
    /// Render (or retrieve from cache) the SVG markup for a tag variant at
    /// the given physical cell size. The returned string is ready to embed
    /// via <c>(MarkupString)</c> inside a <c>&lt;div&gt;</c> sized to the
    /// same cell dimensions.
    /// </summary>
    /// <param name="config">Variant design config.</param>
    /// <param name="cellWidthMm">Physical cell width in millimetres.</param>
    /// <param name="cellHeightMm">Physical cell height in millimetres.</param>
    /// <param name="overrides">Per-item overrides (real QR payload, name, etc).</param>
    public string Render(
        TagVariantConfig config,
        double cellWidthMm,
        double cellHeightMm,
        TagVariantOverrides? overrides = null)
    {
        var key = BuildKey(config, cellWidthMm, cellHeightMm, overrides);
        if (_cache.TryGetValue(key, out var cached)) return cached;

        // sizeMm = geometric mean of cell W × H so the exporter lays out the
        // tag at wMm × hMm = cellWidthMm × cellHeightMm when the variant
        // aspect matches the cell. Mismatched aspects get letterboxed by CSS
        // (svg width:100% height:100%) in the consuming component.
        var sizeMm = (float)Math.Sqrt(cellWidthMm * cellHeightMm);
        var svg = TagVariantPdfExporter.RenderToSvg(config, _env.WebRootPath, sizeMm, overrides);
        _cache[key] = svg;
        return svg;
    }

    private static string BuildKey(
        TagVariantConfig config,
        double cellWidthMm,
        double cellHeightMm,
        TagVariantOverrides? overrides)
    {
        // Hash the serialized inputs so semantically identical configs share
        // a cache entry, even across separate DTO instances. The hash keeps
        // the key bounded regardless of config size.
        var payload = JsonSerializer.Serialize(new
        {
            config,
            cellWidthMm,
            cellHeightMm,
            overrides,
        });
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(payload));
        return Convert.ToHexString(bytes);
    }
}
