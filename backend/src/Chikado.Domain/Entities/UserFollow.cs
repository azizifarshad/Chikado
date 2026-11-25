namespace Chikado.Domain.Entities;

public sealed class UserFollow
{
    public Guid FollowerId { get; set; }
    public Guid FolloweeId { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;

    public User Follower { get; set; } = null!;
    public User Followee { get; set; } = null!;
}
