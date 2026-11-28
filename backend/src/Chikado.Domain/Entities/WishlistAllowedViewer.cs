namespace Chikado.Domain.Entities;

public sealed class WishlistAllowedViewer
{
    public Guid WishlistId { get; set; }
    public Guid ViewerUserId { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;

    public Wishlist Wishlist { get; set; } = null!;
    public User ViewerUser { get; set; } = null!;
}
