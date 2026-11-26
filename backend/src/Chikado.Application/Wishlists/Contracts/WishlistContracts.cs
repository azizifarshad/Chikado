namespace Chikado.Application.Wishlists.Contracts;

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
    WishlistOwnerDto Owner,
    string Title,
    IReadOnlyList<WishlistEntryDto> Items);

public sealed record WishlistItemDetailDto(
    WishlistOwnerDto Owner,
    WishlistEntryDto Item);

public sealed record CreateWishlistItemRequest(
    string Title,
    string? Link,
    string? Note,
    decimal? Price,
    string? Image,
    string? Size = null,
    string[]? Colors = null);

public sealed record UpdateWishlistItemRequest(
    string? Title,
    string? Link,
    string? Note,
    decimal? Price,
    string? Image,
    string? Size,
    string[]? Colors);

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
