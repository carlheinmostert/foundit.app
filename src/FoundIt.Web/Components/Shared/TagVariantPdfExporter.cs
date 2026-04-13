using System.Globalization;
using FoundIt.Shared.Helpers;
using FoundIt.Shared.Models;
using QRCoder;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace FoundIt.Web.Components.Shared;

/// <summary>
/// Builds a QuestPDF document from a TagVariantConfig.
/// Used for both preview (SVG) and export (PDF) — same layout engine, guaranteed match.
/// </summary>
public static class TagVariantPdfExporter
{
    static TagVariantPdfExporter()
    {
        QuestPDF.Settings.License = LicenseType.Community;
    }

    /// <summary>Render the tag as SVG for the live preview.</summary>
    public static string RenderToSvg(TagVariantConfig cfg, string webRootPath, float sizeMm = 80, TagVariantOverrides? overrides = null)
    {
        var merged = ApplyOverrides(cfg, overrides);
        var qrPayload = overrides?.QrPayload;
        var doc = BuildDocument(merged, webRootPath, sizeMm, qrPayload);
        var svg = doc.GenerateSvg().First();
        svg = EnsureViewBox(svg);
        return ApplyCornerRadius(svg, merged);
    }

    /// <summary>Adds a viewBox to the SVG if missing, based on width/height attributes. Enables CSS scaling.</summary>
    private static string EnsureViewBox(string svg)
    {
        if (svg.Contains("viewBox")) return svg;

        var wMatch = System.Text.RegularExpressions.Regex.Match(svg, @"width=""([\d.]+)""");
        var hMatch = System.Text.RegularExpressions.Regex.Match(svg, @"height=""([\d.]+)""");
        if (!wMatch.Success || !hMatch.Success) return svg;

        var ic = System.Globalization.CultureInfo.InvariantCulture;
        var w = float.Parse(wMatch.Groups[1].Value, ic);
        var h = float.Parse(hMatch.Groups[1].Value, ic);

        var svgTagStart = svg.IndexOf("<svg");
        if (svgTagStart < 0) return svg;
        var insertPos = svg.IndexOf(' ', svgTagStart);
        if (insertPos < 0) return svg;

        return svg.Insert(insertPos, $" viewBox=\"0 0 {w.ToString(ic)} {h.ToString(ic)}\"");
    }

