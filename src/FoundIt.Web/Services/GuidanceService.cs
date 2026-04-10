using FoundIt.Shared.Models.DTOs.FamilyMembers;
using FoundIt.Shared.Models.DTOs.Items;
using Microsoft.AspNetCore.Components.Server.ProtectedBrowserStorage;

namespace FoundIt.Web.Services;

public sealed class GuidanceService : IGuidanceService
{
    private readonly ProtectedLocalStorage _localStorage;
    private HashSet<string>? _dismissedCache;
    private HashSet<string>? _milestonesCache;

    public GuidanceService(ProtectedLocalStorage localStorage)
    {
        _localStorage = localStorage;
    }

    public GuidanceSnapshot BuildSnapshot(List<ItemDto> items, List<FamilyMemberDto> familyMembers)
    {
        var now = DateTime.UtcNow;
        var trialItem = items.FirstOrDefault(i => i.TagIsTrialTag);
        var trialExpiresAt = trialItem?.TagExpiresAt;

        int? trialDaysRemaining = null;
        var isGracePeriod = false;
        var isExpired = false;

        if (trialExpiresAt.HasValue)
        {
            var remaining = (trialExpiresAt.Value - now).TotalDays;
            if (remaining > 0)
            {
                trialDaysRemaining = (int)Math.Ceiling(remaining);
            }
            else
            {
                trialDaysRemaining = 0;
                // Grace period is 7 days after expiry
                var gracePeriodEnd = trialExpiresAt.Value.AddDays(7);
                if (now <= gracePeriodEnd)
                    isGracePeriod = true;
                else
                    isExpired = true;
            }
        }

        return new GuidanceSnapshot
        {
            TotalItems = items.Count,
            TrialItems = items.Count(i => i.TagIsTrialTag),
            PermanentItems = items.Count(i => i.TagId.HasValue && !i.TagIsTrialTag),
            ActiveItems = items.Count(i => i.Status == "Active"),
            LostItems = items.Count(i => i.Status == "Lost"),
            FamilyMemberCount = familyMembers.Count,
            HasTrialTag = trialItem is not null,
            TrialDaysRemaining = trialDaysRemaining,
            IsTrialInGracePeriod = isGracePeriod,
            IsTrialExpired = isExpired,
            HasUpgradedAnyTag = items.Any(i => i.TagId.HasValue && !i.TagIsTrialTag),
            HasEverOrderedPrints = false, // TODO: wire up when order history is available on dashboard
            FirstItemId = items.FirstOrDefault()?.Id,
            FirstTrialItemId = trialItem?.Id,
            FirstPermanentItemId = items.FirstOrDefault(i => i.TagId.HasValue && !i.TagIsTrialTag)?.Id,
            FirstDraftItemId = items.FirstOrDefault(i => string.Equals(i.Status, "Draft", StringComparison.OrdinalIgnoreCase))?.Id,
            HasDraftItems = items.Any(i => string.Equals(i.Status, "Draft", StringComparison.OrdinalIgnoreCase)),
            TrialScanCount = trialItem?.ScanCount ?? 0,
        };
    }

    public JourneyStage GetStage(GuidanceSnapshot snapshot)
    {
        if (snapshot.TotalItems == 0)
            return JourneyStage.BrandNew;

        if (snapshot.HasTrialTag && (snapshot.TrialDaysRemaining is null or > 14) && snapshot.TotalItems <= 2 && !snapshot.HasUpgradedAnyTag)
            return JourneyStage.FirstItem;

        if (snapshot.HasTrialTag && snapshot.TrialDaysRemaining is not null and <= 14)
            return JourneyStage.ExpiryWarning;

        if (snapshot.HasTrialTag && snapshot.TrialDaysRemaining is > 14)
            return JourneyStage.Protected;

        if (snapshot.HasUpgradedAnyTag && !snapshot.HasEverOrderedPrints)
            return JourneyStage.Upgraded;

        return JourneyStage.PowerUser;
    }

    public async Task<bool> IsHintDismissedAsync(string hintId)
    {
        await EnsureDismissedCacheAsync();
        return _dismissedCache!.Contains(hintId);
    }

    public async Task DismissHintAsync(string hintId)
    {
        await EnsureDismissedCacheAsync();
        _dismissedCache!.Add(hintId);
        await _localStorage.SetAsync("guidance_dismissed", _dismissedCache);
    }

    public async Task<bool> IsMilestoneShownAsync(string milestoneId)
    {
        await EnsureMilestonesCacheAsync();
        return _milestonesCache!.Contains(milestoneId);
    }

    public async Task MarkMilestoneShownAsync(string milestoneId)
    {
        await EnsureMilestonesCacheAsync();
        _milestonesCache!.Add(milestoneId);
        await _localStorage.SetAsync("guidance_milestones", _milestonesCache);
    }

    private async Task EnsureDismissedCacheAsync()
    {
        if (_dismissedCache is not null) return;
        try
        {
            var result = await _localStorage.GetAsync<HashSet<string>>("guidance_dismissed");
            _dismissedCache = result.Success ? result.Value ?? [] : [];
        }
        catch
        {
            _dismissedCache = [];
        }
    }

    private async Task EnsureMilestonesCacheAsync()
    {
        if (_milestonesCache is not null) return;
        try
        {
            var result = await _localStorage.GetAsync<HashSet<string>>("guidance_milestones");
            _milestonesCache = result.Success ? result.Value ?? [] : [];
        }
        catch
        {
            _milestonesCache = [];
        }
    }
}
