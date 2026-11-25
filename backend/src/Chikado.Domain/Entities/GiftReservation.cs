using Chikado.Domain.Enums;

namespace Chikado.Domain.Entities;

public sealed class GiftReservation
{
    public Guid Id { get; set; } = Guid.CreateVersion7();
    public Guid WishlistItemId { get; set; }
    public Guid ReserverId { get; set; }
    public ReservationStatus Status { get; set; } = ReservationStatus.Active;
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;

    public WishlistItem WishlistItem { get; set; } = null!;
    public User Reserver { get; set; } = null!;
}
