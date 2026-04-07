using System.Text;
using System.Text.RegularExpressions;
using FoundIt.Shared.Helpers;
using FoundIt.Shared.Models;
using QRCoder;

namespace FoundIt.Web.Components.Shared;

public static class TagVariantSvgExporter
{
    private static readonly Dictionary<string, (string File, double Width, double Height)> Logos = new()
    {
        ["stacked"] = ("logo.svg", 300, 335),
        ["inline"] = ("logo-inline.svg", 475.8, 80),
        ["motif"] = ("logo-motif.svg", 200, 200),
        ["text-only"] = ("logo-textonly.svg", 391, 79.5),
        ["powered-by"] = ("logo-powered-by.svg", 327.3, 80)
    };

    // Cache is static — cleared on app restart. If logos change at runtime, restart the app.
    private static readonly Dictionary<string, string> LogoDataUriCache = new();

    public static string Export(TagVariantConfig cfg, string webRootPath, int baseSize = 400)
    {
        var sb = new StringBuilder(8192);
        var ratio = cfg.AspectRatio > 0 ? cfg.AspectRatio : 1.0;
        var isCircle = cfg.Layout == "circular";

        int w, h;
        if (isCircle) { w = baseSize; h = baseSize; }
        else
        {
            w = (int)Math.Round(Math.Sqrt(baseSize * baseSize * ratio));
            h = (int)Math.Round(Math.Sqrt(baseSize * baseSize / ratio));
        }

        // Zone heights: based on baseSize (matching preview), QR gets the remainder
        var logoH = cfg.Zones.Logo ? (int)Math.Round(baseSize * cfg.Logo.HeightPct / 100) : 0;
        var ctaH = cfg.Zones.Cta ? (int)Math.Round(baseSize * cfg.Cta.HeightPct / 100) : 0;
        var nameH = cfg.Zones.Name ? (int)Math.Round(baseSize * cfg.Name.HeightPct / 100) : 0;
        var qrH = Math.Max(h - logoH - ctaH - nameH, 20);

        // Resolve all colours
        var logoBg = R(cfg.Logo.BackgroundColour);
        var ctaBg = R(cfg.Cta.BackgroundColour);
        var zoneBg = R(cfg.QrArea.BackgroundColour);
        var qrModuleCol = R(cfg.QrArea.QrColour);
        var qrBgCol = R(cfg.QrArea.QrBackgroundColour);
        var nameBg = R(cfg.Name.BackgroundColour);
        var ctaCol = R(cfg.Cta.Colour);
        var nameCol = R(cfg.Name.Colour);
        var cLogoBg = R(cfg.QrArea.CentreLogoBackgroundColour);

        // Name text
        var firstName = (cfg.Name.FirstName ?? "").Trim();
        var surname = (cfg.Name.Surname ?? "").Trim();
        var fullName = cfg.Name.ShowSurname && surname.Length > 0 ? $"{firstName} {surname}" : firstName;

        var ctaFontSize = Math.Max((int)Math.Round(baseSize * cfg.Cta.SizePct / 100), 8);
        var nameFontSize = Math.Max((int)Math.Round(baseSize * cfg.Name.SizePct / 100), 10);

        // --- SVG header ---
        sb.AppendLine($"<svg xmlns=\"http://www.w3.org/2000/svg\" xmlns:xlink=\"http://www.w3.org/1999/xlink\" viewBox=\"0 0 {w} {h}\">");

        // Defs: outer shape clip only
        var cornerR = isCircle ? w / 2 : 20;
        sb.AppendLine("<defs>");
        sb.Append("<clipPath id=\"shape\">");
        if (isCircle) sb.Append($"<circle cx=\"{w / 2}\" cy=\"{h / 2}\" r=\"{w / 2}\"/>");
        else sb.Append($"<rect width=\"{w}\" height=\"{h}\" rx=\"{cornerR}\"/>");
        sb.AppendLine("</clipPath>");
        sb.AppendLine("</defs>");

        sb.AppendLine("<g clip-path=\"url(#shape)\">");

        // Full background
        sb.AppendLine($"<rect width=\"{w}\" height=\"{h}\" fill=\"{zoneBg}\"/>");

        // --- Render zones in order ---
        var y = 0;

        // Logo zone
        if (cfg.Zones.Logo)
        {
            sb.AppendLine($"<rect x=\"0\" y=\"{y}\" width=\"{w}\" height=\"{logoH}\" fill=\"{logoBg}\"/>");
            EmitLogoImage(sb, cfg.Logo.Variant, w, y, logoH, webRootPath);
            y += logoH;
        }

        // CTA after logo
        if (cfg.Zones.Cta && cfg.CtaPosition == "afterBanner")
        {
            EmitCta(sb, cfg, w, y, ctaH, ctaBg, ctaCol, ctaFontSize);
            y += ctaH;
        }

        // QR zone — wrapped in nested <svg> for overflow clipping (matches preview's overflow:hidden)
        sb.AppendLine($"<svg x=\"0\" y=\"{y}\" width=\"{w}\" height=\"{qrH}\" viewBox=\"0 0 {w} {qrH}\" overflow=\"hidden\">");
        sb.AppendLine($"<rect width=\"{w}\" height=\"{qrH}\" fill=\"{zoneBg}\"/>");
        EmitQrCode(sb, cfg, w, 0, qrH, qrModuleCol, qrBgCol, cLogoBg, baseSize, webRootPath);
        sb.AppendLine("</svg>");
        y += qrH;

        // CTA after QR
        if (cfg.Zones.Cta && cfg.CtaPosition == "afterQr")
        {
            EmitCta(sb, cfg, w, y, ctaH, ctaBg, ctaCol, ctaFontSize);
            y += ctaH;
        }

        // Name zone
        if (cfg.Zones.Name && fullName.Length > 0)
        {
            sb.AppendLine($"<rect x=\"0\" y=\"{y}\" width=\"{w}\" height=\"{nameH}\" fill=\"{nameBg}\"/>");
            var nx = (int)Math.Round(w * cfg.Name.NameXPct / 100);
            var ny = (int)Math.Round(y + nameH * (1 - cfg.Name.NameYPct / 100));
            var nw = cfg.Name.Bold ? "700" : "400";
            var nf = Esc(cfg.Name.Font);
            if (cfg.Name.SurnameBelow && cfg.Name.ShowSurname && surname.Length > 0)
            {
                var gap = (int)(nameFontSize * 1.2);
                sb.AppendLine($"<text x=\"{nx}\" y=\"{ny - gap / 2}\" text-anchor=\"middle\" dy=\"0.35em\" font-family=\"{nf}\" font-size=\"{nameFontSize}\" font-weight=\"{nw}\" fill=\"{nameCol}\">{Esc(firstName)}</text>");
                sb.AppendLine($"<text x=\"{nx}\" y=\"{ny + gap / 2}\" text-anchor=\"middle\" dy=\"0.35em\" font-family=\"{nf}\" font-size=\"{nameFontSize}\" font-weight=\"{nw}\" fill=\"{nameCol}\">{Esc(surname)}</text>");
            }
            else
            {
                sb.AppendLine($"<text x=\"{nx}\" y=\"{ny}\" text-anchor=\"middle\" dy=\"0.35em\" font-family=\"{nf}\" font-size=\"{nameFontSize}\" font-weight=\"{nw}\" fill=\"{nameCol}\">{Esc(fullName)}</text>");
            }
            y += nameH;
        }

        // CTA after name
        if (cfg.Zones.Cta && cfg.CtaPosition == "afterName")
        {
            EmitCta(sb, cfg, w, y, ctaH, ctaBg, ctaCol, ctaFontSize);
        }

        sb.AppendLine("</g>");
        sb.AppendLine("</svg>");
        return sb.ToString();
    }

