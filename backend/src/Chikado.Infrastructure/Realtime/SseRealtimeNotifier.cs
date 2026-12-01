using System.Collections.Concurrent;
using System.Threading.Channels;
using Chikado.Application.Realtime;

namespace Chikado.Infrastructure.Realtime;

/// <summary>
/// Thread-safe in-memory pub/sub hub backing per-user Server-Sent Events streams.
/// </summary>
public sealed class SseRealtimeNotifier : IRealtimeNotifier
{
    private readonly ConcurrentDictionary<Guid, ConcurrentDictionary<Guid, Channel<RealtimeEvent>>> _connections = new();

    public (Guid ConnectionId, ChannelReader<RealtimeEvent> Reader) Subscribe(Guid userId)
    {
        var connectionId = Guid.CreateVersion7();
        var channel = Channel.CreateBounded<RealtimeEvent>(new BoundedChannelOptions(64)
        {
            FullMode = BoundedChannelFullMode.DropOldest,
            SingleReader = true,
            SingleWriter = false
        });

        var userChannels = _connections.GetOrAdd(userId, _ => new ConcurrentDictionary<Guid, Channel<RealtimeEvent>>());
        userChannels[connectionId] = channel;

        return (connectionId, channel.Reader);
    }

    public void Unsubscribe(Guid userId, Guid connectionId)
    {
        if (!_connections.TryGetValue(userId, out var userChannels))
        {
            return;
        }

        if (userChannels.TryRemove(connectionId, out var channel))
        {
            channel.Writer.TryComplete();
        }

        if (userChannels.IsEmpty)
        {
            _connections.TryRemove(new KeyValuePair<Guid, ConcurrentDictionary<Guid, Channel<RealtimeEvent>>>(userId, userChannels));
        }
    }

    public Task NotifyUserAsync(Guid userId, RealtimeEvent evt, CancellationToken cancellationToken = default)
    {
        if (!_connections.TryGetValue(userId, out var userChannels) || userChannels.IsEmpty)
        {
            return Task.CompletedTask;
        }

        var payload = evt.OccurredAt.HasValue ? evt : evt with { OccurredAt = DateTimeOffset.UtcNow };
        foreach (var (_, channel) in userChannels)
        {
            channel.Writer.TryWrite(payload);
        }

        return Task.CompletedTask;
    }
}
