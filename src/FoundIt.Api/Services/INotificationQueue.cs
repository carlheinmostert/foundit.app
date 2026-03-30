namespace FoundIt.Api.Services;

public record NotificationMessage(
    string Type,
    Guid AccountId,
    Guid TagId,
    string ItemName,
    string? FinderName = null,
    string? LocationText = null,
    string? GeoCity = null,
    string? GeoCountry = null);

public interface INotificationQueue
{
    ValueTask QueueAsync(NotificationMessage message, CancellationToken ct = default);
    ValueTask<NotificationMessage> DequeueAsync(CancellationToken ct);
}