    private static void EmitCta(StringBuilder sb, TagVariantConfig cfg, int w, int y, int ctaH, string bg, string col, int fontSize)
    {
        sb.AppendLine($"<rect x=\"0\" y=\"{y}\" width=\"{w}\" height=\"{ctaH}\" fill=\"{bg}\"/>");
        var cx = (int)Math.Round(w * cfg.Cta.CtaXPct / 100);
        var cy = (int)Math.Round(y + ctaH * (1 - cfg.Cta.CtaYPct / 100));
        var fw = cfg.Cta.Bold ? "700" : "400";
        sb.AppendLine($"<text x=\"{cx}\" y=\"{cy}\" text-anchor=\"middle\" dy=\"0.35em\" font-family=\"{Esc(cfg.Cta.Font)}\" font-size=\"{fontSize}\" font-weight=\"{fw}\" fill=\"{col}\">{Esc(cfg.Cta.Text)}</text>");
    }

    private static void EmitLogoImage(StringBuilder sb, string? variant, int w, int y, int zoneH, string webRootPath)
    {
        var key = variant ?? "motif";
        if (!Logos.ContainsKey(key)) key = "motif";
        var logo = Logos[key];
        var href = GetLogoDataUri(logo.File, webRootPath);
        if (href is null) return;

        // Fit logo inside 90% width x 80% height of the zone, centred
        var logoAspect = logo.Width / logo.Height;
        var maxW = w * 0.9;
        var maxH = zoneH * 0.8;
        double dw, dh;
        if (maxW / logoAspect <= maxH) { dw = maxW; dh = maxW / logoAspect; }
        else { dh = maxH; dw = maxH * logoAspect; }
        var dx = (int)Math.Round((w - dw) / 2);
        var dy = (int)Math.Round(y + (zoneH - dh) / 2);

        sb.AppendLine($"<image xlink:href=\"{href}\" x=\"{dx}\" y=\"{dy}\" width=\"{(int)Math.Round(dw)}\" height=\"{(int)Math.Round(dh)}\"/>");
    }

