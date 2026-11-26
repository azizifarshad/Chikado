using Chikado.Domain.Enums;

namespace Chikado.Domain.Entities;

public sealed class UserFollow
{
    public Guid FollowerId { get; set; }
    public Guid FolloweeId { get; set; }
    public FollowStatus Status { get; set; } = FollowStatus.Pending;
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? RespondedAt { get; set; }

    public User Follower { get; set; } = null!;
    public User Followee { get; set; } = null!;
}
