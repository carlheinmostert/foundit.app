namespace FoundIt.Api.Services;

public sealed class NotificationBackgroundService : BackgroundService
{
    private readonly INotificationQueue _queue;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<NotificationBackgroundService> _logger;

    public NotificationBackgroundService(
        INotificationQueue queue,
        IServiceScopeFactory scopeFactory,
        ILogger<NotificationBackgroundService> logger)
    {
        _queue = queue;
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Notification background service started.");

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                var message = await _queue.DequeueAsync(stoppingToken);
                await ProcessMessageAsync(message);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                // Graceful shutdown
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error processing notification message.");
            }
        }

        _logger.LogInformation("Notification background service stopped.");
    }

    private async Task ProcessMessageAsync(NotificationMessage message)
    {
        using var scope = _scopeFactory.CreateScope();
        var notificationService = scope.ServiceProvider.GetRequiredService<INotificationService>();

        switch (message.Type.ToLowerInvariant())
        {
            case "scan":
                await notificationService.CreateScanNotificationAsync(
                    message.AccountId,
                    message.TagId,
                    message.ItemName,
                    message.GeoCity,
                    message.GeoCountry);
                break;

            case "report":
                await notificationService.CreateReportNotificationAsync(
                    message.AccountId,
                    message.TagId,
                    message.ItemName,
                    message.FinderName,
                    message.LocationText ?? string.Empty);
                break;

            default:
                _logger.LogWarning("Unknown notification type: {Type}", message.Type);
                break;
        }
    }
}
