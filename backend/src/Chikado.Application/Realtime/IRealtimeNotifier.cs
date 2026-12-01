namespace Chikado.Application.Realtime;

public sealed record RealtimeEvent(
    string Type,
    Guid? ActorUserId = null,
    string? ActorName = null,
    string? FollowStatus = null,
    string? IncomingFollowStatus = null,
    bool? IsFollowing = null,
    bool? IsMutualFollow = null,
    string? Message = null,
    DateTimeOffset? OccurredAt = null);

public interface IRealtimeNotifier
{
    Task NotifyUserAsync(Guid userId, RealtimeEvent evt, CancellationToken cancellationToken = default);
}
