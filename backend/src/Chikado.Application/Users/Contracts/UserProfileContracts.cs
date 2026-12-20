namespace Chikado.Application.Users.Contracts;

public sealed record WishlistPreviewDto(
    Guid Id,
    string Image,
    string Alt,
    bool IsReserved = false);

public sealed record UserWishlistSummaryDto(
    Guid Id,
    string Title,
    string Visibility,
    int ItemCount,
    IReadOnlyList<WishlistPreviewDto> Items,
    bool IsPublic = false);

public sealed record ReservedItemPreviewDto(
    Guid Id,
    string Image,
    string Alt,
    string Title,
    string Status,
    string ReserverAvatar,
    Guid OwnerId = default,
    string OwnerName = "",
    DateOnly? TargetDate = null);

public sealed record FollowUserDto(
    Guid Id,
    string Name,
    string Username,
    string Avatar,
    bool IsFollowing,
    string FollowStatus,
    string IncomingFollowStatus,
    bool IsMutualFollow,
    DateTimeOffset RequestedAt);

public sealed record UserProfileDto(
    Guid Id,
    string Name,
    string Username,
    string? Bio,
    string Avatar,
    string Cover,
    DateOnly BirthDate,
    string Gender,
    int Followers,
    int Following,
    bool IsFollowing,
    bool IsMutualFollow,
    int WishlistCount,
    IReadOnlyList<WishlistPreviewDto> Wishlist,
    IReadOnlyList<UserWishlistSummaryDto> Wishlists,
    string FollowStatus = "none",
    string IncomingFollowStatus = "none",
    int PendingFollowRequestsCount = 0,
    int SentFollowRequestsCount = 0,
    bool HasLockedWishlist = false);

public sealed record MyProfileResponse(
    UserProfileDto User,
    IReadOnlyList<WishlistPreviewDto> Wishlist,
    int WishlistCount,
    IReadOnlyList<ReservedItemPreviewDto> Reserved,
    int ReservedCount);

public sealed record UpdateProfileRequest(
    string? Name,
    string? Bio,
    DateOnly? BirthDate,
    string? Gender = null,
    string? Username = null);

public sealed record FollowRequest(bool? Follow = null);

public sealed record FollowResultDto(
    bool IsFollowing,
    bool IsMutualFollow,
    int Followers,
    string FollowStatus = "none",
    string IncomingFollowStatus = "none",
    int Following = 0);

public sealed record FollowActionResultDto(
    bool Succeeded,
    string Message,
    int Followers,
    int Following,
    int PendingFollowRequestsCount,
    bool IsFollowing,
    string FollowStatus,
    string IncomingFollowStatus,
    bool IsMutualFollow);
