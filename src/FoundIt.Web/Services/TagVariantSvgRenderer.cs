using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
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
public sealed partial class TagVariantSvgRenderer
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
    /// <param name="watermark">When true (default), bakes a diagonal "PREVIEW"
    /// overlay into the SVG so screenshots and save-as captures are unusable
    /// for printing. Pass false only for the hidden print container.</param>
    /// <param name="traceId">Optional short trace ID (e.g. session watermark
    /// token) rendered as tiny text at the bottom of the SVG for traceability
    /// on physical prints and PDFs.</param>
    public string Render(
        TagVariantConfig config,
        double cellWidthMm,
        double cellHeightMm,
        TagVariantOverrides? overrides = null,
        bool watermark = true,
        string? traceId = null)
    {
        var key = BuildKey(config, cellWidthMm, cellHeightMm, overrides, watermark, traceId);
        if (_cache.TryGetValue(key, out var cached)) return cached;

        // sizeMm = geometric mean of cell W × H so the exporter lays out the
        // tag at wMm × hMm = cellWidthMm × cellHeightMm when the variant
        // aspect matches the cell. Mismatched aspects get letterboxed by CSS
        // (svg width:100% height:100%) in the consuming component.
        var sizeMm = (float)Math.Sqrt(cellWidthMm * cellHeightMm);
        var svg = TagVariantPdfExporter.RenderToSvg(config, _env.WebRootPath, sizeMm, overrides);

        if (watermark)
            svg = InjectPreviewWatermark(svg);

        if (!string.IsNullOrEmpty(traceId))
            svg = InjectTraceId(svg, traceId);

        _cache[key] = svg;
        return svg;
    }

    // ── Watermark injection ──────────────────────────────────────────────

    [GeneratedRegex(@"viewBox\s*=\s*""([^""]+)""")]
    private static partial Regex ViewBoxRegex();

    private static string InjectPreviewWatermark(string svg)
    {
        var (vbW, vbH) = ParseViewBox(svg);
        if (vbW <= 0 || vbH <= 0) return svg;

        var cx = (vbW / 2).ToString("F1", CultureInfo.InvariantCulture);
        var cy = (vbH / 2).ToString("F1", CultureInfo.InvariantCulture);
        var fontSize = (Math.Min(vbW, vbH) * 0.22).ToString("F1", CultureInfo.InvariantCulture);
        var yStep = (vbH * 0.32).ToString("F1", CultureInfo.InvariantCulture);

        // Three diagonal "PREVIEW" labels spread vertically so cropping one
        // still leaves the others. Baked into the SVG markup — CSS can't hide it.
        var overlay = $"""
            <g opacity="0.13" pointer-events="none">
              <text x="{cx}" y="{cy}" font-size="{fontSize}" fill="#000"
                    font-family="Helvetica,Arial,sans-serif" font-weight="bold"
                    text-anchor="middle" dominant-baseline="central"
                    transform="rotate(-35 {cx} {cy})">PREVIEW</text>
              <text x="{cx}" y="calc-top" font-size="{fontSize}" fill="#000"
                    font-family="Helvetica,Arial,sans-serif" font-weight="bold"
                    text-anchor="middle" dominant-baseline="central"
                    transform="rotate(-35 {cx} calc-top)">PREVIEW</text>
              <text x="{cx}" y="calc-bot" font-size="{fontSize}" fill="#000"
                    font-family="Helvetica,Arial,sans-serif" font-weight="bold"
                    text-anchor="middle" dominant-baseline="central"
                    transform="rotate(-35 {cx} calc-bot)">PREVIEW</text>
            </g>
            """;

        // Replace calc placeholders with actual values
        var topY = (vbH / 2 - double.Parse(yStep, CultureInfo.InvariantCulture)).ToString("F1", CultureInfo.InvariantCulture);
        var botY = (vbH / 2 + double.Parse(yStep, CultureInfo.InvariantCulture)).ToString("F1", CultureInfo.InvariantCulture);
        overlay = overlay.Replace("calc-top", topY).Replace("calc-bot", botY);

        return InsertBeforeClosingSvg(svg, overlay);
    }

    private static string InjectTraceId(string svg, string traceId)
    {
        var (vbW, vbH) = ParseViewBox(svg);
        if (vbW <= 0 || vbH <= 0) return svg;

        var cx = (vbW / 2).ToString("F1", CultureInfo.InvariantCulture);
        var y = (vbH - 1.5).ToString("F1", CultureInfo.InvariantCulture);

        var trace = $"""
            <text x="{cx}" y="{y}" font-size="2" fill="#999"
                  font-family="monospace" text-anchor="middle"
                  opacity="0.3">{traceId}</text>
            """;

        return InsertBeforeClosingSvg(svg, trace);
    }

    private static (double w, double h) ParseViewBox(string svg)
    {
        var match = ViewBoxRegex().Match(svg);
        if (!match.Success) return (0, 0);

        var parts = match.Groups[1].Value.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length < 4) return (0, 0);

        if (double.TryParse(parts[2], CultureInfo.InvariantCulture, out var w) &&
            double.TryParse(parts[3], CultureInfo.InvariantCulture, out var h))
            return (w, h);

        return (0, 0);
    }

    private static string InsertBeforeClosingSvg(string svg, string fragment)
    {
        var idx = svg.LastIndexOf("</svg>", StringComparison.OrdinalIgnoreCase);
        return idx < 0 ? svg : svg.Insert(idx, fragment);
    }

    // ── Cache key ────────────────────────────────────────────────────────

    private static string BuildKey(
        TagVariantConfig config,
        double cellWidthMm,
        double cellHeightMm,
        TagVariantOverrides? overrides,
        bool watermark,
        string? traceId)
    {
        var payload = JsonSerializer.Serialize(new
        {
            config,
            cellWidthMm,
            cellHeightMm,
            overrides,
            watermark,
            traceId,
        });
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(payload));
        return Convert.ToHexString(bytes);
    }
}
