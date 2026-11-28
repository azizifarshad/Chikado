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

    public static string DefaultTitle(WishlistVisibility visibility, string ownerName) => visibility switch
    {
        WishlistVisibility.CloseFriends => "دوستان نزدیک",
        _ => $"ویش لیست {ownerName}"
    };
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
    bool IsFavorite);

public sealed record WishlistDataDto(
    Guid Id,
    string Visibility,
    WishlistOwnerDto Owner,
    string Title,
    IReadOnlyList<WishlistEntryDto> Items);

public sealed record WishlistItemDetailDto(
    WishlistOwnerDto Owner,
    WishlistEntryDto Item,
    string Visibility,
    string WishlistTitle);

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

public sealed record WishlistSummaryDto(
    Guid Id,
    string Title,
    string Visibility,
    int ItemCount);

public sealed record CloseFriendUserDto(
    Guid Id,
    string Name,
    string Username,
    string Avatar);

public sealed record ReserveWishlistItemRequest(bool? Reserve = null);

public sealed record FavoriteWishlistItemRequest(bool? Fav = null);

public sealed record ReserveResultDto(bool ReservedByMe, bool IsReserved, IReadOnlyList<WishlistReserverDto>? ReservedBy);

public sealed record FavoriteResultDto(bool IsFavorite);

public sealed record ReservedByMeItemDto(
    Guid Id,
    Guid OwnerId,
    string OwnerName,
    string Image,
    string Alt,
    string Title,
    string Status,
    string ReserverAvatar);
