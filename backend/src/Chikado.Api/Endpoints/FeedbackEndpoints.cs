using System.Security.Claims;
using Chikado.Api.Auth;
using Chikado.Application.Feedback.Contracts;
using Chikado.Application.Feedback.Interfaces;
using Chikado.Application.Storage;
using Microsoft.AspNetCore.Mvc;

namespace Chikado.Api.Endpoints;

public static class FeedbackEndpoints
{
    public static IEndpointRouteBuilder MapFeedbackEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/v1/feedback")
            .WithTags("Feedback")
            .RequireAuthorization();

        group.MapGet("/", async (
            ClaimsPrincipal principal,
            IFeedbackService feedbackService,
            CancellationToken ct) =>
        {
            if (!ProfileAndUsersEndpoints.TryGetUserId(principal, out var requesterId))
            {
                return Results.Unauthorized();
            }

            var items = await feedbackService.GetFeedbacksAsync(requesterId, includeAllForAdmin: true, ct);
            return Results.Ok(items);
        });

        group.MapPost("/upload-image", async (
            IFormFile file,
            IFileStorageService fileStorageService,
            CancellationToken ct) =>
        {
            try
            {
                await using var stream = file.OpenReadStream();
                var stored = await fileStorageService.SaveImageAsync(stream, file.FileName, file.ContentType, "feedback", ct);
                return Results.Ok(new { url = stored.RelativeUrl });
            }
            catch (ArgumentException ex)
            {
                return Results.BadRequest(new { success = false, message = ex.Message });
            }
        }).DisableAntiforgery();

        group.MapPost("/", async (
            [FromBody] CreateFeedbackRequest request,
            ClaimsPrincipal principal,
            IFeedbackService feedbackService,
            CancellationToken ct) =>
        {
            if (!ProfileAndUsersEndpoints.TryGetUserId(principal, out var requesterId))
            {
                return Results.Unauthorized();
            }

            var (succeeded, statusCode, message, result) = await feedbackService.CreateFeedbackAsync(requesterId, request, ct);
            if (!succeeded)
            {
                return Results.Json(new { success = false, message }, statusCode: statusCode);
            }

            return Results.Created($"/api/v1/feedback/{result!.Id}", result);
        });

        group.MapPost("/{id:guid}/replies", async (
            Guid id,
            [FromBody] CreateFeedbackReplyRequest request,
            ClaimsPrincipal principal,
            IFeedbackService feedbackService,
            CancellationToken ct) =>
        {
            if (!ProfileAndUsersEndpoints.TryGetUserId(principal, out var actingAdminId))
            {
                return Results.Unauthorized();
            }

            var (succeeded, statusCode, message, result) = await feedbackService.AddReplyAsync(actingAdminId, id, request, ct);
            return succeeded
                ? Results.Ok(result)
                : Results.Json(new { success = false, message }, statusCode: statusCode);
        }).RequireAuthorization(AdminRoleRequirement.PolicyName);

        group.MapDelete("/{id:guid}", async (
            Guid id,
            IFeedbackService feedbackService,
            CancellationToken ct) =>
        {
            var (succeeded, statusCode, message) = await feedbackService.DeleteFeedbackAsync(id, ct);
            return succeeded
                ? Results.Ok(new { success = true, message })
                : Results.Json(new { success = false, message }, statusCode: statusCode);
        }).RequireAuthorization(AdminRoleRequirement.PolicyName);

        var adminGroup = endpoints.MapGroup("/api/v1/admin/feedback")
            .WithTags("Admin")
            .RequireAuthorization(AdminRoleRequirement.PolicyName);

        adminGroup.MapGet("/", async (
            ClaimsPrincipal principal,
            IFeedbackService feedbackService,
            CancellationToken ct) =>
        {
            if (!ProfileAndUsersEndpoints.TryGetUserId(principal, out var requesterId))
            {
                return Results.Unauthorized();
            }

            var items = await feedbackService.GetFeedbacksAsync(requesterId, includeAllForAdmin: true, ct);
            return Results.Ok(items);
        });

        adminGroup.MapPost("/{id:guid}/replies", async (
            Guid id,
            [FromBody] CreateFeedbackReplyRequest request,
            ClaimsPrincipal principal,
            IFeedbackService feedbackService,
            CancellationToken ct) =>
        {
            if (!ProfileAndUsersEndpoints.TryGetUserId(principal, out var actingAdminId))
            {
                return Results.Unauthorized();
            }

            var (succeeded, statusCode, message, result) = await feedbackService.AddReplyAsync(actingAdminId, id, request, ct);
            return succeeded
                ? Results.Ok(result)
                : Results.Json(new { success = false, message }, statusCode: statusCode);
        });

        adminGroup.MapDelete("/{id:guid}", async (
            Guid id,
            IFeedbackService feedbackService,
            CancellationToken ct) =>
        {
            var (succeeded, statusCode, message) = await feedbackService.DeleteFeedbackAsync(id, ct);
            return succeeded
                ? Results.Ok(new { success = true, message })
                : Results.Json(new { success = false, message }, statusCode: statusCode);
        });

        return endpoints;
    }
}
