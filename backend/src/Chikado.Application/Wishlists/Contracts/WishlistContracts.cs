using Chikado.Domain.Enums;

namespace Chikado.Application.Wishlists.Contracts;

public static class WishlistVisibilityMapper
{
    public static string ToApiString(WishlistVisibility visibility) => visibility switch
    {
        WishlistVisibility.CloseFriends => "close_friends",
        _ => "followers"
    };

    public static bool TryParseApiString(string? value, out WishlistVisibility visibility)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            visibility = WishlistVisibility.Followers;
            return true;
        }

        switch (value.Trim().ToLowerInvariant())
        {
            case "followers":
            case "public":
            case "default":
                visibility = WishlistVisibility.Followers;
                return true;
            case "close_friends":
            case "close-friends":
            case "closefriends":
                visibility = WishlistVisibility.CloseFriends;
                return true;
            default:
                visibility = WishlistVisibility.Followers;
                return false;
        }
    }

    public static string DefaultTitle(WishlistVisibility visibility, bool isOwner = false) => visibility switch
    {
        WishlistVisibility.CloseFriends => "لیست کادو دوستای خاص",
        _ => isOwner ? "لیست کادو من" : "لیست کادو"
    };

    public static string ResolveTitle(
        string? storedTitle,
        WishlistVisibility visibility,
        bool isOwner,
        string? legacyOwnerName = null,
        string? legacyOwnerUsername = null)
    {
        var trimmed = storedTitle?.Trim();
        if (string.IsNullOrWhiteSpace(trimmed))
        {
            return DefaultTitle(visibility, isOwner);
        }

        if (visibility == WishlistVisibility.CloseFriends)
        {
            return string.Equals(trimmed, "دوستان نزدیک", StringComparison.Ordinal)
                || string.Equals(trimmed, "دوستای خاص", StringComparison.Ordinal)
                || string.Equals(trimmed, "لیست کادو دوستای خاص", StringComparison.Ordinal)
                || string.Equals(trimmed, "ویش لیست کلوز فرند", StringComparison.Ordinal)
                || string.Equals(trimmed, "ویش‌لیست کلوز فرند", StringComparison.Ordinal)
                || string.Equals(trimmed, "لیست کادو کلوز فرند", StringComparison.Ordinal)
                ? DefaultTitle(WishlistVisibility.CloseFriends, isOwner)
                : trimmed;
        }

        if (string.Equals(trimmed, "ویش لیست", StringComparison.Ordinal)
            || string.Equals(trimmed, "ویش‌لیست", StringComparison.Ordinal)
            || string.Equals(trimmed, "ویش لیست من", StringComparison.Ordinal)
            || string.Equals(trimmed, "ویش‌لیست من", StringComparison.Ordinal)
            || string.Equals(trimmed, "لیست کادو", StringComparison.Ordinal)
            || string.Equals(trimmed, "لیست کادو من", StringComparison.Ordinal)
            || MatchesLegacyOwnerTitle(trimmed, legacyOwnerName)
            || MatchesLegacyOwnerTitle(trimmed, legacyOwnerUsername))
        {
            return DefaultTitle(WishlistVisibility.Followers, isOwner);
        }

        return trimmed;
    }

    private static bool MatchesLegacyOwnerTitle(string title, string? ownerIdentifier) =>
        !string.IsNullOrWhiteSpace(ownerIdentifier)
        && (string.Equals(title, $"ویش لیست {ownerIdentifier}", StringComparison.Ordinal)
            || string.Equals(title, $"ویش‌لیست {ownerIdentifier}", StringComparison.Ordinal)
            || string.Equals(title, $"لیست کادو {ownerIdentifier}", StringComparison.Ordinal));
}

public sealed record WishlistReserverDto(Guid Id, string Avatar);

public sealed record WishlistOwnerDto(Guid Id, string Name, string Username, string Avatar);

public sealed record WishlistEntryDto(
    Guid Id,
    string Title,
    decimal Price,
    string? Brand,
    string Image,
    string? Size,
    string[] Colors,
    string? ShopUrl,
    bool IsReserved,
    IReadOnlyList<WishlistReserverDto>? ReservedBy,
    bool ReservedByMe,
    bool IsFavorite,
    DateOnly? ReservationDate = null);

public sealed record WishlistDataDto(
    Guid Id,
    string Visibility,
    WishlistOwnerDto Owner,
    string Title,
    IReadOnlyList<WishlistEntryDto> Items,
    bool IsPublic = false);

public sealed record WishlistItemDetailDto(
    WishlistOwnerDto Owner,
    WishlistEntryDto Item,
    string Visibility,
    string WishlistTitle,
    bool IsPublic = false);

public sealed record CreateWishlistItemRequest(
    string Title,
    string? Link,
    string? Note,
    decimal? Price,
    string? Image,
    string? Size = null,
    string[]? Colors = null,
    string? Visibility = null);

public sealed record UpdateWishlistItemRequest(
    string? Title,
    string? Link,
    string? Note,
    decimal? Price,
    string? Image,
    string? Size,
    string[]? Colors,
    string? Visibility = null);

public sealed record UpdateWishlistTitleRequest(string Title);

public sealed record UpdateWishlistPrivacyRequest(bool IsPublic);

public sealed record WishlistSummaryDto(
    Guid Id,
    string Title,
    string Visibility,
    int ItemCount,
    bool IsPublic = false);

public sealed record CloseFriendUserDto(
    Guid Id,
    string Name,
    string Username,
    string Avatar);

public sealed record ReserveWishlistItemRequest(bool? Reserve = null, DateOnly? TargetDate = null);

public sealed record FavoriteWishlistItemRequest(bool? Fav = null);

public sealed record ReserveResultDto(
    bool ReservedByMe,
    bool IsReserved,
    IReadOnlyList<WishlistReserverDto>? ReservedBy,
    DateOnly? ReservationDate = null);

public sealed record FavoriteResultDto(bool IsFavorite);

public sealed record ReservedByMeItemDto(
    Guid Id,
    Guid OwnerId,
    string OwnerName,
    string Image,
    string Alt,
    string Title,
    string Status,
    string ReserverAvatar,
    DateOnly? TargetDate = null);

public sealed record PreviewWishlistLinkRequest(string Url);

public sealed record WishlistLinkPreviewDto(
    bool FoundAny,
    string NormalizedUrl,
    string? Title,
    string? ImageUrl,
    decimal? PriceTomans,
    string SourceType,
    string? SiteName,
    string? Message = null);
