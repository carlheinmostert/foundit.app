using FoundIt.Api.Data;
using FoundIt.Shared.Helpers;
using FoundIt.Shared.Models.Entities;
using FoundIt.Shared.Models.Enums;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;

namespace FoundIt.Finder.Pages;

[IgnoreAntiforgeryToken]
[EnableRateLimiting("finder-page")]
public class ItemModel(AppDbContext db, ILogger<ItemModel> logger, IConfiguration configuration) : PageModel
{
    public string ApiBaseUrl { get; private set; } = configuration["ApiBaseUrl"] ?? string.Empty;
    // Route parameter
    [BindProperty(SupportsGet = true)]
    public string OpaqueId { get; set; } = string.Empty;

    // View properties
    public string? ItemName { get; set; }
    public string? ItemDescription { get; set; }
    public string? FamilyMemberDisplayName { get; set; }
    public ItemStatus ItemStatus { get; set; }
    public decimal? RewardAmount { get; set; }
    public string? RewardCurrency { get; set; }
    public string? LostMessage { get; set; }
    public List<string> PhotoUrls { get; set; } = [];
    public string? CategoryName { get; set; }
    public bool IsLost { get; set; }
    public bool IsAccountDeleted { get; set; }
    public bool IsInvalidTag { get; set; }
    public bool IsTrialGracePeriod { get; set; }
    public Guid TagId { get; set; }

    /// <summary>
    /// L1 display matching the card pattern: "{FamilyMember}'s {Category}" or just "{Category}".
    /// </summary>
    public string L1Display => string.IsNullOrEmpty(FamilyMemberDisplayName)
        ? CategoryName ?? "My Stuff"
        : $"{FamilyMemberDisplayName}'s {CategoryName ?? "My Stuff"}";

    public async Task<IActionResult> OnGetAsync(string opaqueId)
    {
        OpaqueId = opaqueId;

        var tag = await db.Tags
            .IgnoreQueryFilters()
            .Include(t => t.Item)
                .ThenInclude(i => i!.Photos)
            .Include(t => t.Item)
                .ThenInclude(i => i!.FamilyMember)
            .Include(t => t.Item)
                .ThenInclude(i => i!.Categories)
                    .ThenInclude(c => c.Parent)
            .Include(t => t.Account)
            .AsNoTracking()
            .FirstOrDefaultAsync(t => t.OpaqueId == opaqueId && t.Status == TagStatus.Active);

        if (tag is null)
        {
            IsInvalidTag = true;
            return Page();
        }

        if (tag.Account.Status == AccountStatus.Deleted)
        {
            IsAccountDeleted = true;
            return Page();
        }

        // Trial tag expiry checks
        if (tag.IsTrialTag)
        {
            var now = DateTime.UtcNow;

            // Check usage limits
            var scanCount = await db.ScanEvents.CountAsync(e => e.TagId == tag.Id && e.Type == ScanEventType.Scan);
            var reportCount = await db.ScanEvents.CountAsync(e => e.TagId == tag.Id && e.Type == ScanEventType.Report);
            var limitsExceeded = (tag.TrialScanLimit.HasValue && scanCount >= tag.TrialScanLimit.Value)
                              || (tag.TrialReportLimit.HasValue && reportCount >= tag.TrialReportLimit.Value);

            // Past grace period or limits exceeded past grace → treat as inactive
            if (tag.GracePeriodEndsAt.HasValue && now > tag.GracePeriodEndsAt.Value)
            {
                IsInvalidTag = true;
                return Page();
            }

            // In grace period (time expired or limits exceeded) → show page with banner
            if ((tag.ExpiresAt.HasValue && now > tag.ExpiresAt.Value) || limitsExceeded)
            {
                IsTrialGracePeriod = true;
            }
        }

        // Log the scan event
        var scanEvent = new ScanEvent
        {
            Id = Guid.NewGuid(),
            TagId = tag.Id,
            Type = ScanEventType.Scan,
            IpAddress = HttpContext.Connection.RemoteIpAddress?.ToString(),
            IsRead = false,
            CreatedAt = DateTime.UtcNow
        };

        db.ScanEvents.Add(scanEvent);

        // Create scan notification for the owner
        var scanNotification = new Notification
        {
            Id = Guid.NewGuid(),
            AccountId = tag.AccountId,
            Type = NotificationType.Scan,
            Title = $"Item scanned: {tag.Item?.Name ?? "Unknown"}",
            Body = "Your item's QR code was just scanned.",
            IsRead = false,
            CreatedAt = DateTime.UtcNow
        };
        db.Notifications.Add(scanNotification);

        try
        {
            await db.SaveChangesAsync();
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to save scan event for tag {TagId}", tag.Id);
            // Non-critical: continue showing the page even if scan logging fails
        }

        PopulateViewProperties(tag);
        return Page();
    }

    private void PopulateViewProperties(Tag tag)
    {
        TagId = tag.Id;

        if (tag.Item is not null)
        {
            ItemName = tag.Item.Name;
            ItemDescription = tag.Item.Description;
            ItemStatus = tag.Item.Status;
            IsLost = tag.Item.Status == ItemStatus.Lost;
            RewardAmount = tag.Item.RewardAmount;
            RewardCurrency = tag.Item.RewardCurrency;
            LostMessage = tag.Item.LostMessage;
            PhotoUrls = tag.Item.Photos
                .OrderBy(p => p.SortOrder)
                .Select(p => p.Url)
                .ToList();

            // Resolve category name for icon display (prefer parent/L1 name)
            var category = tag.Item.Categories.FirstOrDefault();
            if (category is not null)
            {
                CategoryName = category.Parent?.Name ?? category.Name;
            }

            if (tag.Item.ShowNameOnFinder && tag.Item.FamilyMember is not null)
            {
                FamilyMemberDisplayName = tag.Item.FamilyMember.DisplayName
                    ?? tag.Item.FamilyMember.Name;
            }
        }
        else
        {
            ItemName = "Unassigned Tag";
        }
    }
}
