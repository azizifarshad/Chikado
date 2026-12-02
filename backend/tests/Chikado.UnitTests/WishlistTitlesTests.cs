using Chikado.Application.Wishlists.Contracts;
using Chikado.Domain.Enums;
using Xunit;

namespace Chikado.UnitTests;

public sealed class WishlistTitlesTests
{
    [Theory]
    [InlineData(WishlistVisibility.Followers, true, "ویش لیست من")]
    [InlineData(WishlistVisibility.Followers, false, "ویش لیست")]
    [InlineData(WishlistVisibility.CloseFriends, true, "ویش لیست کلوز فرند")]
    [InlineData(WishlistVisibility.CloseFriends, false, "ویش لیست کلوز فرند")]
    public void DefaultTitle_ReturnsExpectedLocalizedTitle(
        WishlistVisibility visibility,
        bool isOwner,
        string expected)
    {
        Assert.Equal(expected, WishlistVisibilityMapper.DefaultTitle(visibility, isOwner));
    }

    [Theory]
    [InlineData(null, WishlistVisibility.Followers, true, "ویش لیست من")]
    [InlineData(null, WishlistVisibility.Followers, false, "ویش لیست")]
    [InlineData("ویش لیست", WishlistVisibility.Followers, true, "ویش لیست من")]
    [InlineData("ویش لیست", WishlistVisibility.Followers, false, "ویش لیست")]
    [InlineData("ویش لیست من", WishlistVisibility.Followers, false, "ویش لیست")]
    [InlineData("ویش لیست فرزانه", WishlistVisibility.Followers, true, "ویش لیست من")]
    [InlineData("ویش‌لیست فرزانه", WishlistVisibility.Followers, false, "ویش لیست")]
    [InlineData("ویش لیست farzane.azizi", WishlistVisibility.Followers, true, "ویش لیست من")]
    [InlineData("دوستان نزدیک", WishlistVisibility.CloseFriends, true, "ویش لیست کلوز فرند")]
    [InlineData("دوستان نزدیک", WishlistVisibility.CloseFriends, false, "ویش لیست کلوز فرند")]
    [InlineData("لیست هدیه تولد", WishlistVisibility.Followers, true, "لیست هدیه تولد")]
    [InlineData("لیست هدیه تولد", WishlistVisibility.Followers, false, "لیست هدیه تولد")]
    [InlineData("VIP List", WishlistVisibility.CloseFriends, false, "VIP List")]
    public void ResolveTitle_NormalizesLegacyAndDefaults_WhilePreservingCustomTitles(
        string? storedTitle,
        WishlistVisibility visibility,
        bool isOwner,
        string expected)
    {
        var actual = WishlistVisibilityMapper.ResolveTitle(
            storedTitle,
            visibility,
            isOwner,
            legacyOwnerName: "فرزانه",
            legacyOwnerUsername: "farzane.azizi");

        Assert.Equal(expected, actual);
    }
}
