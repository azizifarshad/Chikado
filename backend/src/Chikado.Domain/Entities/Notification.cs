using Chikado.Domain.Enums;

namespace Chikado.Domain.Entities;

public sealed class Notification
{
    public Guid Id { get; set; } = Guid.CreateVersion7();
    public Guid RecipientUserId { get; set; }
    public NotificationType Type { get; set; }
    public required string Title { get; set; }
    public required string Message { get; set; }
    public bool IsRead { get; set; }
    public Guid? ActorUserId { get; set; }
    public Guid? GiftItemId { get; set; }
    public Guid? ReservationId { get; set; }
    public string? TargetUrl { get; set; }
    public string? ReminderGroupKey { get; set; }
    public bool IsReminderMuted { get; set; }
    public string? ActionKind { get; set; }
    public string? ActionResponse { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;

    public User RecipientUser { get; set; } = null!;
    public User? ActorUser { get; set; }
    public WishlistItem? GiftItem { get; set; }
    public GiftReservation? Reservation { get; set; }
}
