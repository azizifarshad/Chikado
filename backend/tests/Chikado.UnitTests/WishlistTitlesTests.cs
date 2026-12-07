using Chikado.Application.Wishlists.Contracts;
using Chikado.Domain.Enums;
using Xunit;

namespace Chikado.UnitTests;

public sealed class WishlistTitlesTests
{
    [Theory]
    [InlineData(WishlistVisibility.Followers, true, "لیست کادو من")]
    [InlineData(WishlistVisibility.Followers, false, "لیست کادو")]
    [InlineData(WishlistVisibility.CloseFriends, true, "لیست کادو دوستای خاص")]
    [InlineData(WishlistVisibility.CloseFriends, false, "لیست کادو دوستای خاص")]
    public void DefaultTitle_ReturnsExpectedLocalizedTitle(
        WishlistVisibility visibility,
        bool isOwner,
        string expected)
    {
        Assert.Equal(expected, WishlistVisibilityMapper.DefaultTitle(visibility, isOwner));
    }

    [Theory]
    [InlineData(null, WishlistVisibility.Followers, true, "لیست کادو من")]
    [InlineData(null, WishlistVisibility.Followers, false, "لیست کادو")]
    [InlineData("لیست کادو", WishlistVisibility.Followers, true, "لیست کادو من")]
    [InlineData("لیست کادو", WishlistVisibility.Followers, false, "لیست کادو")]
    [InlineData("لیست کادو من", WishlistVisibility.Followers, false, "لیست کادو")]
    [InlineData("ویش لیست", WishlistVisibility.Followers, true, "لیست کادو من")]
    [InlineData("ویش لیست", WishlistVisibility.Followers, false, "لیست کادو")]
    [InlineData("ویش لیست من", WishlistVisibility.Followers, false, "لیست کادو")]
    [InlineData("ویش لیست فرزانه", WishlistVisibility.Followers, true, "لیست کادو من")]
    [InlineData("ویش‌لیست فرزانه", WishlistVisibility.Followers, false, "لیست کادو")]
    [InlineData("ویش لیست farzane.azizi", WishlistVisibility.Followers, true, "لیست کادو من")]
    [InlineData("دوستان نزدیک", WishlistVisibility.CloseFriends, true, "لیست کادو دوستای خاص")]
    [InlineData("دوستان نزدیک", WishlistVisibility.CloseFriends, false, "لیست کادو دوستای خاص")]
    [InlineData("ویش لیست کلوز فرند", WishlistVisibility.CloseFriends, true, "لیست کادو دوستای خاص")]
    [InlineData("ویش لیست کلوز فرند", WishlistVisibility.CloseFriends, false, "لیست کادو دوستای خاص")]
    [InlineData("لیست کادو کلوز فرند", WishlistVisibility.CloseFriends, true, "لیست کادو دوستای خاص")]
    [InlineData("لیست کادو دوستای خاص", WishlistVisibility.CloseFriends, false, "لیست کادو دوستای خاص")]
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
