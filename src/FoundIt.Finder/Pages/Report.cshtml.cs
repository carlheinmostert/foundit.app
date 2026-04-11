using System.Text.Json;
using FoundIt.Api.Data;
using FoundIt.Api.Services;
using FoundIt.Shared.Helpers;
using FoundIt.Shared.Models.Entities;
using FoundIt.Shared.Models.Enums;
using Hangfire;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;

namespace FoundIt.Finder.Pages;

[EnableRateLimiting("finder-page")]
public class ReportModel(AppDbContext db, ILogger<ReportModel> logger, IConfiguration configuration, IBackgroundJobClient backgroundJobs) : PageModel
{
    public string ApiBaseUrl { get; private set; } = configuration["ApiBaseUrl"] ?? string.Empty;
    // Route parameter
    [BindProperty(SupportsGet = true)]
    public string OpaqueId { get; set; } = string.Empty;

    // View properties
    public string? ItemName { get; set; }
    public string? FamilyMemberDisplayName { get; set; }
    public string? CategoryName { get; set; }
    public decimal? RewardAmount { get; set; }
    public string? RewardCurrency { get; set; }
    public Guid TagId { get; set; }
    public bool IsInvalidTag { get; set; }

    public string L1Display => string.IsNullOrEmpty(FamilyMemberDisplayName)
        ? CategoryName ?? "My Stuff"
        : $"{FamilyMemberDisplayName}'s {CategoryName ?? "My Stuff"}";

    // Form-bound properties
    [BindProperty]
    public string? LocationText { get; set; }

    [BindProperty]
    public string? FinderName { get; set; }

    [BindProperty]
    public string? FinderContact { get; set; }

    [BindProperty]
    public IFormFile? FinderPhoto { get; set; }

    [BindProperty]
    public string? Message { get; set; }

    [BindProperty]
    public string? Latitude { get; set; }

    [BindProperty]
    public string? Longitude { get; set; }

    public async Task<IActionResult> OnGetAsync(string opaqueId)
    {
        OpaqueId = opaqueId;

        var tag = await db.Tags
            .IgnoreQueryFilters()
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

        PopulateViewProperties(tag);
        return Page();
    }

