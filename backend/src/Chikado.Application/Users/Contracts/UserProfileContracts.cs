namespace Chikado.Application.Users.Contracts;

public sealed record WishlistPreviewDto(
    Guid Id,
    string Image,
    string Alt);

public sealed record ReservedItemPreviewDto(
    Guid Id,
    string Image,
    string Alt,
    string Title,
    string Status,
    string ReserverAvatar);

public sealed record UserProfileDto(
    Guid Id,
    string Name,
    string Username,
    string? Bio,
    string Avatar,
    string Cover,
    DateOnly BirthDate,
    int Followers,
    int Following,
    bool IsFollowing,
    bool IsMutualFollow,
    int WishlistCount,
    IReadOnlyList<WishlistPreviewDto> Wishlist);

public sealed record MyProfileResponse(
    UserProfileDto User,
    IReadOnlyList<WishlistPreviewDto> Wishlist,
    int WishlistCount,
    IReadOnlyList<ReservedItemPreviewDto> Reserved,
    int ReservedCount);

public sealed record UpdateProfileRequest(
    string? Name,
    string? Bio,
    DateOnly? BirthDate);

public sealed record FollowRequest(bool? Follow = null);

public sealed record FollowResultDto(
    bool IsFollowing,
    bool IsMutualFollow,
    int Followers);
