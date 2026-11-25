namespace Chikado.Domain.Entities;

public sealed class WishlistItem
{
    public Guid Id { get; set; } = Guid.CreateVersion7();
    public Guid WishlistId { get; set; }
    public required string Title { get; set; }
    public decimal Price { get; set; }
    public string? Brand { get; set; }
    public string? ImageUrl { get; set; }
    public string? Size { get; set; }
    public string[] Colors { get; set; } = [];
    public string? ShopUrl { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;

    public Wishlist Wishlist { get; set; } = null!;
    public ICollection<GiftReservation> Reservations { get; set; } = [];
    public ICollection<WishlistFavorite> Favorites { get; set; } = [];
}
