namespace Chikado.Application.Wishlists;

/// <summary>
/// Centralizes the default wishlist item placeholder image and legacy path mapping.
/// </summary>
public static class WishlistImages
{
    public const string DefaultItemImage = "/images/wishlist-placeholder.webp";

    private static readonly HashSet<string> LegacyDefaultPaths = new(StringComparer.OrdinalIgnoreCase)
    {
        "/images/wishlist-1.jpg",
        "/images/wishlist-2.jpg",
        "/images/wishlist-3.jpg",
        "/images/wishlist-4.jpg"
    };

    public static bool IsDefaultOrLegacy(string? imageUrl)
    {
        if (string.IsNullOrWhiteSpace(imageUrl))
        {
            return true;
        }

        var trimmed = imageUrl.Trim();
        return string.Equals(trimmed, DefaultItemImage, StringComparison.OrdinalIgnoreCase)
            || LegacyDefaultPaths.Contains(trimmed);
    }

    public static string Resolve(string? imageUrl) =>
        IsDefaultOrLegacy(imageUrl) ? DefaultItemImage : imageUrl!.Trim();
}
