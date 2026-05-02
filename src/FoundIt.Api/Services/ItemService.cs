using FoundIt.Api.Data;
using FoundIt.Shared.Models.DTOs.Items;
using FoundIt.Shared.Models.Entities;
using FoundIt.Shared.Models.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace FoundIt.Api.Services;

public sealed class ItemService : IItemService
{
    private readonly AppDbContext _db;
    private readonly ITagService _tagService;
    private readonly ILogger<ItemService> _logger;

    private static ItemDto MapToDto(Item i)
    {
        // Pick the "primary" category: prefer the most specific (L2 child) category
        var primaryCategory = i.Categories.FirstOrDefault(c => c.ParentId.HasValue)
                              ?? i.Categories.FirstOrDefault();

        // Determine parent name if the primary category is an L2
        string? parentCategoryName = null;
        if (primaryCategory?.ParentId.HasValue == true)
        {
            parentCategoryName = primaryCategory.Parent?.Name
                                 ?? i.Categories.FirstOrDefault(c => c.Id == primaryCategory.ParentId)?.Name;
        }

        return new ItemDto()
        {
            Id = i.Id,
            Description = i.Description,
            Status = i.Status.ToString(),
            IsPinned = i.IsPinned,
            RewardAmount = i.RewardAmount,
            RewardCurrency = i.RewardCurrency,
            LostMessage = i.LostMessage,
            LostAt = i.LostAt,
            FoundAt = i.FoundAt,
            ShowNameOnTag = i.ShowNameOnTag,
            ShowSurnameOnTag = i.ShowSurnameOnTag,
            ShowCtaOnTag = i.ShowCtaOnTag,
            ShowNameOnFinder = i.ShowNameOnFinder,
            CustomCtaText = i.CustomCtaText,
            FamilyMemberId = i.FamilyMemberId,
            FamilyMemberDisplayName = i.FamilyMember?.DisplayName,
            FamilyMemberName = i.FamilyMember?.Name,
            FamilyMemberSurname = i.FamilyMember?.Surname,
            CategoryId = primaryCategory?.Id,
            CategoryName = primaryCategory?.Name,
            ParentCategoryName = parentCategoryName,
            Categories = i.Categories.Select(c => c.Name).ToList(),
            Photos = i.Photos
                .OrderBy(p => p.SortOrder)
                .Select(p => new ItemPhotoDto
                {
                    Id = p.Id,
                    Url = "/uploads/" + p.Url,
                    ThumbnailUrl = "/uploads/" + (p.ThumbnailUrl ?? p.Url),
                    SortOrder = p.SortOrder,
                })
                .ToList(),
            ScanCount = i.Tag?.ScanEvents.Count ?? 0,
            UnreadScanCount = i.Tag?.ScanEvents.Count(e => !e.IsRead) ?? 0,
            TagId = i.Tag?.Id,
            TagOpaqueId = i.Tag?.OpaqueId,
            TagIsTrialTag = i.Tag?.IsTrialTag ?? false,
            TagExpiresAt = i.Tag?.ExpiresAt,
            CreatedAt = i.CreatedAt,
            UpdatedAt = i.UpdatedAt,
        };
    }

    public ItemService(AppDbContext db, ITagService tagService, ILogger<ItemService> logger)
    {
        _db = db;
        _tagService = tagService;
        _logger = logger;
    }

    public async Task<List<ItemDto>> GetAllAsync(Guid accountId, ItemListRequest filter)
    {
        var query = _db.Items
            .Where(i => i.AccountId == accountId)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(filter.Status)
            && Enum.TryParse<ItemStatus>(filter.Status, ignoreCase: true, out var status))
        {
            query = query.Where(i => i.Status == status);
        }

        if (filter.FamilyMemberId.HasValue)
        {
            query = query.Where(i => i.FamilyMemberId == filter.FamilyMemberId.Value);
        }

        if (filter.CategoryId.HasValue)
        {
            query = query.Where(i => i.Categories.Any(c => c.Id == filter.CategoryId.Value));
        }

        // Cursor-based pagination: cursor is the item ID to start after.
        if (!string.IsNullOrWhiteSpace(filter.Cursor) && Guid.TryParse(filter.Cursor, out var cursorId))
        {
            var cursorItem = await _db.Items
                .Where(i => i.AccountId == accountId && i.Id == cursorId)
                .Select(i => new { i.IsPinned, i.CreatedAt })
                .FirstOrDefaultAsync();

            if (cursorItem is not null)
            {
                query = query.Where(i =>
                    // Items that sort after the cursor:
                    // 1. Cursor is pinned, item is not pinned (lower sort priority)
                    (!i.IsPinned && cursorItem.IsPinned)
                    // 2. Same pin state, older created date
                    || (i.IsPinned == cursorItem.IsPinned && i.CreatedAt < cursorItem.CreatedAt)
                    // 3. Same pin state, same created date, higher ID (tiebreaker)
                    || (i.IsPinned == cursorItem.IsPinned && i.CreatedAt == cursorItem.CreatedAt && i.Id.CompareTo(cursorId) > 0));
            }
        }

