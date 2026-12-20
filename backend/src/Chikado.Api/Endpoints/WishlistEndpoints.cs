using System.Security.Claims;
using Chikado.Application.Storage;
using Chikado.Application.Wishlists.Contracts;
using Chikado.Application.Wishlists.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace Chikado.Api.Endpoints;

public static class WishlistEndpoints
{
    public static IEndpointRouteBuilder MapWishlistEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/api/v1/users/{id:guid}/wishlist", async (
            Guid id,
            [FromQuery] string? visibility,
            ClaimsPrincipal principal,
            IWishlistService wishlistService,
            CancellationToken ct) =>
        {
            Guid? requesterId = ProfileAndUsersEndpoints.TryGetUserId(principal, out var reqId) ? reqId : null;
            var (found, forbidden, invalidVisibility, data) = await wishlistService.GetWishlistByUserIdAsync(id, requesterId, visibility, ct);
            if (invalidVisibility)
            {
                return Results.BadRequest(new { success = false, message = "نوع دسترسی لیست کادو نامعتبر است." });
            }
            if (!found)
            {
                return Results.NotFound();
            }
            if (forbidden)
            {
                return requesterId.HasValue
                    ? Results.Json(new { success = false, message = "شما به این لیست کادو دسترسی ندارید." }, statusCode: 403)
                    : Results.Unauthorized();
            }
            return Results.Ok(data);
        }).WithTags("Wishlist");

        endpoints.MapPost("/api/v1/users/{id:guid}/wishlist", async (
            Guid id,
            [FromBody] CreateWishlistItemRequest request,
            ClaimsPrincipal principal,
            IWishlistService wishlistService,
            CancellationToken ct) =>
        {
            if (!ProfileAndUsersEndpoints.TryGetUserId(principal, out var requesterId))
            {
                return Results.Unauthorized();
            }

            var (succeeded, statusCode, message, item) = await wishlistService.CreateItemAsync(requesterId, id, request, ct);
            return succeeded
                ? Results.Created($"/api/v1/users/{id}/wishlist/{item!.Id}", item)
                : Results.Json(new { success = false, message }, statusCode: statusCode);
        }).WithTags("Wishlist").RequireAuthorization();

        endpoints.MapGet("/api/v1/users/{id:guid}/wishlist/{itemId:guid}", async (
            Guid id,
            Guid itemId,
            ClaimsPrincipal principal,
            IWishlistService wishlistService,
            CancellationToken ct) =>
        {
            Guid? requesterId = ProfileAndUsersEndpoints.TryGetUserId(principal, out var reqId) ? reqId : null;
            var (found, forbidden, detail) = await wishlistService.GetWishlistItemAsync(id, itemId, requesterId, ct);
            if (!found)
            {
                return Results.NotFound();
            }
            if (forbidden)
            {
                return requesterId.HasValue
                    ? Results.Json(new { success = false, message = "شما به این لیست کادو دسترسی ندارید." }, statusCode: 403)
                    : Results.Unauthorized();
            }
            return Results.Ok(detail);
        }).WithTags("Wishlist");

        endpoints.MapPatch("/api/v1/profile/wishlists/{visibility}", async (
            string visibility,
            [FromBody] UpdateWishlistTitleRequest request,
            ClaimsPrincipal principal,
            IWishlistService wishlistService,
            CancellationToken ct) =>
        {
            if (!ProfileAndUsersEndpoints.TryGetUserId(principal, out var requesterId))
            {
                return Results.Unauthorized();
            }

            var (succeeded, statusCode, message, summary) = await wishlistService.UpdateWishlistTitleAsync(requesterId, visibility, request.Title, ct);
            return succeeded
                ? Results.Ok(summary)
                : Results.Json(new { success = false, message }, statusCode: statusCode);
        }).WithTags("Wishlist").RequireAuthorization();

        endpoints.MapPatch("/api/v1/profile/wishlists/{visibility}/privacy", async (
            string visibility,
            [FromBody] UpdateWishlistPrivacyRequest request,
            ClaimsPrincipal principal,
            IWishlistService wishlistService,
            CancellationToken ct) =>
        {
            if (!ProfileAndUsersEndpoints.TryGetUserId(principal, out var requesterId))
            {
                return Results.Unauthorized();
            }

            var (succeeded, statusCode, message, summary) = await wishlistService.UpdateWishlistPrivacyAsync(requesterId, visibility, request.IsPublic, ct);
            return succeeded
                ? Results.Ok(summary)
                : Results.Json(new { success = false, message }, statusCode: statusCode);
        }).WithTags("Wishlist").RequireAuthorization();

        endpoints.MapDelete("/api/v1/profile/wishlists/{visibility}", async (
            string visibility,
            ClaimsPrincipal principal,
            IWishlistService wishlistService,
            CancellationToken ct) =>
        {
            if (!ProfileAndUsersEndpoints.TryGetUserId(principal, out var requesterId))
            {
                return Results.Unauthorized();
            }

            var (succeeded, statusCode, message) = await wishlistService.DeleteWishlistAsync(requesterId, visibility, ct);
            return succeeded
                ? Results.Ok(new { success = true })
                : Results.Json(new { success = false, message }, statusCode: statusCode);
        }).WithTags("Wishlist").RequireAuthorization();

        endpoints.MapGet("/api/v1/profile/wishlists/close-friends", async (
            ClaimsPrincipal principal,
            IWishlistService wishlistService,
            CancellationToken ct) =>
        {
            if (!ProfileAndUsersEndpoints.TryGetUserId(principal, out var requesterId))
            {
                return Results.Unauthorized();
            }

            return Results.Ok(await wishlistService.GetCloseFriendsAsync(requesterId, ct));
        }).WithTags("Wishlist").RequireAuthorization();

        endpoints.MapPost("/api/v1/profile/wishlists/close-friends/{viewerId:guid}", async (
            Guid viewerId,
            ClaimsPrincipal principal,
            IWishlistService wishlistService,
            CancellationToken ct) =>
        {
            if (!ProfileAndUsersEndpoints.TryGetUserId(principal, out var requesterId))
            {
                return Results.Unauthorized();
            }

            var (succeeded, statusCode, message, friend) = await wishlistService.AddCloseFriendAsync(requesterId, viewerId, ct);
            return succeeded
                ? Results.Ok(friend)
                : Results.Json(new { success = false, message }, statusCode: statusCode);
        }).WithTags("Wishlist").RequireAuthorization();

        endpoints.MapDelete("/api/v1/profile/wishlists/close-friends/{viewerId:guid}", async (
            Guid viewerId,
            ClaimsPrincipal principal,
            IWishlistService wishlistService,
            CancellationToken ct) =>
        {
            if (!ProfileAndUsersEndpoints.TryGetUserId(principal, out var requesterId))
            {
                return Results.Unauthorized();
            }

            var removed = await wishlistService.RemoveCloseFriendAsync(requesterId, viewerId, ct);
            return removed ? Results.Ok(new { success = true }) : Results.NotFound();
        }).WithTags("Wishlist").RequireAuthorization();

        endpoints.MapPatch("/api/v1/wishlist/items/{itemId:guid}", async (
            Guid itemId,
            [FromBody] UpdateWishlistItemRequest request,
            ClaimsPrincipal principal,
            IWishlistService wishlistService,
            CancellationToken ct) =>
        {
            if (!ProfileAndUsersEndpoints.TryGetUserId(principal, out var requesterId))
            {
                return Results.Unauthorized();
            }

            var (succeeded, statusCode, message, item) = await wishlistService.UpdateItemAsync(requesterId, itemId, request, ct);
            return succeeded
                ? Results.Ok(item)
                : Results.Json(new { success = false, message }, statusCode: statusCode);
        }).WithTags("Wishlist").RequireAuthorization();

        endpoints.MapDelete("/api/v1/wishlist/items/{itemId:guid}", async (
            Guid itemId,
            ClaimsPrincipal principal,
            IWishlistService wishlistService,
            CancellationToken ct) =>
        {
            if (!ProfileAndUsersEndpoints.TryGetUserId(principal, out var requesterId))
            {
                return Results.Unauthorized();
            }

            var (succeeded, statusCode, message) = await wishlistService.DeleteItemAsync(requesterId, itemId, ct);
            return succeeded
                ? Results.Ok(new { success = true })
                : Results.Json(new { success = false, message }, statusCode: statusCode);
        }).WithTags("Wishlist").RequireAuthorization();

        endpoints.MapPost("/api/v1/wishlist/upload-image", async (
            IFormFile file,
            IFileStorageService fileStorageService,
            CancellationToken ct) =>
        {
            try
            {
                await using var stream = file.OpenReadStream();
                var stored = await fileStorageService.SaveImageAsync(stream, file.FileName, file.ContentType, "wishlist", ct);
                return Results.Ok(new { url = stored.RelativeUrl });
            }
            catch (ArgumentException ex)
            {
                return Results.BadRequest(new { success = false, message = ex.Message });
            }
        }).WithTags("Wishlist").RequireAuthorization().DisableAntiforgery();

        endpoints.MapPost("/api/v1/wishlist/preview-link", async (
            [FromBody] PreviewWishlistLinkRequest request,
            IWishlistLinkPreviewService previewService,
            CancellationToken ct) =>
        {
            var (succeeded, statusCode, result, errorMessage) = await previewService.PreviewAsync(request.Url, ct);
            if (!succeeded)
            {
                return Results.Json(new { success = false, message = errorMessage }, statusCode: statusCode);
            }

            return Results.Ok(result);
        }).WithTags("Wishlist").RequireAuthorization();

        endpoints.MapPost("/api/v1/users/{id:guid}/wishlist/{itemId:guid}/reserve", async (
            Guid id,
            Guid itemId,
            [FromBody] ReserveWishlistItemRequest? request,
            ClaimsPrincipal principal,
            IWishlistService wishlistService,
            CancellationToken ct) =>
        {
            if (!ProfileAndUsersEndpoints.TryGetUserId(principal, out var requesterId))
            {
                return Results.Unauthorized();
            }

            var (succeeded, statusCode, message, result) = await wishlistService.SetReserveAsync(
                requesterId,
                id,
                itemId,
                request?.Reserve,
                request?.TargetDate,
                ct);

            return succeeded
                ? Results.Ok(result)
                : Results.Json(new { success = false, message }, statusCode: statusCode);
        }).WithTags("Wishlist").RequireAuthorization();

        endpoints.MapPost("/api/v1/users/{id:guid}/wishlist/{itemId:guid}/favorite", async (
            Guid id,
            Guid itemId,
            [FromBody] FavoriteWishlistItemRequest? request,
            ClaimsPrincipal principal,
            IWishlistService wishlistService,
            CancellationToken ct) =>
        {
            if (!ProfileAndUsersEndpoints.TryGetUserId(principal, out var requesterId))
            {
                return Results.Unauthorized();
            }

            var (succeeded, statusCode, message, result) = await wishlistService.SetFavoriteAsync(
                requesterId,
                id,
                itemId,
                request?.Fav,
                ct);

            return succeeded
                ? Results.Ok(result)
                : Results.Json(new { success = false, message }, statusCode: statusCode);
        }).WithTags("Wishlist").RequireAuthorization();

        endpoints.MapGet("/api/v1/profile/reserved", async (
            ClaimsPrincipal principal,
            IWishlistService wishlistService,
            CancellationToken ct) =>
        {
            if (!ProfileAndUsersEndpoints.TryGetUserId(principal, out var requesterId))
            {
                return Results.Unauthorized();
            }

            var items = await wishlistService.GetReservedByMeAsync(requesterId, ct);
            return Results.Ok(items);
        }).WithTags("Profile").RequireAuthorization();

        return endpoints;
    }
}
