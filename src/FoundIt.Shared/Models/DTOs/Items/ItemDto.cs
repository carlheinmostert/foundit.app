namespace FoundIt.Shared.Models.DTOs.Items;

public sealed class ItemDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string Status { get; set; } = string.Empty;
    public bool IsPinned { get; set; }
    public decimal? RewardAmount { get; set; }
    public string? RewardCurrency { get; set; }
    public string? LostMessage { get; set; }
    public DateTime? LostAt { get; set; }
    public DateTime? FoundAt { get; set; }
    public bool ShowNameOnTag { get; set; }
    public bool ShowSurnameOnTag { get; set; }
    public bool ShowNameOnFinder { get; set; }
    public string? CustomCtaText { get; set; }
    public Guid? FamilyMemberId { get; set; }
    public string? FamilyMemberDisplayName { get; set; }
    public string? FamilyMemberName { get; set; }
    public string? FamilyMemberSurname { get; set; }
    public Guid? CategoryId { get; set; }
    public string? CategoryName { get; set; }
    public string? ParentCategoryName { get; set; }
    public List<string> Categories { get; set; } = [];
    public List<ItemPhotoDto> Photos { get; set; } = [];
    public int ScanCount { get; set; }
    public int UnreadScanCount { get; set; }
    public Guid? TagId { get; set; }
    public string? TagOpaqueId { get; set; }
    public bool TagIsTrialTag { get; set; }
    public DateTime? TagExpiresAt { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}
