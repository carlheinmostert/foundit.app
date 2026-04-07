using System.Text;
using System.Text.RegularExpressions;
using FoundIt.Shared.Helpers;
using FoundIt.Shared.Models;
using QRCoder;

namespace FoundIt.Web.Components.Shared;

/// <summary>
/// Exports a tag variant as a standalone HTML file.
/// Uses the exact same CSS layout as the Blazor preview — no coordinate math.
/// </summary>
public static class TagVariantHtmlExporter
{
    private static readonly Dictionary<string, (string File, double Width, double Height)> Logos = new()
    {
        ["stacked"] = ("logo.svg", 300, 335),
        ["inline"] = ("logo-inline.svg", 475.8, 80),
        ["motif"] = ("logo-motif.svg", 200, 200),
        ["text-only"] = ("logo-textonly.svg", 391, 79.5),
        ["powered-by"] = ("logo-powered-by.svg", 327.3, 80)
    };

    private static readonly Dictionary<string, string> LogoCache = new();

    public static string Export(TagVariantConfig cfg, string webRootPath, int baseSize = 600)
    {
        var sb = new StringBuilder(4096);

        var ratio = cfg.AspectRatio > 0 ? cfg.AspectRatio : 1.0;
        var isCircle = cfg.Layout == "circular";
        var isRect = cfg.Layout == "horizontal";
        int w, h;
        if (isCircle) { w = baseSize; h = baseSize; }
        else
        {
            w = (int)Math.Round(Math.Sqrt(baseSize * baseSize * ratio));
            h = (int)Math.Round(Math.Sqrt(baseSize * baseSize / ratio));
        }

        var cssClass = isCircle ? "circle" : isRect ? "rectangle" : "";
        var tagClasses = string.IsNullOrEmpty(cssClass) ? "qr-tag" : $"qr-tag {cssClass}";

        // Resolve colours
        var logoBg = R(cfg.Logo.BackgroundColour);
        var ctaBg = R(cfg.Cta.BackgroundColour);
        var zoneBg = R(cfg.QrArea.BackgroundColour);
        var qrModuleCol = R(cfg.QrArea.QrColour);
        var qrBgCol = R(cfg.QrArea.QrBackgroundColour);
        var nameBg = R(cfg.Name.BackgroundColour);
        var ctaCol = R(cfg.Cta.Colour);
        var nameCol = R(cfg.Name.Colour);
        var cLogoBg = R(cfg.QrArea.CentreLogoBackgroundColour);

        // Zone heights (based on baseSize, matching preview)
        var logoH = cfg.Zones.Logo ? (int)Math.Round(baseSize * cfg.Logo.HeightPct / 100) : 0;
        var ctaH = cfg.Zones.Cta ? (int)Math.Round(baseSize * cfg.Cta.HeightPct / 100) : 0;
        var nameH = cfg.Zones.Name ? (int)Math.Round(baseSize * cfg.Name.HeightPct / 100) : 0;
        var ctaFontSize = Math.Max((int)Math.Round(baseSize * cfg.Cta.SizePct / 100), 8);
        var nameFontSize = Math.Max((int)Math.Round(baseSize * cfg.Name.SizePct / 100), 10);

        var firstName = (cfg.Name.FirstName ?? "").Trim();
        var surname = (cfg.Name.Surname ?? "").Trim();
        var fullName = cfg.Name.ShowSurname && surname.Length > 0 ? $"{firstName} {surname}" : firstName;

        // Generate QR SVG
        var qrSvg = BuildQrSvg(qrModuleCol, qrBgCol);

        // Logo data URI
        var logoKey = cfg.Logo.Variant ?? "motif";
        if (!Logos.ContainsKey(logoKey)) logoKey = "motif";
        var logoDataUri = GetLogoDataUri(Logos[logoKey].File, webRootPath);

        var centreLogoKey = cfg.QrArea.CentreLogoVariant ?? "motif";
        if (!Logos.ContainsKey(centreLogoKey)) centreLogoKey = "motif";
        var centreLogoDataUri = GetLogoDataUri(Logos[centreLogoKey].File, webRootPath);

        var centreLogoSize = (int)Math.Round(Math.Min(h - logoH - ctaH - nameH, w) * (cfg.QrArea.CentreLogoSizePct > 0 ? cfg.QrArea.CentreLogoSizePct : 18) / 100);
        var centreLogoOuter = centreLogoSize + 4;

        // --- Build HTML ---
        sb.AppendLine("<!DOCTYPE html>");
        sb.AppendLine("<html lang=\"en\">");
        sb.AppendLine("<head>");
        sb.AppendLine("<meta charset=\"UTF-8\">");
        sb.AppendLine("<meta name=\"viewport\" content=\"width=device-width, initial-scale=1.0\">");
        sb.AppendLine($"<title>Tag Variant — {E(cfg.Variant)}</title>");
        sb.AppendLine("<link href=\"https://fonts.googleapis.com/css2?family=Fraunces:wght@600;700&family=DM+Sans:wght@300;400;500;600;700&display=swap\" rel=\"stylesheet\">");
        sb.AppendLine("<style>");
        sb.AppendLine(GetCss());
        sb.AppendLine("</style>");
        sb.AppendLine("</head>");
        sb.AppendLine("<body>");

        // Tag container
        sb.AppendLine($"<div class=\"{tagClasses}\" style=\"width:{w}px; height:{h}px;\">");

        // --- Zones in order ---
        // Logo
        if (cfg.Zones.Logo)
        {
            var logoSizeStyle = isRect
                ? $"flex:none; width:{(int)Math.Round(w * cfg.Logo.HeightPct / 100)}px;"
                : $"height:{logoH}px; flex-shrink:0;";
            sb.AppendLine($"<div class=\"qr-logo-zone\" style=\"background:{logoBg}; {logoSizeStyle} position:relative; overflow:hidden; display:flex; align-items:center; justify-content:center; padding:{cfg.Logo.PaddingTopPct}% {cfg.Logo.PaddingRightPct}% {cfg.Logo.PaddingBottomPct}% {cfg.Logo.PaddingLeftPct}%;\">");
            if (logoDataUri is not null)
                sb.AppendLine($"  <img src=\"{logoDataUri}\" style=\"max-width:100%; max-height:100%; object-fit:contain;\" />");
            sb.AppendLine("</div>");
        }

        // CTA after banner
        if (cfg.Zones.Cta && cfg.CtaPosition == "afterBanner")
            EmitCta(sb, cfg, ctaH, ctaBg, ctaCol, ctaFontSize, baseSize);

        // QR body (uses flex:1 — the browser handles sizing)
        sb.AppendLine($"<div class=\"qr-body\" style=\"background:{qrBgCol}; flex:1; overflow:hidden; position:relative; padding:{cfg.QrArea.QrPaddingTopPct}% {cfg.QrArea.QrPaddingRightPct}% {cfg.QrArea.QrPaddingBottomPct}% {cfg.QrArea.QrPaddingLeftPct}%;\">");
        sb.AppendLine(qrSvg);

        // Centre logo
        if (cfg.QrArea.ShowCentreLogo && centreLogoDataUri is not null)
        {
            sb.AppendLine($"  <div style=\"position:absolute; top:50%; left:50%; transform:translate(-50%,-50%); width:{centreLogoOuter}px; height:{centreLogoOuter}px; background:{cLogoBg}; border-radius:50%; display:flex; align-items:center; justify-content:center;\">");
            sb.AppendLine($"    <img src=\"{centreLogoDataUri}\" style=\"width:100%; height:100%; object-fit:contain; border-radius:50%;\" />");
            sb.AppendLine("  </div>");
        }
        sb.AppendLine("</div>");

        // CTA after QR
        if (cfg.Zones.Cta && cfg.CtaPosition == "afterQr")
            EmitCta(sb, cfg, ctaH, ctaBg, ctaCol, ctaFontSize, baseSize);

        // Name
        if (cfg.Zones.Name && fullName.Length > 0)
        {
            sb.AppendLine($"<div class=\"name-footer\" style=\"height:{nameH}px; flex-shrink:0; background:{nameBg}; position:relative; overflow:hidden; display:flex; align-items:center; justify-content:center;\">");
            var nameWeight = cfg.Name.Bold ? "700" : "400";
            var nameCssTop = 100 - cfg.Name.NameYPct;
            var nameStyle = $"position:absolute; left:{cfg.Name.NameXPct}%; top:{nameCssTop}%; transform:translate(-50%,-50%); font-family:{E(cfg.Name.Font)}; font-size:{nameFontSize}px; font-weight:{nameWeight}; color:{nameCol}; text-align:center; white-space:nowrap;";
            if (cfg.Name.SurnameBelow && cfg.Name.ShowSurname && surname.Length > 0)
                sb.AppendLine($"  <div style=\"{nameStyle}\">{E(firstName)}<br>{E(surname)}</div>");
            else
                sb.AppendLine($"  <div style=\"{nameStyle}\">{E(fullName)}</div>");
            sb.AppendLine("</div>");
        }

        // CTA after name
        if (cfg.Zones.Cta && cfg.CtaPosition == "afterName")
            EmitCta(sb, cfg, ctaH, ctaBg, ctaCol, ctaFontSize, baseSize);

        sb.AppendLine("</div>"); // close qr-tag
        sb.AppendLine("</body>");
        sb.AppendLine("</html>");
        return sb.ToString();
    }

