using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Formats.Webp;
using SixLabors.ImageSharp.Processing;

namespace FoundIt.Api.Services;

public sealed class ImageProcessingService : IImageProcessingService
{
    private const int FullImageMaxDimension = 1200;
    private const int ThumbnailMaxDimension = 300;
    private const int FullImageQuality = 80;
    private const int ThumbnailQuality = 70;

    private static readonly HashSet<string> AllowedFormats = new(StringComparer.OrdinalIgnoreCase)
    {
        "JPEG", "PNG", "GIF", "WebP"
    };

    public async Task<(Stream fullImage, Stream thumbnail)> ProcessAsync(Stream input, CancellationToken ct = default)
    {
        using var image = await Image.LoadAsync(input, ct);

        var formatName = image.Metadata.DecodedImageFormat?.Name;
        if (formatName is null || !AllowedFormats.Contains(formatName))
        {
            throw new ArgumentException(
                $"Unsupported image format '{formatName ?? "unknown"}'. Allowed formats: JPEG, PNG, GIF, WebP.");
        }

        var fullStream = new MemoryStream();
        var thumbnailStream = new MemoryStream();

        // Process full-size image
        using (var fullClone = image.Clone(x =>
            x.Resize(new ResizeOptions
            {
                Mode = ResizeMode.Max,
                Size = new Size(FullImageMaxDimension, FullImageMaxDimension)
            })))
        {
            await fullClone.SaveAsync(fullStream, new WebpEncoder { Quality = FullImageQuality }, ct);
            fullStream.Position = 0;
        }

        // Process thumbnail
        using (var thumbClone = image.Clone(x =>
            x.Resize(new ResizeOptions
            {
                Mode = ResizeMode.Max,
                Size = new Size(ThumbnailMaxDimension, ThumbnailMaxDimension)
            })))
        {
            await thumbClone.SaveAsync(thumbnailStream, new WebpEncoder { Quality = ThumbnailQuality }, ct);
            thumbnailStream.Position = 0;
        }

        return (fullStream, thumbnailStream);
    }
}
