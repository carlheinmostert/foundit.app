using System.Text.Json;
using FoundIt.Api.Data;
using FoundIt.Api.Hubs;
using FoundIt.Shared.Models.DTOs.Notifications;
using FoundIt.Shared.Models.Entities;
using FoundIt.Shared.Models.Enums;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;

namespace FoundIt.Api.Services;

public sealed class NotificationService : INotificationService
{
    private readonly AppDbContext _db;
    private readonly IHubContext<NotificationHub> _hubContext;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<NotificationService> _logger;

    public NotificationService(AppDbContext db, IHubContext<NotificationHub> hubContext,
        IServiceScopeFactory scopeFactory, ILogger<NotificationService> logger)
    {
        _db = db;
        _hubContext = hubContext;
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    public async Task<List<NotificationDto>> GetAllAsync(Guid accountId, int limit = 50)
    {
        var notifications = await _db.Notifications
            .AsNoTracking()
            .Where(n => n.AccountId == accountId)
            .OrderByDescending(n => n.CreatedAt)
            .Take(limit)
            .ToListAsync();

        return notifications.Select(MapToDto).ToList();
    }

    public async Task<int> GetUnreadCountAsync(Guid accountId)
    {
        return await _db.Notifications
            .AsNoTracking()
            .Where(n => n.AccountId == accountId && !n.IsRead)
            .CountAsync();
    }

    public async Task MarkAsReadAsync(Guid accountId, Guid notificationId)
    {
        await _db.Notifications
            .Where(n => n.Id == notificationId && n.AccountId == accountId)
            .ExecuteUpdateAsync(s => s.SetProperty(n => n.IsRead, true));
    }

    public async Task MarkAllAsReadAsync(Guid accountId)
    {
        await _db.Notifications
            .Where(n => n.AccountId == accountId && !n.IsRead)
            .ExecuteUpdateAsync(s => s.SetProperty(n => n.IsRead, true));
    }

    public async Task CreateScanNotificationAsync(
        Guid accountId, Guid tagId, string itemName, string? geoCity, string? geoCountry)
    {
        var locationParts = new List<string>();
        if (!string.IsNullOrWhiteSpace(geoCity)) locationParts.Add(geoCity);
        if (!string.IsNullOrWhiteSpace(geoCountry)) locationParts.Add(geoCountry);

        var locationInfo = locationParts.Count > 0
            ? $" in {string.Join(", ", locationParts)}"
            : string.Empty;

        var location = locationParts.Count > 0 ? string.Join(", ", locationParts) : null;
        var data = JsonSerializer.SerializeToDocument(new { tagId, itemName, location });

        var notification = new Notification
        {
            Id = Guid.NewGuid(),
            AccountId = accountId,
            Type = NotificationType.Scan,
            Title = $"Item scanned: {itemName}",
            Body = $"Your item was scanned{locationInfo}.",
            Data = data,
            IsRead = false,
            CreatedAt = DateTime.UtcNow,
        };

        _db.Notifications.Add(notification);
        await _db.SaveChangesAsync();

        var dto = MapToDto(notification);
        await _hubContext.Clients.Group(accountId.ToString()).SendAsync("ReceiveNotification", dto);

        // Fire-and-forget WhatsApp alert in a new scope (scoped DbContext can't outlive the request)
        var notificationId = notification.Id;
        _ = Task.Run(async () =>
        {
            await using var scope = _scopeFactory.CreateAsyncScope();
            var whatsApp = scope.ServiceProvider.GetRequiredService<IWhatsAppService>();
            try { await whatsApp.SendScanAlertAsync(notificationId); }
            catch (Exception ex) { _logger.LogError(ex, "WhatsApp scan alert failed for notification {Id}", notificationId); }
        });
    }

    public async Task CreateReportNotificationAsync(
        Guid accountId, Guid tagId, string itemName, string? finderName, string locationText)
    {
        var finderInfo = !string.IsNullOrWhiteSpace(finderName)
            ? $" {finderName} found"
            : " Someone found";

        var data = JsonSerializer.SerializeToDocument(new { tagId, itemName, finderName, location = locationText });

        var notification = new Notification
        {
            Id = Guid.NewGuid(),
            AccountId = accountId,
            Type = NotificationType.Report,
            Title = $"Found report: {itemName}",
            Body = $"{finderInfo} your item at {locationText}.",
            Data = data,
            IsRead = false,
            CreatedAt = DateTime.UtcNow,
        };

        _db.Notifications.Add(notification);
        await _db.SaveChangesAsync();

        var dto = MapToDto(notification);
        await _hubContext.Clients.Group(accountId.ToString()).SendAsync("ReceiveNotification", dto);

        // Fire-and-forget WhatsApp alert in a new scope
        var notificationId = notification.Id;
        _ = Task.Run(async () =>
        {
            await using var scope = _scopeFactory.CreateAsyncScope();
            var whatsApp = scope.ServiceProvider.GetRequiredService<IWhatsAppService>();
            try { await whatsApp.SendReportAlertAsync(notificationId); }
            catch (Exception ex) { _logger.LogError(ex, "WhatsApp report alert failed for notification {Id}", notificationId); }
        });
    }

    private static NotificationDto MapToDto(Notification notification)
    {
        return new NotificationDto
        {
            Id = notification.Id,
            Type = notification.Type.ToString().ToLowerInvariant(),
            Title = notification.Title,
            Body = notification.Body ?? string.Empty,
            IsRead = notification.IsRead,
            CreatedAt = notification.CreatedAt,
            Data = notification.Data,
        };
    }
}