    private static void EmitCta(StringBuilder sb, TagVariantConfig cfg, int ctaH, string bg, string col, int fontSize, int baseSize)
    {
        var weight = cfg.Cta.Bold ? "700" : "400";
        var cssTop = 100 - cfg.Cta.CtaYPct;
        sb.AppendLine($"<div class=\"cta-zone\" style=\"height:{ctaH}px; background:{bg}; position:relative; overflow:hidden;\">");
        sb.AppendLine($"  <div style=\"position:absolute; left:{cfg.Cta.CtaXPct}%; top:{cssTop}%; transform:translate(-50%,-50%); font-family:{E(cfg.Cta.Font)}; font-size:{fontSize}px; font-weight:{weight}; color:{col}; white-space:nowrap;\">{E(cfg.Cta.Text)}</div>");
        sb.AppendLine("</div>");
    }

    private static string BuildQrSvg(string moduleColour, string bgColour)
    {
        var qrGen = new QRCodeGenerator();
        var qrData = qrGen.CreateQrCode("https://foundthat.app/preview-sample", QRCodeGenerator.ECCLevel.H);
        var svgQr = new SvgQRCode(qrData);
        var dark = System.Drawing.ColorTranslator.FromHtml(moduleColour);
        var light = System.Drawing.ColorTranslator.FromHtml(bgColour);
        return svgQr.GetGraphic(4, dark, light, false, SvgQRCode.SizingMode.ViewBoxAttribute);
    }

