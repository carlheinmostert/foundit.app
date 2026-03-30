using System.Threading.Channels;

namespace FoundIt.Api.Services;

public sealed class NotificationQueue : INotificationQueue
{
    private readonly Channel<NotificationMessage> _channel =
        Channel.CreateUnbounded<NotificationMessage>(new UnboundedChannelOptions
        {
            SingleReader = true,
        });

    public async ValueTask QueueAsync(NotificationMessage message, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(message);
        await _channel.Writer.WriteAsync(message, ct);
    }

    public async ValueTask<NotificationMessage> DequeueAsync(CancellationToken ct)
    {
        return await _channel.Reader.ReadAsync(ct);
    }
}
