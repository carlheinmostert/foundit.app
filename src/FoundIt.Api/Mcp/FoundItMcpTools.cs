using System.ComponentModel;
using System.Globalization;
using System.Text.Json;
using FoundIt.Api.Data;
using FoundIt.Shared.Models.Enums;
using Microsoft.EntityFrameworkCore;
using ModelContextProtocol.Server;

namespace FoundIt.Api.Mcp;

[McpServerToolType]
public class FoundItMcpTools
{
    // ---------------------------------------------------------------------------
    // 1. list_items
    // ---------------------------------------------------------------------------
    [McpServerTool(Name = "list_items", ReadOnly = true),
     Description("Query items with optional filters for status, family member, and category.")]
    public static async Task<string> ListItems(
        AppDbContext db,
        McpAccountContext account,
        [Description("Filter by item status (Draft, Active, Lost, Found). Omit for all.")] string? status = null,
        [Description("Filter by family member ID.")] string? familyMemberId = null,
        [Description("Filter by category name (partial match).")] string? category = null,
        [Description("Maximum number of items to return (default 50).")] int limit = 50)
    {
        var query = db.Items
            .Include(i => i.FamilyMember)
            .Include(i => i.Categories)
            .Include(i => i.Tag)
            .Where(i => i.AccountId == account.AccountId)
            .AsNoTracking();

        if (!string.IsNullOrWhiteSpace(status) && Enum.TryParse<ItemStatus>(status, ignoreCase: true, out var parsed))
            query = query.Where(i => i.Status == parsed);

        if (!string.IsNullOrWhiteSpace(familyMemberId) && Guid.TryParse(familyMemberId, out var fmId))
            query = query.Where(i => i.FamilyMemberId == fmId);

        if (!string.IsNullOrWhiteSpace(category))
            query = query.Where(i => i.Categories.Any(c => EF.Functions.ILike(c.Name, $"%{category}%")));

        var items = await query
            .OrderByDescending(i => i.UpdatedAt)
            .Take(Math.Clamp(limit, 1, 200))
            .Select(i => new
            {
                i.Id,
                i.Description,
                Status = i.Status.ToString(),
                FamilyMember = i.FamilyMember != null ? i.FamilyMember.Name : null,
                Categories = i.Categories.Select(c => c.Name).ToList(),
                HasTag = i.Tag != null,
                TagOpaqueId = i.Tag != null ? i.Tag.OpaqueId : null,
                i.IsPinned,
                i.CreatedAt,
                i.UpdatedAt,
            })
            .ToListAsync();

        return JsonSerializer.Serialize(new { count = items.Count, items }, McpJsonOptions.Default);
    }

    // ---------------------------------------------------------------------------
    // 2. get_item_activity
    // ---------------------------------------------------------------------------
    [McpServerTool(Name = "get_item_activity", ReadOnly = true),
     Description("Get scan events and activity for a specific item by its ID.")]
    public static async Task<string> GetItemActivity(
        AppDbContext db,
        McpAccountContext account,
        [Description("The item ID (GUID).")] string itemId,
        [Description("Start date filter (ISO 8601, e.g. 2025-01-01).")] string? from = null,
        [Description("End date filter (ISO 8601, e.g. 2025-12-31).")] string? to = null)
    {
        if (!Guid.TryParse(itemId, out var id))
            return JsonSerializer.Serialize(new { error = "Invalid itemId format. Must be a GUID." });

        var item = await db.Items
            .Include(i => i.Tag)
            .AsNoTracking()
            .FirstOrDefaultAsync(i => i.Id == id && i.AccountId == account.AccountId);

        if (item is null)
            return JsonSerializer.Serialize(new { error = "Item not found or does not belong to this account." });

        if (item.Tag is null)
            return JsonSerializer.Serialize(new { itemId = id, description = item.Description, events = Array.Empty<object>(), message = "No tag linked to this item." });

        var eventsQuery = db.ScanEvents
            .Where(e => e.TagId == item.Tag.Id)
            .AsNoTracking();

        if (TryParseDate(from, out var fromDate))
            eventsQuery = eventsQuery.Where(e => e.CreatedAt >= fromDate);
        if (TryParseDate(to, out var toDate))
            eventsQuery = eventsQuery.Where(e => e.CreatedAt <= toDate.AddDays(1));

        var events = await eventsQuery
            .OrderByDescending(e => e.CreatedAt)
            .Select(e => new
            {
                e.Id,
                Type = e.Type.ToString(),
                e.GeoCity,
                e.GeoCountry,
                e.LocationText,
                e.FinderName,
                e.Message,
                e.IsRead,
                e.CreatedAt,
            })
            .ToListAsync();

        return JsonSerializer.Serialize(new
        {
            itemId = id,
            description = item.Description,
            tagOpaqueId = item.Tag.OpaqueId,
            totalEvents = events.Count,
            events,
        }, McpJsonOptions.Default);
    }

