using System.Security.Claims;
using Chikado.Application.Users;
using Chikado.Application.Users.Contracts;
using Chikado.Application.Users.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace Chikado.Api.Endpoints;

public static class ProfileAndUsersEndpoints
{
    public static IEndpointRouteBuilder MapProfileAndUsersEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var profileGroup = endpoints.MapGroup("/api/v1/profile")
            .WithTags("Profile")
            .RequireAuthorization();

        profileGroup.MapGet("/", async (
            ClaimsPrincipal principal,
            IUserProfileService profileService,
            CancellationToken ct) =>
        {
            if (!TryGetUserId(principal, out var userId))
            {
                return Results.Unauthorized();
            }

            var profile = await profileService.GetMyProfileAsync(userId, ct);
            return profile is null ? Results.NotFound() : Results.Ok(profile);
        });

        profileGroup.MapPatch("/", async (
            [FromBody] UpdateProfileRequest request,
            ClaimsPrincipal principal,
            IUserProfileService profileService,
            CancellationToken ct) =>
        {
            if (!TryGetUserId(principal, out var userId))
            {
                return Results.Unauthorized();
            }

            if (!string.IsNullOrWhiteSpace(request.Gender) && !UserGenderMapper.TryParseApiString(request.Gender, out _))
            {
                return Results.BadRequest(new { success = false, message = "مقدار جنسیت انتخاب‌شده معتبر نیست." });
            }

            var (succeeded, statusCode, message, updated) = await profileService.UpdateMyProfileAsync(userId, request, ct);
            return succeeded
                ? Results.Ok(updated)
                : Results.Json(new { success = false, message }, statusCode: statusCode);
        });

        profileGroup.MapPost("/avatar", (
            IFormFile file,
            ClaimsPrincipal principal,
            IUserProfileService profileService,
            CancellationToken ct) =>
            HandleUploadMediaAsync(file, principal, (id, stream, name, contentType, token) =>
                profileService.UpdateAvatarAsync(id, stream, name, contentType, token), ct))
            .DisableAntiforgery();

        profileGroup.MapDelete("/avatar", (
            ClaimsPrincipal principal,
            IUserProfileService profileService,
            CancellationToken ct) =>
            HandleResetMediaAsync(principal, profileService.DeleteAvatarAsync, ct));

        profileGroup.MapPost("/cover", (
            IFormFile file,
            ClaimsPrincipal principal,
            IUserProfileService profileService,
            CancellationToken ct) =>
            HandleUploadMediaAsync(file, principal, (id, stream, name, contentType, token) =>
                profileService.UpdateCoverAsync(id, stream, name, contentType, token), ct))
            .DisableAntiforgery();

        profileGroup.MapDelete("/cover", (
            ClaimsPrincipal principal,
            IUserProfileService profileService,
            CancellationToken ct) =>
            HandleResetMediaAsync(principal, profileService.DeleteCoverAsync, ct));

        profileGroup.MapGet("/follow-requests", async (
            ClaimsPrincipal principal,
            IUserProfileService profileService,
            CancellationToken ct) =>
        {
            if (!TryGetUserId(principal, out var userId))
            {
                return Results.Unauthorized();
            }

            return Results.Ok(await profileService.GetPendingFollowRequestsAsync(userId, ct));
        });

        profileGroup.MapGet("/follow-requests/sent", async (
            ClaimsPrincipal principal,
            IUserProfileService profileService,
            CancellationToken ct) =>
        {
            if (!TryGetUserId(principal, out var userId))
            {
                return Results.Unauthorized();
            }

            return Results.Ok(await profileService.GetSentFollowRequestsAsync(userId, ct));
        });

        profileGroup.MapPost("/follow-requests/{followerId:guid}/accept", async (
            Guid followerId,
            ClaimsPrincipal principal,
            IUserProfileService profileService,
            CancellationToken ct) =>
        {
            if (!TryGetUserId(principal, out var userId))
            {
                return Results.Unauthorized();
            }

            var (succeeded, statusCode, message, result) = await profileService.RespondToFollowRequestAsync(
                userId,
                followerId,
                accept: true,
                ct);

            return succeeded
                ? Results.Ok(result)
                : Results.Json(new { success = false, message }, statusCode: statusCode);
        });

        profileGroup.MapPost("/follow-requests/{followerId:guid}/reject", async (
            Guid followerId,
            ClaimsPrincipal principal,
            IUserProfileService profileService,
            CancellationToken ct) =>
        {
            if (!TryGetUserId(principal, out var userId))
            {
                return Results.Unauthorized();
            }

            var (succeeded, statusCode, message, result) = await profileService.RespondToFollowRequestAsync(
                userId,
                followerId,
                accept: false,
                ct);

            return succeeded
                ? Results.Ok(result)
                : Results.Json(new { success = false, message }, statusCode: statusCode);
        });