    /// <summary>Render the tag as PDF for export / backend jobs.</summary>
    public static byte[] RenderToPdf(TagVariantConfig cfg, string webRootPath, float sizeMm = 80, TagVariantOverrides? overrides = null)
    {
        // RenderToSvg already applies the QrPayload override.
        var svg = RenderToSvg(cfg, webRootPath, sizeMm, overrides);
        var svgImage = SvgImage.FromText(svg);

        var ratio = cfg.AspectRatio > 0 ? cfg.AspectRatio : 1.0;
        var wMm = (float)Math.Round(sizeMm * Math.Sqrt(ratio));
        var hMm = (float)Math.Round(sizeMm * Math.Sqrt(1.0 / ratio));

        var pdfDoc = Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(wMm, hMm, Unit.Millimetre);
                page.Margin(0);
                page.Content().Svg(svgImage);
            });
        });

        using var ms = new MemoryStream();
        pdfDoc.GeneratePdf(ms);
        return ms.ToArray();
    }

    private static IDocument BuildDocument(TagVariantConfig cfg, string webRootPath, float sizeMm, string? qrPayload = null)
    {
        var ratio = cfg.AspectRatio > 0 ? cfg.AspectRatio : 1.0;
        var wMm = (float)Math.Round(sizeMm * Math.Sqrt(ratio));
        var hMm = (float)Math.Round(sizeMm * Math.Sqrt(1.0 / ratio));

        var logoH = cfg.Zones.Logo ? hMm * (float)(cfg.Logo.HeightPct / 100.0) : 0f;
        var ctaH = cfg.Zones.Cta ? hMm * (float)(cfg.Cta.HeightPct / 100.0) : 0f;
        var nameH = cfg.Zones.Name ? hMm * (float)(cfg.Name.HeightPct / 100.0) : 0f;
        var qrH = Math.Max(hMm - logoH - ctaH - nameH, 5f);

        var qrSvgText = BuildQrSvg(R(cfg.QrArea.QrColour), R(cfg.QrArea.QrBackgroundColour), qrPayload);
        var qrSvgImage = SvgImage.FromText(qrSvgText);

        var firstName = (cfg.Name.FirstName ?? "").Trim();
        var surname = (cfg.Name.Surname ?? "").Trim();
        var fullName = cfg.Name.ShowSurname && surname.Length > 0 ? $"{firstName} {surname}" : firstName;

        return Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(wMm, hMm, Unit.Millimetre);
                page.Margin(0);

                page.Content()
                    .DefaultTextStyle(x => x.FontFamily("Helvetica"))
                    .Column(col =>
                {
                    // === LOGO ZONE ===
                    if (cfg.Zones.Logo)
                    {
                        var logoPath = GetLogoPath(cfg.Logo.Variant, webRootPath);
                        // Constrain width so the logo's aspect ratio fits within zone height
                        var logoInfo = GetLogoDimensions(cfg.Logo.Variant);
                        var logoAr = logoInfo.w / logoInfo.h;
                        var maxLogoW = Math.Min(wMm * 0.95f, logoH * 0.95f * logoAr);
                        col.Item()
                            .Height(logoH, Unit.Millimetre)
                            .Background(R(cfg.Logo.BackgroundColour))
                            .AlignCenter()
                            .AlignMiddle()
                            .Width(maxLogoW, Unit.Millimetre)
                            .Element(c =>
                            {
                                if (logoPath is not null)
                                    c.Svg(SvgImage.FromFile(logoPath));
                                else
                                    c.Text("foundthat.app")
                                     .FontSize(Pt(logoH * 0.3f))
                                     .FontColor(R("lime")).Bold();
                            });
                    }

                    // === CTA AFTER BANNER ===
                    if (cfg.Zones.Cta && cfg.CtaPosition == "afterBanner")
                        EmitCta(col, cfg, ctaH, sizeMm);

                    // === QR ZONE ===
                    var qrPadT = qrH * (float)(cfg.QrArea.QrPaddingTopPct / 100.0);
                    var qrPadB = qrH * (float)(cfg.QrArea.QrPaddingBottomPct / 100.0);
                    var qrPadL = wMm * (float)(cfg.QrArea.QrPaddingLeftPct / 100.0);
                    var qrPadR = wMm * (float)(cfg.QrArea.QrPaddingRightPct / 100.0);
                    var qrAvailH = qrH - qrPadT - qrPadB;
                    var qrAvailW = wMm - qrPadL - qrPadR;
                    var qrSquare = Math.Min(qrAvailH, qrAvailW);
                    col.Item()
                        .Height(qrH, Unit.Millimetre)
                        .Background(R(cfg.QrArea.BackgroundColour))
                        .PaddingTop(qrPadT, Unit.Millimetre)
                        .PaddingBottom(qrPadB, Unit.Millimetre)
                        .PaddingLeft(qrPadL, Unit.Millimetre)
                        .PaddingRight(qrPadR, Unit.Millimetre)
                        .AlignCenter()
                        .AlignMiddle()
                        .Width(qrSquare, Unit.Millimetre)
                        .Height(qrSquare, Unit.Millimetre)
                        .Layers(layers =>
                        {
                            layers.PrimaryLayer().Svg(qrSvgImage);

                            if (cfg.QrArea.ShowCentreLogo)
                            {
                                var cPct = cfg.QrArea.CentreLogoSizePct > 0 ? cfg.QrArea.CentreLogoSizePct : 18;
                                var cSize = qrSquare * (float)(cPct / 100.0);
                                var cLogoPath = GetLogoPath(cfg.QrArea.CentreLogoVariant, webRootPath);
                                var cBgColour = R(cfg.QrArea.CentreLogoBackgroundColour);

                                // Circular background as inline SVG
                                var circleSvg = $"<svg xmlns=\"http://www.w3.org/2000/svg\" viewBox=\"0 0 100 100\"><circle cx=\"50\" cy=\"50\" r=\"50\" fill=\"{cBgColour}\"/></svg>";
                                layers.Layer()
                                    .AlignCenter()
                                    .AlignMiddle()
                                    .Width(cSize, Unit.Millimetre)
                                    .Height(cSize, Unit.Millimetre)
                                    .Svg(SvgImage.FromText(circleSvg));

                                // Logo SVG on top
                                if (cLogoPath is not null)
                                {
                                    var innerSize = cSize * 0.85f;
                                    layers.Layer()
                                        .AlignCenter()
                                        .AlignMiddle()
                                        .Width(innerSize, Unit.Millimetre)
                                        .Height(innerSize, Unit.Millimetre)
                                        .Svg(SvgImage.FromFile(cLogoPath));
                                }
                            }
                        });

                    // === CTA AFTER QR ===
                    if (cfg.Zones.Cta && cfg.CtaPosition == "afterQr")
                        EmitCta(col, cfg, ctaH, sizeMm);

                    // === NAME ZONE ===
                    if (cfg.Zones.Name && fullName.Length > 0)
                    {
                        var nameFontMm = sizeMm * (float)(cfg.Name.SizePct / 100.0);
                        col.Item()
                            .Height(nameH, Unit.Millimetre)
                            .Background(R(cfg.Name.BackgroundColour))
                            .AlignCenter()
                            .AlignMiddle()
                            .Text(fullName)
                            .FontSize(Pt(nameFontMm))
                            .FontColor(R(cfg.Name.Colour))
                            .Bold();
                    }

                    // === CTA AFTER NAME ===
                    if (cfg.Zones.Cta && cfg.CtaPosition == "afterName")
                        EmitCta(col, cfg, ctaH, sizeMm);
                });
            });
        });
    }

    private static void EmitCta(ColumnDescriptor col, TagVariantConfig cfg, float hMm, float sizeMm)
    {
        var ctaFontMm = sizeMm * (float)(cfg.Cta.SizePct / 100.0);
        col.Item()
            .Height(hMm, Unit.Millimetre)
            .Background(R(cfg.Cta.BackgroundColour))
            .AlignCenter()
            .AlignMiddle()
            .Text(cfg.Cta.Text ?? "SCAN ME")
            .FontSize(Pt(ctaFontMm))
            .FontColor(R(cfg.Cta.Colour))
            .Bold();
    }

    private static string BuildQrSvg(string moduleColour, string bgColour, string? payload = null)
    {
        var qrGen = new QRCodeGenerator();
        var effectivePayload = string.IsNullOrWhiteSpace(payload)
            ? "https://foundthat.app/preview-sample"
            : payload!;
        var qrData = qrGen.CreateQrCode(effectivePayload, QRCodeGenerator.ECCLevel.H);
        var svgQr = new SvgQRCode(qrData);
        var dark = System.Drawing.ColorTranslator.FromHtml(moduleColour);
        var light = System.Drawing.ColorTranslator.FromHtml(bgColour);
        return svgQr.GetGraphic(4, dark, light, false, SvgQRCode.SizingMode.ViewBoxAttribute);
    }

    private static string? GetLogoPath(string? variant, string webRootPath)
    {
        var key = variant ?? "motif";
        var files = new Dictionary<string, string>
        {
            ["stacked"] = "logo.svg", ["inline"] = "logo-inline.svg",
            ["motif"] = "logo-motif.svg", ["text-only"] = "logo-textonly.svg",
            ["powered-by"] = "logo-powered-by.svg"
        };
        if (!files.ContainsKey(key)) key = "motif";
        var path = Path.Combine(webRootPath, "brand", files[key]);
        return File.Exists(path) ? path : null;
    }

    private static (float w, float h) GetLogoDimensions(string? variant)
    {
        var key = variant ?? "motif";
        return key switch
        {
            "stacked" => (300, 335),
            "inline" => (475.8f, 80),
            "motif" => (200, 200),
            "text-only" => (391, 79.5f),
            "powered-by" => (327.3f, 80),
            _ => (200, 200)
        };
    }

    private static string ApplyCornerRadius(string svg, TagVariantConfig cfg)
    {
        if (cfg.CornerRadiusPct <= 0) return svg;

        // Extract width/height from the SVG root element
        var wMatch = System.Text.RegularExpressions.Regex.Match(svg, @"width=""([\d.]+)""");
        var hMatch = System.Text.RegularExpressions.Regex.Match(svg, @"height=""([\d.]+)""");
        if (!wMatch.Success || !hMatch.Success) return svg;

        var w = float.Parse(wMatch.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture);
        var h = float.Parse(hMatch.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture);
        var r = Math.Min(w, h) * (float)(cfg.CornerRadiusPct / 100.0);

        var ic = System.Globalization.CultureInfo.InvariantCulture;
        var clipDef = $"<defs><clipPath id=\"rounded\"><rect width=\"{w.ToString(ic)}\" height=\"{h.ToString(ic)}\" rx=\"{r.ToString("F1", ic)}\" ry=\"{r.ToString("F1", ic)}\"/></clipPath></defs>";

        // Find the end of the opening <svg ...> tag (not the XML declaration)
        var svgTagStart = svg.IndexOf("<svg");
        if (svgTagStart < 0) return svg;
        var svgTagEnd = svg.IndexOf('>', svgTagStart) + 1;

        var before = svg[..svgTagEnd];
        var after = svg[svgTagEnd..];

        // Find closing </svg> and wrap content
        var closeIdx = after.LastIndexOf("</svg>");
        if (closeIdx < 0) return svg;
        var content = after[..closeIdx];
        var closing = after[closeIdx..];

        return $"{before}{clipDef}<g clip-path=\"url(#rounded)\">{content}</g>{closing}";
    }

    /// <summary>Merge item-specific overrides into a cloned config.</summary>
    private static TagVariantConfig ApplyOverrides(TagVariantConfig cfg, TagVariantOverrides? overrides)
    {
        if (overrides is null) return cfg;

        // Deep clone via JSON round-trip
        var json = System.Text.Json.JsonSerializer.Serialize(cfg);
        var merged = System.Text.Json.JsonSerializer.Deserialize<TagVariantConfig>(json)!;

        if (overrides.FirstName is not null)
            merged.Name.FirstName = overrides.FirstName;

        if (overrides.Surname is not null)
            merged.Name.Surname = overrides.Surname;

        merged.Zones.Name = overrides.ShowName;
        merged.Name.ShowSurname = overrides.ShowSurname;
        merged.Zones.Cta = overrides.ShowCta;

        if (!string.IsNullOrWhiteSpace(overrides.CtaText))
            merged.Cta.Text = overrides.CtaText;

        return merged;
    }

    private static string R(string name) => BrandColours.Resolve(name);
    private static float Pt(float mm) => mm * 2.835f;
}
