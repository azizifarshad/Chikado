namespace Chikado.Domain.Entities;

public sealed class RefreshToken
{
    public Guid Id { get; set; } = Guid.CreateVersion7();
    public Guid UserId { get; set; }
    public required string TokenHash { get; set; }
    public DateTimeOffset ExpiresAt { get; set; }
    public DateTimeOffset? RevokedAt { get; set; }
    public DateTimeOffset? ReplacedAt { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;

    public User User { get; set; } = null!;

    public bool IsActive(DateTimeOffset utcNow) => RevokedAt is null && ExpiresAt > utcNow;

    public bool IsWithinRotationGrace(DateTimeOffset utcNow, TimeSpan graceWindow) =>
        ReplacedAt.HasValue
        && RevokedAt == ReplacedAt
        && ExpiresAt > utcNow
        && (utcNow - ReplacedAt.Value) <= graceWindow;
}