        profileGroup.MapDelete("/followers/{followerId:guid}", async (
            Guid followerId,
            ClaimsPrincipal principal,
            IUserProfileService profileService,
            CancellationToken ct) =>
        {
            if (!TryGetUserId(principal, out var userId))
            {
                return Results.Unauthorized();
            }

            var (succeeded, statusCode, message, result) = await profileService.RemoveFollowerAsync(
                userId,
                followerId,
                ct);

            return succeeded
                ? Results.Ok(result)
                : Results.Json(new { success = false, message }, statusCode: statusCode);
        });

        var usersGroup = endpoints.MapGroup("/api/v1/users").WithTags("Users");

        usersGroup.MapGet("/search", async (
            [FromQuery] string? q,
            ClaimsPrincipal principal,
            IUserProfileService profileService,
            CancellationToken ct) =>
        {
            Guid? requesterId = TryGetUserId(principal, out var id) ? id : null;
            var users = await profileService.SearchUsersAsync(q ?? string.Empty, requesterId, ct);
            return Results.Ok(users);
        });

        usersGroup.MapGet("/{id:guid}", async (
            Guid id,
            ClaimsPrincipal principal,
            IUserProfileService profileService,
            CancellationToken ct) =>
        {
            Guid? requesterId = TryGetUserId(principal, out var reqId) ? reqId : null;
            var user = await profileService.GetUserByIdAsync(id, requesterId, ct);
            return user is null ? Results.NotFound() : Results.Ok(user);
        });

        usersGroup.MapGet("/{id:guid}/followers", (
            Guid id,
            ClaimsPrincipal principal,
            IUserProfileService profileService,
            CancellationToken ct) =>
            HandleOwnerFollowListAsync(id, principal, (reqId, token) => profileService.GetFollowersAsync(id, reqId, token), ct));

        usersGroup.MapGet("/{id:guid}/following", (
            Guid id,
            ClaimsPrincipal principal,
            IUserProfileService profileService,
            CancellationToken ct) =>
            HandleOwnerFollowListAsync(id, principal, (reqId, token) => profileService.GetFollowingAsync(id, reqId, token), ct));

        usersGroup.MapPost("/{id:guid}/follow", async (
            Guid id,
            [FromBody] FollowRequest? request,
            ClaimsPrincipal principal,
            IUserProfileService profileService,
            CancellationToken ct) =>
        {
            if (!TryGetUserId(principal, out var requesterId))
            {
                return Results.Unauthorized();
            }

            var (succeeded, statusCode, message, result) = await profileService.SetFollowAsync(
                requesterId,
                id,
                request?.Follow,
                ct);

            if (!succeeded)
            {
                return statusCode switch
                {
                    400 => Results.BadRequest(new { success = false, message }),
                    404 => Results.NotFound(new { success = false, message }),
                    _ => Results.Json(new { success = false, message }, statusCode: statusCode)
                };
            }

            return Results.Ok(result);
        }).RequireAuthorization();

        return endpoints;
    }

    internal static bool TryGetUserId(ClaimsPrincipal principal, out Guid userId)
    {
        var sub = principal.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(sub, out userId);
    }

    private static async Task<IResult> HandleUploadMediaAsync(
        IFormFile file,
        ClaimsPrincipal principal,
        Func<Guid, Stream, string, string, CancellationToken, Task<string?>> updater,
        CancellationToken ct)
    {
        if (!TryGetUserId(principal, out var userId))
        {
            return Results.Unauthorized();
        }

        try
        {
            await using var stream = file.OpenReadStream();
            var url = await updater(userId, stream, file.FileName, file.ContentType, ct);
            return url is null ? Results.NotFound() : Results.Ok(new { url });
        }
        catch (ArgumentException ex)
        {
            return Results.BadRequest(new { success = false, message = ex.Message });
        }
    }

    private static async Task<IResult> HandleResetMediaAsync(
        ClaimsPrincipal principal,
        Func<Guid, CancellationToken, Task<string?>> deleter,
        CancellationToken ct)
    {
        if (!TryGetUserId(principal, out var userId))
        {
            return Results.Unauthorized();
        }

        var url = await deleter(userId, ct);
        return url is null ? Results.NotFound() : Results.Ok(new { url });
    }

    private static async Task<IResult> HandleOwnerFollowListAsync(
        Guid targetUserId,
        ClaimsPrincipal principal,
        Func<Guid, CancellationToken, Task<IReadOnlyList<FollowUserDto>>> loader,
        CancellationToken ct)
    {
        if (!TryGetUserId(principal, out var requesterId))
        {
            return Results.Unauthorized();
        }

        if (requesterId != targetUserId)
        {
            return Results.Json(
                new { success = false, message = "دوست شماست ؟! دوست شما دوست ما نخواهد بود." },
                statusCode: StatusCodes.Status403Forbidden);
        }

        return Results.Ok(await loader(requesterId, ct));
    }
}
