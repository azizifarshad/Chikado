using Chikado.Domain.Enums;

namespace Chikado.Domain.Entities;

public sealed class GiftReservation
{
    public Guid Id { get; set; } = Guid.CreateVersion7();
    public Guid WishlistItemId { get; set; }
    public Guid OwnerId { get; set; }
    public Guid ReserverId { get; set; }
    public DateOnly TargetDate { get; set; }
    public ReservationStatus Status { get; set; } = ReservationStatus.Active;
    public DateTimeOffset? FollowUpSentAt { get; set; }
    public bool? ReserverConfirmedPurchase { get; set; }
    public bool? OwnerConfirmedReceipt { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;

    public WishlistItem WishlistItem { get; set; } = null!;
    public User Owner { get; set; } = null!;
    public User Reserver { get; set; } = null!;
}
