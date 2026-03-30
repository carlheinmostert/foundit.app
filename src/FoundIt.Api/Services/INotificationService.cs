using FoundIt.Shared.Models.DTOs.Notifications;

namespace FoundIt.Api.Services;

public interface INotificationService
{
    Task<List<NotificationDto>> GetAllAsync(Guid accountId, int limit = 50);
    Task<int> GetUnreadCountAsync(Guid accountId);
    Task MarkAsReadAsync(Guid accountId, Guid notificationId);
    Task MarkAllAsReadAsync(Guid accountId);
    Task CreateScanNotificationAsync(Guid accountId, Guid tagId, string itemName, string? geoCity, string? geoCountry);
    Task CreateReportNotificationAsync(Guid accountId, Guid tagId, string itemName, string? finderName, string locationText);
}