    [EnableRateLimiting("finder-submit")]
    public async Task<IActionResult> OnPostAsync(string opaqueId)
    {
        OpaqueId = opaqueId;

        if (string.IsNullOrWhiteSpace(LocationText))
        {
            ModelState.AddModelError(nameof(LocationText), "Please describe where the item is.");

            var tagForView = await db.Tags
                .IgnoreQueryFilters()
                .Include(t => t.Item)
                    .ThenInclude(i => i!.FamilyMember)
                .Include(t => t.Item)
                    .ThenInclude(i => i!.Categories)
                        .ThenInclude(c => c.Parent)
                .Include(t => t.Account)
                .AsNoTracking()
                .FirstOrDefaultAsync(t => t.OpaqueId == opaqueId && t.Status == TagStatus.Active);

            if (tagForView is not null)
            {
                PopulateViewProperties(tagForView);
            }
            else
            {
                IsInvalidTag = true;
            }

            return Page();
        }

        var tag = await db.Tags
            .Include(t => t.Item)
            .FirstOrDefaultAsync(t => t.OpaqueId == opaqueId && t.Status == TagStatus.Active);

        if (tag is null)
        {
            IsInvalidTag = true;
            return Page();
        }

        string? finderPhotoUrl = null;
        if (FinderPhoto is { Length: > 0 })
        {
            finderPhotoUrl = await SaveFinderPhotoAsync(FinderPhoto);
        }

        decimal? geoLat = decimal.TryParse(Latitude, System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out var lat) ? lat : null;
        decimal? geoLng = decimal.TryParse(Longitude, System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out var lng) ? lng : null;
        logger.LogInformation("Report GPS: Raw Lat={RawLat}, Raw Lng={RawLng}, Parsed Lat={Lat}, Lng={Lng}", Latitude, Longitude, geoLat, geoLng);

        var scanEvent = new ScanEvent
        {
            Id = Guid.NewGuid(),
            TagId = tag.Id,
            Type = ScanEventType.Report,
            IpAddress = HttpContext.Connection.RemoteIpAddress?.ToString(),
            LocationText = LocationText.Trim(),
            FinderName = FinderName?.Trim(),
            FinderContact = FinderContact?.Trim(),
            FinderPhotoUrl = finderPhotoUrl,
            Message = Message?.Trim(),
            GeoLatitude = geoLat,
            GeoLongitude = geoLng,
            IsRead = false,
            CreatedAt = DateTime.UtcNow
        };

        db.ScanEvents.Add(scanEvent);

        // Create notification for the owner
        var itemName = ResolvePublicLabel(tag.Item);
        var finderBaseUrl = configuration["FinderBaseUrl"] ?? "https://foundthat.app";
        var notification = new Notification
        {
            Id = Guid.NewGuid(),
            AccountId = tag.AccountId!.Value,
            Type = NotificationType.Report,
            Title = $"Found report: {itemName}",
            Body = string.IsNullOrWhiteSpace(FinderName?.Trim())
                ? $"Someone found your item at: {LocationText.Trim()}"
                : $"{FinderName.Trim()} found your item at: {LocationText.Trim()}",
            Data = JsonDocument.Parse(JsonSerializer.Serialize(new
            {
                tagId = tag.Id,
                itemName,
                finderName = FinderName?.Trim(),
                location = LocationText.Trim(),
                message = Message?.Trim(),
                finderContact = FinderContact?.Trim(),
                link = $"{finderBaseUrl}/item/{opaqueId}"
            })),
            IsRead = false,
            CreatedAt = DateTime.UtcNow
        };
        db.Notifications.Add(notification);

        await db.SaveChangesAsync();
        backgroundJobs.Enqueue<IWhatsAppService>(svc => svc.SendReportAlertAsync(notification.Id));

        logger.LogInformation(
            "Report submitted for tag {TagId} from IP {IpAddress}",
            tag.Id,
            scanEvent.IpAddress);

        // Store report summary in TempData for the thanks page
        TempData["LocationText"] = LocationText.Trim();
        if (!string.IsNullOrWhiteSpace(FinderName))
            TempData["FinderName"] = FinderName.Trim();

        return RedirectToPage("/Thanks", new { opaqueId });
    }

    private void PopulateViewProperties(Tag tag)
    {
        TagId = tag.Id;

        if (tag.Item is not null)
        {
            ItemName = ResolvePublicLabel(tag.Item);
            RewardAmount = tag.Item.RewardAmount;
            RewardCurrency = tag.Item.RewardCurrency;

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

    // Privacy-safe public label — never includes the owner's first name.
    private static string ResolvePublicLabel(Item? item)
    {
        if (item is null) return "Unknown item";
        var leaf = item.Categories.FirstOrDefault();
        return ItemDescriptionResolver.ResolvePublic(
            item.Description,
            leaf?.Parent?.Name,
            leaf?.Name);
    }

    // TODO: Migrate to IFileStorageService when moving to S3 storage
    private static async Task<string?> SaveFinderPhotoAsync(IFormFile photo)
    {
        var uploadsDir = Path.Combine(Directory.GetCurrentDirectory(), "uploads", "finder-photos");
        Directory.CreateDirectory(uploadsDir);

        var extension = Path.GetExtension(photo.FileName).ToLowerInvariant();
        var allowedExtensions = new HashSet<string> { ".jpg", ".jpeg", ".png", ".webp", ".heic" };

        if (!allowedExtensions.Contains(extension))
            return null;

        // Limit file size to 10MB
        if (photo.Length > 10 * 1024 * 1024)
            return null;

        var fileName = $"{Guid.NewGuid()}{extension}";
        var filePath = Path.Combine(uploadsDir, fileName);

        await using var stream = new FileStream(filePath, FileMode.Create);
        await photo.CopyToAsync(stream);

        return $"/uploads/finder-photos/{fileName}";
    }
}