    // ---------------------------------------------------------------------------
    // 3. get_scan_summary
    // ---------------------------------------------------------------------------
    [McpServerTool(Name = "get_scan_summary", ReadOnly = true),
     Description("Get aggregate scan data grouped by time period for the account.")]
    public static async Task<string> GetScanSummary(
        AppDbContext db,
        McpAccountContext account,
        [Description("Start date (ISO 8601). Defaults to 30 days ago.")] string? from = null,
        [Description("End date (ISO 8601). Defaults to today.")] string? to = null,
        [Description("Group by: day, week, or month. Default: day.")] string groupBy = "day")
    {
        var fromDate = TryParseDate(from, out var fd) ? fd : DateTime.UtcNow.AddDays(-30);
        var toDate = TryParseDate(to, out var td) ? td.AddDays(1) : DateTime.UtcNow.AddDays(1);

        // Get all scan events for tags owned by this account
        var events = await db.ScanEvents
            .Where(e => e.Tag.AccountId == account.AccountId)
            .Where(e => e.CreatedAt >= fromDate && e.CreatedAt < toDate)
            .Select(e => new { e.CreatedAt, e.Type })
            .AsNoTracking()
            .ToListAsync();

        var grouped = events
            .GroupBy(e => groupBy.ToLowerInvariant() switch
            {
                "week" => StartOfWeek(e.CreatedAt).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                "month" => e.CreatedAt.ToString("yyyy-MM", CultureInfo.InvariantCulture),
                _ => e.CreatedAt.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            })
            .OrderBy(g => g.Key)
            .Select(g => new
            {
                period = g.Key,
                totalScans = g.Count(),
                scans = g.Count(e => e.Type == ScanEventType.Scan),
                reports = g.Count(e => e.Type == ScanEventType.Report),
            })
            .ToList();

        return JsonSerializer.Serialize(new
        {
            from = fromDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            to = toDate.AddDays(-1).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            groupBy,
            totalEvents = events.Count,
            periods = grouped,
        }, McpJsonOptions.Default);
    }

    // ---------------------------------------------------------------------------
    // 4. list_orders
    // ---------------------------------------------------------------------------
    [McpServerTool(Name = "list_orders", ReadOnly = true),
     Description("List order history with optional status filter.")]
    public static async Task<string> ListOrders(
        AppDbContext db,
        McpAccountContext account,
        [Description("Filter by order status (Draft, Pending, Paid, Failed, Refunded). Omit for all.")] string? status = null,
        [Description("Maximum number of orders to return (default 50).")] int limit = 50)
    {
        var query = db.Orders
            .Include(o => o.OrderItems)
            .Where(o => o.AccountId == account.AccountId)
            .AsNoTracking();

        if (!string.IsNullOrWhiteSpace(status) && Enum.TryParse<OrderStatus>(status, ignoreCase: true, out var parsed))
            query = query.Where(o => o.Status == parsed);

        var orders = await query
            .OrderByDescending(o => o.CreatedAt)
            .Take(Math.Clamp(limit, 1, 200))
            .Select(o => new
            {
                o.Id,
                Status = o.Status.ToString(),
                TotalAmount = o.TotalAmount.ToString("F2", CultureInfo.InvariantCulture),
                o.Currency,
                ItemCount = o.OrderItems.Count,
                o.CreatedAt,
                o.UpdatedAt,
            })
            .ToListAsync();

        return JsonSerializer.Serialize(new { count = orders.Count, orders }, McpJsonOptions.Default);
    }

