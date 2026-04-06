using FoundIt.Shared.Models.Enums;

namespace FoundIt.Shared.Models.Entities;

public class Item
{
    public Guid Id { get; set; }
    public Guid AccountId { get; set; }
    public Guid? FamilyMemberId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public ItemStatus Status { get; set; }
    public bool IsPinned { get; set; }
    public decimal? RewardAmount { get; set; }
    public string? RewardCurrency { get; set; }
    public string? LostMessage { get; set; }
    public DateTime? LostAt { get; set; }
    public DateTime? FoundAt { get; set; }
    public bool ShowNameOnTag { get; set; } = true;
    public bool ShowSurnameOnTag { get; set; }
    public bool ShowNameOnFinder { get; set; } = true;
    public string? CustomCtaText { get; set; }
    [Obsolete("Kept for EF/DB compatibility. Items are no longer locked.")]
    public DateTime? LockedAt { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    public Account Account { get; set; } = null!;
    public FamilyMember? FamilyMember { get; set; }
    public List<ItemPhoto> Photos { get; set; } = [];
    public List<Category> Categories { get; set; } = [];
    public Tag? Tag { get; set; }
}