    private static void EmitQrCode(StringBuilder sb, TagVariantConfig cfg, int w, int qrY, int qrH, string moduleCol, string bgCol, string cLogoBg, int baseSize, string webRootPath)
    {
        // Padding from config
        var padPct = cfg.QrArea.QrPaddingPct;
        var padH = (int)Math.Round(qrH * padPct / 100);
        var padW = (int)Math.Round(w * padPct / 100);

        // QR background fills the zone (minus padding)
        var bgX = padW;
        var bgY = qrY + padH;
        var bgW = w - padW * 2;
        var bgH = qrH - padH * 2;
        sb.AppendLine($"<rect x=\"{bgX}\" y=\"{bgY}\" width=\"{bgW}\" height=\"{bgH}\" fill=\"{bgCol}\"/>");

        // QR modules are square, sized to fit the smaller dimension
        var qrSquare = Math.Min(bgW, bgH);

        var qrGen = new QRCodeGenerator();
        var qrData = qrGen.CreateQrCode("https://foundthat.app/preview-sample", QRCodeGenerator.ECCLevel.H);
        var matrix = qrData.ModuleMatrix;
        var count = matrix.Count;
        var modSize = qrSquare / count;
        var gridSize = modSize * count;
        // Centre the square QR grid within the bg rect
        var qrX = bgX + (bgW - gridSize) / 2;
        var qrY2 = bgY + (bgH - gridSize) / 2;

        for (var r = 0; r < count; r++)
        {
            for (var c = 0; c < count; c++)
            {
                if (matrix[r][c])
                {
                    sb.AppendLine($"<rect x=\"{qrX + c * modSize}\" y=\"{qrY2 + r * modSize}\" width=\"{modSize}\" height=\"{modSize}\" fill=\"{moduleCol}\"/>");
                }
            }
        }

        // Centre logo
        if (cfg.QrArea.ShowCentreLogo)
        {
            var logoPct = cfg.QrArea.CentreLogoSizePct > 0 ? cfg.QrArea.CentreLogoSizePct : 18;
            var logoSize = (int)Math.Round(qrSquare * logoPct / 100);
            var outerR = (logoSize + 4) / 2;
            var cx = qrX + gridSize / 2;
            var cy = qrY2 + gridSize / 2;

            // Circle background
            sb.AppendLine($"<circle cx=\"{cx}\" cy=\"{cy}\" r=\"{outerR}\" fill=\"{cLogoBg}\"/>");

            // Logo image — clipped to circle via nested <svg> with overflow hidden
            var logoKey = cfg.QrArea.CentreLogoVariant ?? "motif";
            if (!Logos.ContainsKey(logoKey)) logoKey = "motif";
            var href = GetLogoDataUri(Logos[logoKey].File, webRootPath);
            if (href is not null)
            {
                var imgX = cx - logoSize / 2;
                var imgY = cy - logoSize / 2;
                // Use a nested <svg> for reliable circular clipping
                sb.AppendLine($"<svg x=\"{imgX}\" y=\"{imgY}\" width=\"{logoSize}\" height=\"{logoSize}\" viewBox=\"0 0 {logoSize} {logoSize}\">");
                sb.AppendLine($"<defs><clipPath id=\"cClip\"><circle cx=\"{logoSize / 2}\" cy=\"{logoSize / 2}\" r=\"{logoSize / 2}\"/></clipPath></defs>");
                sb.AppendLine($"<image xlink:href=\"{href}\" width=\"{logoSize}\" height=\"{logoSize}\" clip-path=\"url(#cClip)\"/>");
                sb.AppendLine("</svg>");
            }
        }
    }

    private static string? GetLogoDataUri(string fileName, string webRootPath)
    {
        if (LogoDataUriCache.TryGetValue(fileName, out var cached))
            return cached;

        var path = Path.Combine(webRootPath, "brand", fileName);
        if (!File.Exists(path)) return null;

        var content = File.ReadAllText(path);

        // Try extracting embedded PNG data URI first (legacy bitmap-wrapped SVGs)
        var pngMatch = Regex.Match(content, @"data:image/png;base64,[A-Za-z0-9+/=]+");
        if (pngMatch.Success)
        {
            LogoDataUriCache[fileName] = pngMatch.Value;
            return pngMatch.Value;
        }

        // True vector SVG — embed as SVG data URI
        var bytes = File.ReadAllBytes(path);
        var dataUri = $"data:image/svg+xml;base64,{Convert.ToBase64String(bytes)}";
        LogoDataUriCache[fileName] = dataUri;
        return dataUri;
    }

    private static string R(string name) => BrandColours.Resolve(name);

    private static string Esc(string? text) =>
        (text ?? "").Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;").Replace("\"", "&quot;");
}
