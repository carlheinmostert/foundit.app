namespace FoundIt.Shared.Models.DTOs.Items;

public sealed class ItemDto
{
    public Guid Id { get; init; }
    public string Name { get; init; } = string.Empty;
    public string? Description { get; init; }
    public string Status { get; init; } = string.Empty;
    public bool IsPinned { get; init; }
    public decimal? RewardAmount { get; init; }
    public string? RewardCurrency { get; init; }
    public DateTime? LostAt { get; init; }
    public DateTime? FoundAt { get; init; }
    public DateTime? LockedAt { get; init; }
    public Guid? FamilyMemberId { get; init; }
    public string? FamilyMemberDisplayName { get; init; }
    public List<string> Categories { get; init; } = [];
    public List<ItemPhotoDto> Photos { get; init; } = [];
    public int ScanCount { get; init; }
    public int UnreadScanCount { get; init; }
    public Guid? TagId { get; init; }
    public string? TagOpaqueId { get; init; }
    public DateTime CreatedAt { get; init; }
    public DateTime UpdatedAt { get; init; }
}
