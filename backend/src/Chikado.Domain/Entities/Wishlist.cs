using Chikado.Domain.Enums;

namespace Chikado.Domain.Entities;

public sealed class Wishlist
{
    public Guid Id { get; set; } = Guid.CreateVersion7();
    public Guid OwnerId { get; set; }
    public required string Title { get; set; }
    public WishlistVisibility Visibility { get; set; } = WishlistVisibility.Followers;
    public bool IsPublic { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;

    public User Owner { get; set; } = null!;
    public ICollection<WishlistItem> Items { get; set; } = [];
    public ICollection<WishlistAllowedViewer> AllowedViewers { get; set; } = [];
}
