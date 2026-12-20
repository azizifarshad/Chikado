using Chikado.Application.Wishlists.Contracts;

namespace Chikado.Application.Wishlists.Interfaces;

public interface IWishlistService
{
    Task<(bool Found, bool Forbidden, bool InvalidVisibility, WishlistDataDto? Data)> GetWishlistByUserIdAsync(
        Guid targetUserId,
        Guid? requesterId,
        string? visibility = null,
        CancellationToken cancellationToken = default);
    Task<(bool Found, bool Forbidden, WishlistItemDetailDto? Detail)> GetWishlistItemAsync(
        Guid targetUserId,
        Guid itemId,
        Guid? requesterId,
        CancellationToken cancellationToken = default);
    Task<(bool Succeeded, int StatusCode, string Message, WishlistEntryDto? Item)> CreateItemAsync(
        Guid requesterId,
        Guid targetUserId,
        CreateWishlistItemRequest request,
        CancellationToken cancellationToken = default);
    Task<(bool Succeeded, int StatusCode, string Message, WishlistEntryDto? Item)> UpdateItemAsync(
        Guid requesterId,
        Guid itemId,
        UpdateWishlistItemRequest request,
        CancellationToken cancellationToken = default);
    Task<(bool Succeeded, int StatusCode, string Message)> DeleteItemAsync(
        Guid requesterId,
        Guid itemId,
        CancellationToken cancellationToken = default);
    Task<(bool Succeeded, int StatusCode, string Message, WishlistSummaryDto? Summary)> UpdateWishlistTitleAsync(
        Guid ownerId,
        string visibility,
        string title,
        CancellationToken cancellationToken = default);
    Task<(bool Succeeded, int StatusCode, string Message, WishlistSummaryDto? Summary)> UpdateWishlistPrivacyAsync(
        Guid ownerId,
        string visibility,
        bool isPublic,
        CancellationToken cancellationToken = default);
    Task<(bool Succeeded, int StatusCode, string Message)> DeleteWishlistAsync(
        Guid ownerId,
        string visibility,
        CancellationToken cancellationToken = default);
    Task<IReadOnlyList<CloseFriendUserDto>> GetCloseFriendsAsync(
        Guid ownerId,
        CancellationToken cancellationToken = default);
    Task<(bool Succeeded, int StatusCode, string Message, CloseFriendUserDto? Friend)> AddCloseFriendAsync(
        Guid ownerId,
        Guid viewerUserId,
        CancellationToken cancellationToken = default);
    Task<bool> RemoveCloseFriendAsync(
        Guid ownerId,
        Guid viewerUserId,
        CancellationToken cancellationToken = default);
    Task<(bool Succeeded, int StatusCode, string Message, ReserveResultDto? Result)> SetReserveAsync(
        Guid requesterId,
        Guid targetUserId,
        Guid itemId,
        bool? reserve,
        DateOnly? targetDate = null,
        CancellationToken cancellationToken = default);
    Task<(bool Succeeded, int StatusCode, string Message, FavoriteResultDto? Result)> SetFavoriteAsync(
        Guid requesterId,
        Guid targetUserId,
        Guid itemId,
        bool? favorite,
        CancellationToken cancellationToken = default);
    Task<IReadOnlyList<ReservedByMeItemDto>> GetReservedByMeAsync(Guid requesterId, CancellationToken cancellationToken = default);
}