    // ---------------------------------------------------------------------------
    // 5. list_notifications
    // ---------------------------------------------------------------------------
    [McpServerTool(Name = "list_notifications", ReadOnly = true),
     Description("List notification history with optional read/unread filter.")]
    public static async Task<string> ListNotifications(
        AppDbContext db,
        McpAccountContext account,
        [Description("Filter by read status: true, false, or omit for all.")] string? isRead = null,
        [Description("Maximum notifications to return (default 50).")] int limit = 50)
    {
        var query = db.Notifications
            .Where(n => n.AccountId == account.AccountId)
            .AsNoTracking();

        if (!string.IsNullOrWhiteSpace(isRead) && bool.TryParse(isRead, out var readFilter))
            query = query.Where(n => n.IsRead == readFilter);

        var notifications = await query
            .OrderByDescending(n => n.CreatedAt)
            .Take(Math.Clamp(limit, 1, 200))
            .Select(n => new
            {
                n.Id,
                Type = n.Type.ToString(),
                n.Title,
                n.Body,
                n.IsRead,
                n.CreatedAt,
            })
            .ToListAsync();

        return JsonSerializer.Serialize(new { count = notifications.Count, notifications }, McpJsonOptions.Default);
    }

    // ---------------------------------------------------------------------------
    // 6. get_account_summary
    // ---------------------------------------------------------------------------
    [McpServerTool(Name = "get_account_summary", ReadOnly = true),
     Description("Get an overview of the account: item counts by status, credit balance, recent activity stats, and family member count.")]
    public static async Task<string> GetAccountSummary(
        AppDbContext db,
        McpAccountContext account)
    {
        var acc = await db.Users
            .AsNoTracking()
            .FirstOrDefaultAsync(a => a.Id == account.AccountId);

        if (acc is null)
            return JsonSerializer.Serialize(new { error = "Account not found." });

        var itemCounts = await db.Items
            .Where(i => i.AccountId == account.AccountId)
            .GroupBy(i => i.Status)
            .Select(g => new { Status = g.Key.ToString(), Count = g.Count() })
            .ToListAsync();

        var totalItems = itemCounts.Sum(c => c.Count);
        var tagCount = await db.Tags.CountAsync(t => t.AccountId == account.AccountId);
        var familyMemberCount = await db.FamilyMembers.CountAsync(f => f.AccountId == account.AccountId);

        var thirtyDaysAgo = DateTime.UtcNow.AddDays(-30);
        var recentScans = await db.ScanEvents
            .CountAsync(e => e.Tag.AccountId == account.AccountId && e.CreatedAt >= thirtyDaysAgo);
        var unreadNotifications = await db.Notifications
            .CountAsync(n => n.AccountId == account.AccountId && !n.IsRead);

        var orderCount = await db.Orders.CountAsync(o => o.AccountId == account.AccountId);

        return JsonSerializer.Serialize(new
        {
            accountId = account.AccountId,
            displayName = acc.DisplayName,
            email = acc.Email,
            printCreditsRemaining = acc.PrintCreditsRemaining,
            totalItems,
            itemsByStatus = itemCounts,
            tagCount,
            familyMemberCount,
            recentScansLast30Days = recentScans,
            unreadNotifications,
            totalOrders = orderCount,
            accountCreatedAt = acc.CreatedAt,
        }, McpJsonOptions.Default);
    }

    // ---------------------------------------------------------------------------
    // 7. list_family_members
    // ---------------------------------------------------------------------------
    [McpServerTool(Name = "list_family_members", ReadOnly = true),
     Description("List family members with their item counts.")]
    public static async Task<string> ListFamilyMembers(
        AppDbContext db,
        McpAccountContext account)
    {
        var members = await db.FamilyMembers
            .Where(f => f.AccountId == account.AccountId)
            .Select(f => new
            {
                f.Id,
                f.Name,
                f.Surname,
                f.DisplayName,
                f.Relationship,
                f.IconKey,
                ItemCount = f.Items.Count,
                f.CreatedAt,
            })
            .AsNoTracking()
            .OrderBy(f => f.Name)
            .ToListAsync();

        return JsonSerializer.Serialize(new { count = members.Count, members }, McpJsonOptions.Default);
    }

    // ---------------------------------------------------------------------------
    // Helpers
    // ---------------------------------------------------------------------------
    private static bool TryParseDate(string? value, out DateTime result)
    {
        result = default;
        if (string.IsNullOrWhiteSpace(value)) return false;
        return DateTime.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out result);
    }

    private static DateTime StartOfWeek(DateTime dt)
    {
        var diff = (7 + (dt.DayOfWeek - DayOfWeek.Monday)) % 7;
        return dt.AddDays(-diff).Date;
    }
}
