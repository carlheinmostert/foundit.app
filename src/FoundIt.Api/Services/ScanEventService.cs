using FoundIt.Api.Data;
using FoundIt.Shared.Models.DTOs.ScanEvents;
using Microsoft.EntityFrameworkCore;

namespace FoundIt.Api.Services;

public sealed class ScanEventService : IScanEventService
{
    private readonly AppDbContext _db;

    public ScanEventService(AppDbContext db)
    {
        _db = db;
    }

    public async Task<List<ScanEventDto>> GetByItemAsync(Guid accountId, Guid itemId)
    {
        // Verify item ownership and get the tag ID in one query.
        var tagId = await _db.Items
            .Where(i => i.AccountId == accountId && i.Id == itemId && i.Tag != null)
            .Select(i => (Guid?)i.Tag!.Id)
            .FirstOrDefaultAsync();

        if (tagId is null)
        {
            return [];
        }

        return await GetScanEventsByTagIdAsync(tagId.Value);
    }

    public async Task<List<ScanEventDto>> GetByTagAsync(Guid accountId, Guid tagId)
    {
        // Verify tag ownership.
        var tagExists = await _db.Tags
            .AnyAsync(t => t.AccountId == accountId && t.Id == tagId);

        if (!tagExists)
        {
            return [];
        }

        return await GetScanEventsByTagIdAsync(tagId);
    }

    public async Task MarkAsReadAsync(Guid accountId, Guid itemId)
    {
        // Get the tag ID for the item, verifying ownership.
        var tagId = await _db.Items
            .Where(i => i.AccountId == accountId && i.Id == itemId && i.Tag != null)
            .Select(i => (Guid?)i.Tag!.Id)
            .FirstOrDefaultAsync();

        if (tagId is null)
        {
            return;
        }

        await _db.ScanEvents
            .Where(se => se.TagId == tagId.Value && !se.IsRead)
            .ExecuteUpdateAsync(setters => setters.SetProperty(se => se.IsRead, true));
    }

    public async Task<int> GetUnreadCountByItemAsync(Guid accountId, Guid itemId)
    {
        return await _db.Items
            .Where(i => i.AccountId == accountId && i.Id == itemId && i.Tag != null)
            .SelectMany(i => i.Tag!.ScanEvents)
            .CountAsync(se => !se.IsRead);
    }

    private async Task<List<ScanEventDto>> GetScanEventsByTagIdAsync(Guid tagId)
    {
        return await _db.ScanEvents
            .AsNoTracking()
            .Where(se => se.TagId == tagId)
            .OrderByDescending(se => se.CreatedAt)
            .Select(se => new ScanEventDto
            {
                Id = se.Id,
                Type = se.Type.ToString(),
                IpAddress = se.IpAddress,
                GeoLatitude = se.GeoLatitude,
                GeoLongitude = se.GeoLongitude,
                GeoCity = se.GeoCity,
                GeoCountry = se.GeoCountry,
                LocationText = se.LocationText,
                FinderName = se.FinderName,
                FinderContact = se.FinderContact,
                FinderPhotoUrl = se.FinderPhotoUrl,
                Message = se.Message,
                IsRead = se.IsRead,
                CreatedAt = se.CreatedAt,
            })
            .ToListAsync();
    }
}
