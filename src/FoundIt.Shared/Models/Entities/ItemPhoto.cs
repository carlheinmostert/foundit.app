namespace FoundIt.Shared.Models.Entities;

public class ItemPhoto
{
    public Guid Id { get; set; }
    public Guid ItemId { get; set; }
    public string Url { get; set; } = string.Empty;
    public string? ThumbnailUrl { get; set; }
    public int SortOrder { get; set; }
    public DateTime CreatedAt { get; set; }

    public Item Item { get; set; } = null!;
}