        var limit = Math.Clamp(filter.Limit, 1, 100);

        var items = await query
            .Include(i => i.FamilyMember)
            .Include(i => i.Categories).ThenInclude(c => c.Parent)
            .Include(i => i.Photos)
            .Include(i => i.Tag).ThenInclude(t => t!.ScanEvents)
            .OrderByDescending(i => i.IsPinned)
            .ThenByDescending(i => i.CreatedAt)
            .ThenBy(i => i.Id)
            .Take(limit)
            .AsNoTracking()
            .AsSplitQuery()
            .ToListAsync();

        return items.Select(MapToDto).ToList();
    }

    public async Task<ItemDto?> GetByIdAsync(Guid accountId, Guid itemId)
    {
        var item = await _db.Items
            .Include(i => i.FamilyMember)
            .Include(i => i.Categories).ThenInclude(c => c.Parent)
            .Include(i => i.Photos)
            .Include(i => i.Tag).ThenInclude(t => t!.ScanEvents)
            .AsNoTracking()
            .AsSplitQuery()
            .FirstOrDefaultAsync(i => i.AccountId == accountId && i.Id == itemId);

        return item is null ? null : MapToDto(item);
    }

    public async Task<ItemDto> CreateAsync(Guid accountId, CreateItemRequest request, bool skipAutoTag = false)
    {
        var now = DateTime.UtcNow;

        var item = new Item
        {
            Id = Guid.NewGuid(),
            AccountId = accountId,
            Description = string.IsNullOrWhiteSpace(request.Description) ? null : request.Description,
            FamilyMemberId = request.FamilyMemberId,
            Status = ItemStatus.Draft,
            ShowNameOnTag = request.ShowNameOnTag,
            ShowSurnameOnTag = request.ShowSurnameOnTag,
            ShowCtaOnTag = request.ShowCtaOnTag,
            ShowNameOnFinder = request.ShowNameOnFinder,
            CustomCtaText = request.CustomCtaText,
            CreatedAt = now,
            UpdatedAt = now,
        };

        // Prefer new single CategoryId; fall back to legacy CategoryIds
        if (request.CategoryId.HasValue)
        {
            var category = await _db.Categories
                .FirstOrDefaultAsync(c => (c.AccountId == null || c.AccountId == accountId) && c.Id == request.CategoryId.Value);

            if (category is not null)
            {
                item.Categories = [category];
            }
        }
#pragma warning disable CS0618 // Obsolete CategoryIds kept for backward compatibility
        else if (request.CategoryIds is { Count: > 0 })
        {
            var categories = await _db.Categories
                .Where(c => (c.AccountId == null || c.AccountId == accountId) && request.CategoryIds.Contains(c.Id))
                .ToListAsync();

            item.Categories = categories;
        }
#pragma warning restore CS0618

        _db.Items.Add(item);
        await _db.SaveChangesAsync();

        // Auto-create the SelfPrint tag for this item. Tag creation no longer
        // costs a credit; the credit is spent later on print events. This means
        // newly created items skip the legacy Draft -> Active "allocate credit"
        // step entirely and are immediately printable.
        //
        // Pre-print claim flow sets skipAutoTag=true because a pre-print tag
        // is about to be grafted onto the item instead; the 1:1 filtered
        // unique index on Tag.ItemId would otherwise reject the claim.
        if (!skipAutoTag)
        {
            // If this is the first item and the account hasn't used a trial tag yet,
            // create a trial tag instead of a regular one.
            var account = await _db.Users.FindAsync(accountId);
            if (account is not null && !account.HasUsedTrialTag)
            {
                try
                {
                    await _tagService.CreateTrialTagAsync(accountId, item.Id);
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Trial tag creation failed for item {ItemId}, falling back to regular tag", item.Id);
                    try
                    {
                        await _tagService.CreateAsync(accountId, new FoundIt.Shared.Models.DTOs.Tags.CreateTagRequest { ItemId = item.Id });
                    }
                    catch (Exception fallbackEx)
                    {
                        _logger.LogWarning(fallbackEx, "Regular tag creation also failed for item {ItemId}. Item was created but has no tag", item.Id);
                    }
                }
            }
            else
            {
                try
                {
                    await _tagService.CreateAsync(accountId, new FoundIt.Shared.Models.DTOs.Tags.CreateTagRequest { ItemId = item.Id });
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Auto-tag creation failed for item {ItemId}. Item was created but has no tag", item.Id);
                }
            }
        }

        return await GetByIdAsync(accountId, item.Id) ?? throw new InvalidOperationException("Item was created but could not be retrieved.");
    }

    public async Task<List<ItemDto>> BulkCreateAsync(Guid accountId, BulkCreateItemRequest request)
    {
        var now = DateTime.UtcNow;
        var itemIds = new List<Guid>();

        // Pre-load all referenced categories for efficiency.
        var allCategoryIds = request.Items
            .Where(r => r.CategoryIds is { Count: > 0 })
            .SelectMany(r => r.CategoryIds!)
            .Distinct()
            .ToList();

        var categoriesMap = allCategoryIds.Count > 0
            ? await _db.Categories
                .Where(c => c.AccountId == accountId && allCategoryIds.Contains(c.Id))
                .ToDictionaryAsync(c => c.Id)
            : new Dictionary<Guid, Category>();

        foreach (var req in request.Items)
        {
            var item = new Item
            {
                Id = Guid.NewGuid(),
                AccountId = accountId,
                Description = string.IsNullOrWhiteSpace(req.Description) ? null : req.Description,
                FamilyMemberId = req.FamilyMemberId,
                Status = ItemStatus.Draft,
                ShowNameOnTag = req.ShowNameOnTag,
                ShowSurnameOnTag = req.ShowSurnameOnTag,
                ShowNameOnFinder = req.ShowNameOnFinder,
                ShowCtaOnTag = req.ShowCtaOnTag,
                CustomCtaText = req.CustomCtaText,
                CreatedAt = now,
                UpdatedAt = now,
            };

            if (req.CategoryIds is { Count: > 0 })
            {
                item.Categories = req.CategoryIds
                    .Where(id => categoriesMap.ContainsKey(id))
                    .Select(id => categoriesMap[id])
                    .ToList();
            }

            _db.Items.Add(item);
            itemIds.Add(item.Id);
        }

        await _db.SaveChangesAsync();

        // Auto-create a SelfPrint tag for each newly created item.
        foreach (var newId in itemIds)
        {
            try
            {
                await _tagService.CreateAsync(accountId, new FoundIt.Shared.Models.DTOs.Tags.CreateTagRequest { ItemId = newId });
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Auto-tag creation failed for item {ItemId} during bulk create. Item was created but has no tag", newId);
            }
        }

        var bulkItems = await _db.Items
            .Include(i => i.FamilyMember)
            .Include(i => i.Categories).ThenInclude(c => c.Parent)
            .Include(i => i.Photos)
            .Include(i => i.Tag).ThenInclude(t => t!.ScanEvents)
            .Where(i => i.AccountId == accountId && itemIds.Contains(i.Id))
            .OrderByDescending(i => i.CreatedAt)
            .AsSplitQuery()
            .ToListAsync();

        return bulkItems.Select(MapToDto).ToList();
    }

    public async Task<ItemDto?> UpdateAsync(Guid accountId, Guid itemId, UpdateItemRequest request)
    {
        var item = await _db.Items
            .Include(i => i.Categories)
            .FirstOrDefaultAsync(i => i.AccountId == accountId && i.Id == itemId);

        if (item is null)
        {
            return null;
        }

        if (request.Description is not null)
        {
            // Empty string is the explicit "clear" signal from the client —
            // normalise to null so the fallback "{Owner}'s {L1}" display
            // pattern kicks in. A null/missing Description means "no change".
            item.Description = string.IsNullOrWhiteSpace(request.Description)
                ? null
                : request.Description;
        }

        if (request.FamilyMemberId.HasValue)
        {
            item.FamilyMemberId = request.FamilyMemberId.Value;
        }

        if (request.ShowNameOnTag.HasValue)
        {
            item.ShowNameOnTag = request.ShowNameOnTag.Value;
        }

        if (request.ShowSurnameOnTag.HasValue)
        {
            item.ShowSurnameOnTag = request.ShowSurnameOnTag.Value;
        }

        if (request.ShowCtaOnTag.HasValue)
        {
            item.ShowCtaOnTag = request.ShowCtaOnTag.Value;
        }

        if (request.CustomCtaText is not null)
        {
            item.CustomCtaText = request.CustomCtaText;
        }

        if (request.ShowNameOnFinder.HasValue)
        {
            item.ShowNameOnFinder = request.ShowNameOnFinder.Value;
        }

        // Prefer new single CategoryId; fall back to legacy CategoryIds
        if (request.CategoryId.HasValue)
        {
            var category = await _db.Categories
                .FirstOrDefaultAsync(c => (c.AccountId == null || c.AccountId == accountId) && c.Id == request.CategoryId.Value);

            item.Categories.Clear();
            if (category is not null)
            {
                item.Categories.Add(category);
            }
        }
#pragma warning disable CS0618 // Obsolete CategoryIds kept for backward compatibility
        else if (request.CategoryIds is not null)
        {
            var categories = await _db.Categories
                .Where(c => (c.AccountId == null || c.AccountId == accountId) && request.CategoryIds.Contains(c.Id))
                .ToListAsync();

            item.Categories.Clear();
            item.Categories.AddRange(categories);
        }
#pragma warning restore CS0618

        item.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        return await GetByIdAsync(accountId, itemId);
    }

    public async Task<bool> DeleteAsync(Guid accountId, Guid itemId)
    {
        var item = await _db.Items
            .Include(i => i.Tag)
            .Include(i => i.Photos)
            .FirstOrDefaultAsync(i => i.AccountId == accountId && i.Id == itemId);

        if (item is null)
        {
            return false;
        }

        // If item has a tag, deactivate it first so QR scans show "Tag not recognised"
        if (item.Tag is not null)
        {
            item.Tag.Status = TagStatus.Deactivated;
        }

        _db.Items.Remove(item);
        await _db.SaveChangesAsync();

        return true;
    }

    public async Task<bool> PinAsync(Guid accountId, Guid itemId)
    {
        var item = await _db.Items
            .FirstOrDefaultAsync(i => i.AccountId == accountId && i.Id == itemId);

        if (item is null)
        {
            return false;
        }

        item.IsPinned = true;
        item.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        return true;
    }

    public async Task<bool> UnpinAsync(Guid accountId, Guid itemId)
    {
        var item = await _db.Items
            .FirstOrDefaultAsync(i => i.AccountId == accountId && i.Id == itemId);

        if (item is null)
        {
            return false;
        }

        item.IsPinned = false;
        item.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        return true;
    }

    public async Task<ItemDto?> MarkAsLostAsync(Guid accountId, Guid itemId, string? lostMessage, decimal? rewardAmount, string? rewardCurrency)
    {
        var item = await _db.Items
            .FirstOrDefaultAsync(i => i.AccountId == accountId && i.Id == itemId);

        if (item is null)
        {
            return null;
        }

        var now = DateTime.UtcNow;
        item.Status = ItemStatus.Lost;
        item.LostAt = now;
        item.LostMessage = lostMessage;
        item.RewardAmount = rewardAmount;
        item.RewardCurrency = rewardCurrency;
        item.UpdatedAt = now;

        await _db.SaveChangesAsync();

        return await GetByIdAsync(accountId, itemId);
    }

    public async Task<ItemDto?> MarkAsFoundAsync(Guid accountId, Guid itemId)
    {
        var item = await _db.Items
            .FirstOrDefaultAsync(i => i.AccountId == accountId && i.Id == itemId);

        if (item is null)
        {
            return null;
        }

        var now = DateTime.UtcNow;
        item.Status = ItemStatus.Active;
        item.FoundAt = now;
        item.RewardAmount = null;
        item.RewardCurrency = null;
        item.UpdatedAt = now;

        await _db.SaveChangesAsync();

        return await GetByIdAsync(accountId, itemId);
    }

    public async Task<ItemDto?> UpdateRewardAsync(Guid accountId, Guid itemId, decimal amount, string currency)
    {
        var item = await _db.Items
            .FirstOrDefaultAsync(i => i.AccountId == accountId && i.Id == itemId);

        if (item is null)
        {
            return null;
        }

        if (item.Status != ItemStatus.Lost)
        {
            throw new InvalidOperationException("Reward can only be updated when the item is marked as lost.");
        }

        item.RewardAmount = amount;
        item.RewardCurrency = currency;
        item.UpdatedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync();

        return await GetByIdAsync(accountId, itemId);
    }

    public async Task<ItemDto?> ReassignAsync(Guid accountId, Guid itemId, Guid? familyMemberId)
    {
        var item = await _db.Items
            .FirstOrDefaultAsync(i => i.AccountId == accountId && i.Id == itemId);

        if (item is null)
        {
            return null;
        }

        if (familyMemberId.HasValue)
        {
            var memberExists = await _db.FamilyMembers
                .AnyAsync(fm => fm.AccountId == accountId && fm.Id == familyMemberId.Value);

            if (!memberExists)
            {
                throw new InvalidOperationException("The specified family member does not exist.");
            }
        }

        item.FamilyMemberId = familyMemberId;
        item.UpdatedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync();

        return await GetByIdAsync(accountId, itemId);
    }
}
