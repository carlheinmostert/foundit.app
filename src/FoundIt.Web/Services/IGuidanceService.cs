namespace FoundIt.Web.Services;

public interface IGuidanceService
{
    GuidanceSnapshot BuildSnapshot(
        List<Shared.Models.DTOs.Items.ItemDto> items,
        List<Shared.Models.DTOs.FamilyMembers.FamilyMemberDto> familyMembers);

    JourneyStage GetStage(GuidanceSnapshot snapshot);

    Task<bool> IsHintDismissedAsync(string hintId);
    Task DismissHintAsync(string hintId);
    Task<bool> IsMilestoneShownAsync(string milestoneId);
    Task MarkMilestoneShownAsync(string milestoneId);
}

public enum JourneyStage
{
    BrandNew,
    FirstItem,
    Protected,
    ExpiryWarning,
    Upgraded,
    PowerUser
}

public class GuidanceSnapshot
{
    public int TotalItems { get; init; }
    public int TrialItems { get; init; }
    public int PermanentItems { get; init; }
    public int ActiveItems { get; init; }
    public int LostItems { get; init; }
    public int FamilyMemberCount { get; init; }
    public bool HasTrialTag { get; init; }
    public int? TrialDaysRemaining { get; init; }
    public bool IsTrialInGracePeriod { get; init; }
    public bool IsTrialExpired { get; init; }
    public bool HasUpgradedAnyTag { get; init; }
    public bool HasEverOrderedPrints { get; init; }
    public Guid? FirstItemId { get; init; }
    public Guid? FirstTrialItemId { get; init; }
    public Guid? FirstPermanentItemId { get; init; }
    public Guid? FirstDraftItemId { get; init; }
    public bool HasDraftItems { get; init; }
    public int TrialScanCount { get; init; }
}
