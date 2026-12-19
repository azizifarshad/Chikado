using Chikado.Application.Wishlists.Contracts;

namespace Chikado.Application.Wishlists.Interfaces;

public interface IWishlistLinkPreviewService
{
    Task<(bool Succeeded, int StatusCode, WishlistLinkPreviewDto? Result, string? ErrorMessage)> PreviewAsync(
        string? rawUrl,
        CancellationToken cancellationToken = default);
}
