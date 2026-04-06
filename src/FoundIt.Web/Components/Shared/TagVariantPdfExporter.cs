using FoundIt.Shared.Helpers;
using FoundIt.Shared.Models;
using QRCoder;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace FoundIt.Web.Components.Shared;

public static class TagVariantPdfExporter
{
    static TagVariantPdfExporter()
    {
        QuestPDF.Settings.License = LicenseType.Community;
    }

    public static byte[] Export(TagVariantConfig cfg, string webRootPath, float sizeMm = 80)
    {
        var ratio = cfg.AspectRatio > 0 ? cfg.AspectRatio : 1.0;
        var wMm = (float)Math.Round(sizeMm * Math.Sqrt(ratio));
        var hMm = (float)Math.Round(sizeMm * Math.Sqrt(1.0 / ratio));

        // Calculate zone heights in mm
        var logoH = cfg.Zones.Logo ? hMm * (float)(cfg.Logo.HeightPct / 100.0) : 0f;
        var ctaH = cfg.Zones.Cta ? hMm * (float)(cfg.Cta.HeightPct / 100.0) : 0f;
        var nameH = cfg.Zones.Name ? hMm * (float)(cfg.Name.HeightPct / 100.0) : 0f;
        var qrH = hMm - logoH - ctaH - nameH;
        if (qrH < 10) qrH = 10;

        // QR SVG
        var qrSvg = BuildQrSvg(R(cfg.QrArea.QrColour), R(cfg.QrArea.QrBackgroundColour));
        var qrSvgImage = SvgImage.FromText(qrSvg);

        // Name
        var firstName = (cfg.Name.FirstName ?? "").Trim();
        var surname = (cfg.Name.Surname ?? "").Trim();
        var fullName = cfg.Name.ShowSurname && surname.Length > 0 ? $"{firstName} {surname}" : firstName;

        var doc = Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(wMm, hMm, Unit.Millimetre);
                page.Margin(0);

                page.Content()
                    .DefaultTextStyle(x => x.FontFamily("Helvetica"))
                    .Column(col =>
                {
                    // Logo zone — just background colour + text placeholder for now
                    if (cfg.Zones.Logo)
                    {
                        col.Item()
                            .Height(logoH, Unit.Millimetre)
                            .Background(R(cfg.Logo.BackgroundColour))
                            .AlignCenter()
                            .AlignMiddle()
                            .Text("foundit.app")
                            .FontSize(MmToPt(logoH * 0.3f))
                            .FontColor(R("lime"))
                            .Bold();
                    }

                    // CTA after banner
                    if (cfg.Zones.Cta && cfg.CtaPosition == "afterBanner")
                    {
                        col.Item()
                            .Height(ctaH, Unit.Millimetre)
                            .Background(R(cfg.Cta.BackgroundColour))
                            .AlignCenter()
                            .AlignMiddle()
                            .Text(cfg.Cta.Text ?? "SCAN ME")
                            .FontSize(MmToPt(ctaH * 0.4f))
                            .FontColor(R(cfg.Cta.Colour))
                            .Bold();
                    }

                    // QR zone — square QR centred
                    var qrSquare = Math.Min(qrH, wMm) * 0.9f;
                    col.Item()
                        .Height(qrH, Unit.Millimetre)
                        .Background(R(cfg.QrArea.BackgroundColour))
                        .AlignCenter()
                        .AlignMiddle()
                        .Width(qrSquare, Unit.Millimetre)
                        .Height(qrSquare, Unit.Millimetre)
                        .Svg(qrSvgImage);

                    // CTA after QR
                    if (cfg.Zones.Cta && cfg.CtaPosition == "afterQr")
                    {
                        col.Item()
                            .Height(ctaH, Unit.Millimetre)
                            .Background(R(cfg.Cta.BackgroundColour))
                            .AlignCenter()
                            .AlignMiddle()
                            .Text(cfg.Cta.Text ?? "SCAN ME")
                            .FontSize(MmToPt(ctaH * 0.4f))
                            .FontColor(R(cfg.Cta.Colour))
                            .Bold();
                    }

                    // Name zone
                    if (cfg.Zones.Name && fullName.Length > 0)
                    {
                        col.Item()
                            .Height(nameH, Unit.Millimetre)
                            .Background(R(cfg.Name.BackgroundColour))
                            .AlignCenter()
                            .AlignMiddle()
                            .Text(fullName)
                            .FontSize(MmToPt(nameH * 0.4f))
                            .FontColor(R(cfg.Name.Colour))
                            .Bold();
                    }

                    // CTA after name
                    if (cfg.Zones.Cta && cfg.CtaPosition == "afterName")
                    {
                        col.Item()
                            .Height(ctaH, Unit.Millimetre)
                            .Background(R(cfg.Cta.BackgroundColour))
                            .AlignCenter()
                            .AlignMiddle()
                            .Text(cfg.Cta.Text ?? "SCAN ME")
                            .FontSize(MmToPt(ctaH * 0.4f))
                            .FontColor(R(cfg.Cta.Colour))
                            .Bold();
                    }
                });
            });
        });

        using var ms = new MemoryStream();
        doc.GeneratePdf(ms);
        return ms.ToArray();
    }

    private static string BuildQrSvg(string moduleColour, string bgColour)
    {
        var qrGen = new QRCodeGenerator();
        var qrData = qrGen.CreateQrCode("https://foundit.app/preview-sample", QRCodeGenerator.ECCLevel.H);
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

    private static string R(string name) => BrandColours.Resolve(name);
    private static float MmToPt(float mm) => mm * 2.835f;
}
