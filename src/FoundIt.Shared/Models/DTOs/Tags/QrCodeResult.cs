namespace FoundIt.Shared.Models.DTOs.Tags;

public sealed class QrCodeResult
{
    public byte[] ImageData { get; init; } = [];
    public string ContentType { get; init; } = "image/png";
    public string FileName { get; init; } = string.Empty;
}
