using Chikado.Application.Wishlists.Contracts;

namespace Chikado.Application.Wishlists.Interfaces;

public interface IWishlistService
{
    Task<WishlistDataDto?> GetWishlistByUserIdAsync(Guid targetUserId, Guid? requesterId, CancellationToken cancellationToken = default);
    Task<WishlistItemDetailDto?> GetWishlistItemAsync(Guid targetUserId, Guid itemId, Guid? requesterId, CancellationToken cancellationToken = default);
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
    Task<(bool Succeeded, int StatusCode, string Message, ReserveResultDto? Result)> SetReserveAsync(
        Guid requesterId,
        Guid targetUserId,
        Guid itemId,
        bool? reserve,
        CancellationToken cancellationToken = default);
    Task<(bool Succeeded, int StatusCode, string Message, FavoriteResultDto? Result)> SetFavoriteAsync(
        Guid requesterId,
        Guid targetUserId,
        Guid itemId,
        bool? favorite,
        CancellationToken cancellationToken = default);
    Task<IReadOnlyList<ReservedByMeItemDto>> GetReservedByMeAsync(Guid requesterId, CancellationToken cancellationToken = default);
}
