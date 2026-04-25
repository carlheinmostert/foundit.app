using QRCoder;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Drawing.Processing;
using SixLabors.ImageSharp.Formats.Png;
using SixLabors.ImageSharp.PixelFormats;
using SixLabors.ImageSharp.Processing;
using SixLabors.Fonts;

namespace FoundIt.Api.Services;

/// <summary>
/// Generates branded QR code images with FoundIt branding:
/// lime modules on black, brand text, tagline, optional name.
/// </summary>
public sealed class BrandedQrService
{
    private static readonly Color LimeGreen = Color.ParseHex("#7fff4f");
    private static readonly Color Black = Color.ParseHex("#000000");
    private static readonly Color Grey = Color.ParseHex("#8a8f9a");
    private static readonly Color White = Color.ParseHex("#ffffff");

    // Canvas dimensions
    private const int CanvasWidth = 600;
    private const int QrSize = 420;
    private const int QrTop = 40;

    /// <summary>
    /// Generates a branded QR code PNG.
    /// </summary>
    public byte[] Generate(string url, string? familyMemberName = null, bool showNameOnTag = false)
    {
        // 1. Generate raw QR
        var qrGenerator = new QRCodeGenerator();
        var qrCodeData = qrGenerator.CreateQrCode(url, QRCodeGenerator.ECCLevel.H);
        var qrCode = new PngByteQRCode(qrCodeData);
        var rawQrBytes = qrCode.GetGraphic(20, new byte[] { 127, 255, 79 }, new byte[] { 0, 0, 0 });

        // 2. Determine canvas height based on content
        var showName = showNameOnTag && !string.IsNullOrWhiteSpace(familyMemberName);
        var canvasHeight = CanvasWidth; // Start square
        canvasHeight += 80; // Space for "foundthat.app" text
        canvasHeight += 30; // Space for tagline
        if (showName) canvasHeight += 40; // Space for name

        // 3. Create branded canvas
        using var canvas = new Image<Rgba32>(CanvasWidth, canvasHeight, Black);

        // 4. Draw QR code centred
        using var rawQrImage = Image.Load<Rgba32>(rawQrBytes);
        rawQrImage.Mutate(x => x.Resize(QrSize, QrSize));
        var qrLeft = (CanvasWidth - QrSize) / 2;
        canvas.Mutate(x => x.DrawImage(rawQrImage, new Point(qrLeft, QrTop), 1f));

        // 5. Draw checkmark logo in centre of QR (white circle with lime checkmark)
        var logoSize = QrSize / 5; // ~20% of QR
        var logoCx = qrLeft + QrSize / 2;
        var logoCy = QrTop + QrSize / 2;
        var logoRect = new RectangleF(logoCx - logoSize / 2, logoCy - logoSize / 2, logoSize, logoSize);

        // White circle background for logo
        canvas.Mutate(x => x.Fill(White, new SixLabors.ImageSharp.Drawing.EllipsePolygon(
            new PointF(logoCx, logoCy), logoSize / 2)));

        // Lime checkmark drawn as lines
        var checkPad = logoSize * 0.25f;
        var checkLeft = logoCx - logoSize / 2 + checkPad;
        var checkBottom = logoCy + logoSize * 0.1f;
        var checkMid = logoCx - logoSize * 0.08f;
        var checkMidY = logoCy + logoSize * 0.22f;
        var checkRight = logoCx + logoSize / 2 - checkPad;
        var checkTop = logoCy - logoSize * 0.2f;

        var checkPen = new SolidPen(LimeGreen, logoSize * 0.12f);
        canvas.Mutate(x => x.DrawLine(checkPen,
            new PointF(checkLeft, checkBottom),
            new PointF(checkMid, checkMidY),
            new PointF(checkRight, checkTop)));

        // 6. Draw text below QR
        var textY = QrTop + QrSize + 20;

        // Load fonts — try brand fonts, fall back to system defaults
        var brandFont = ResolveFont("Fraunces", 32, FontStyle.Bold);
        var taglineFont = ResolveFont("DM Sans", 14, FontStyle.Regular);
        var nameFont = ResolveFont("DM Sans", 18, FontStyle.Regular);

        var brandTextOptions = new RichTextOptions(brandFont)
        {
            Origin = new PointF(CanvasWidth / 2f, textY),
            HorizontalAlignment = HorizontalAlignment.Center,
        };
        canvas.Mutate(x => x.DrawText(brandTextOptions, "foundthat.app", White));
        textY += 44;

        // "LOST · FOUND · RETURNED" — tagline

        var taglineOptions = new RichTextOptions(taglineFont)
        {
            Origin = new PointF(CanvasWidth / 2f, textY),
            HorizontalAlignment = HorizontalAlignment.Center,
        };
        canvas.Mutate(x => x.DrawText(taglineOptions, "LOST  ·  FOUND  ·  RETURNED", Grey));
        textY += 30;

        // Optional family member name
        if (showName)
        {
            // Divider line
            var dividerY = textY;
            var divPen = new SolidPen(Grey, 1);
            canvas.Mutate(x => x.DrawLine(divPen,
                new PointF(CanvasWidth * 0.3f, dividerY),
                new PointF(CanvasWidth * 0.7f, dividerY)));
            textY += 14;

            var nameOptions = new RichTextOptions(nameFont)
            {
                Origin = new PointF(CanvasWidth / 2f, textY),
                HorizontalAlignment = HorizontalAlignment.Center,
            };
            canvas.Mutate(x => x.DrawText(nameOptions, familyMemberName!, White));
        }

        // 7. Export as PNG
        using var ms = new MemoryStream();
        canvas.Save(ms, new PngEncoder());
        return ms.ToArray();
    }

    private static Font ResolveFont(string familyName, float size, FontStyle style)
    {
        foreach (var name in new[] { familyName, "Helvetica", "Arial", "DejaVu Sans" })
        {
            try
            {
                if (!SystemFonts.Collection.TryGet(name, out var family))
                    continue;
                // Requested style first; fall back to the family's default style if not available
                try { return family.CreateFont(size, style); }
                catch { return family.CreateFont(size); }
            }
            catch { }
        }

        // Last resort: iterate all installed families and accept any usable style
        foreach (var family in SystemFonts.Collection.Families)
        {
            try { return family.CreateFont(size, style); }
            catch
            {
                try { return family.CreateFont(size); }
                catch { }
            }
        }

        throw new InvalidOperationException(
            "No usable system fonts found. Install fonts-dejavu-core or similar.");
    }
}