    private static string? GetLogoDataUri(string fileName, string webRootPath)
    {
        if (LogoCache.TryGetValue(fileName, out var cached)) return cached;

        var path = Path.Combine(webRootPath, "brand", fileName);
        if (!File.Exists(path)) return null;

        var bytes = File.ReadAllBytes(path);
        var dataUri = $"data:image/svg+xml;base64,{Convert.ToBase64String(bytes)}";
        LogoCache[fileName] = dataUri;
        return dataUri;
    }

    private static string GetCss() => """
        * { margin: 0; padding: 0; box-sizing: border-box; }
        body {
            display: flex;
            justify-content: center;
            align-items: center;
            min-height: 100vh;
            background: #f5f0e8;
            font-family: 'DM Sans', sans-serif;
        }
        .qr-tag {
            border-radius: 20px;
            overflow: hidden;
            box-shadow: 0 6px 30px rgba(0,0,0,0.3);
            display: flex;
            flex-direction: column;
        }
        .qr-logo-zone {
            display: flex;
            align-items: center;
            justify-content: center;
            position: relative;
            overflow: hidden;
        }
        .qr-logo-zone img {
            max-width: 90%;
            max-height: 80%;
            object-fit: contain;
        }
        .qr-body {
            display: flex;
            align-items: center;
            justify-content: center;
            overflow: hidden;
        }
        .qr-body svg {
            width: 100%;
            height: 100%;
            display: block;
        }
        .name-footer {
            flex-shrink: 0;
            display: flex;
            align-items: center;
            justify-content: center;
            position: relative;
            overflow: hidden;
        }
        .cta-zone {
            flex-shrink: 0;
            display: flex;
            align-items: center;
            justify-content: center;
            position: relative;
            overflow: hidden;
        }
        .qr-tag.circle {
            border-radius: 50%;
            aspect-ratio: 1;
        }
        .qr-tag.rectangle {
            flex-direction: row;
        }
        @media print {
            body { background: none; min-height: auto; }
            .qr-tag { box-shadow: none; }
        }
        """;

    private static string R(string name) => BrandColours.Resolve(name);
    private static string E(string? t) => (t ?? "").Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;");
}
