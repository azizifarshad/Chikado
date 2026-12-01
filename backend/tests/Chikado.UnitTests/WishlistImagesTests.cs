using Chikado.Application.Wishlists;
using Xunit;

namespace Chikado.UnitTests;

public sealed class WishlistImagesTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("/images/wishlist-1.jpg")]
    [InlineData("/images/wishlist-2.jpg")]
    [InlineData("/images/wishlist-3.jpg")]
    [InlineData("/images/wishlist-4.jpg")]
    [InlineData(" /IMAGES/WISHLIST-1.JPG ")]
    [InlineData("/images/wishlist-placeholder.webp")]
    public void Resolve_ReturnsDefaultPlaceholder_ForEmptyOrLegacyImages(string? input)
    {
        Assert.True(WishlistImages.IsDefaultOrLegacy(input));
        Assert.Equal(WishlistImages.DefaultItemImage, WishlistImages.Resolve(input));
    }

    [Theory]
    [InlineData("/uploads/wishlist/abc.webp", "/uploads/wishlist/abc.webp")]
    [InlineData(" /uploads/wishlist/custom.jpg ", "/uploads/wishlist/custom.jpg")]
    public void Resolve_PreservesCustomUploadedImages(string input, string expected)
    {
        Assert.False(WishlistImages.IsDefaultOrLegacy(input));
        Assert.Equal(expected, WishlistImages.Resolve(input));
    }
}
