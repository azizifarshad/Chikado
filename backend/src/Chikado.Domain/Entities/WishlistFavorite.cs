namespace Chikado.Domain.Entities;

public sealed class WishlistFavorite
{
    public Guid UserId { get; set; }
    public Guid WishlistItemId { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;

    public User User { get; set; } = null!;
    public WishlistItem WishlistItem { get; set; } = null!;
}
