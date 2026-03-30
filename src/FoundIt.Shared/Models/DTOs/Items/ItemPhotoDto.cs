namespace FoundIt.Shared.Models.DTOs.Items;

public sealed class ItemPhotoDto
{
    public Guid Id { get; init; }
    public string Url { get; init; } = string.Empty;
    public string ThumbnailUrl { get; init; } = string.Empty;
    public int SortOrder { get; init; }
}
