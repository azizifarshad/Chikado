using System.Security.Claims;
using Chikado.Application.Notifications.Contracts;
using Chikado.Application.Notifications.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace Chikado.Api.Endpoints;

public static class PushEndpoints
{
    public static IEndpointRouteBuilder MapPushEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/v1/push").WithTags("Push");

        group.MapGet("/vapid-public-key", (IWebPushService webPushService) =>
            Results.Ok(new
            {
                enabled = webPushService.IsConfigured,
                publicKey = webPushService.IsConfigured ? webPushService.PublicKey : string.Empty
            }));

        group.MapPost("/subscribe", async (
            [FromBody] UpsertPushSubscriptionRequest request,
            HttpContext httpContext,
            ClaimsPrincipal principal,
            IWebPushService webPushService,
            CancellationToken ct) =>
        {
            if (!ProfileAndUsersEndpoints.TryGetUserId(principal, out var userId))
            {
                return Results.Unauthorized();
            }

            if (string.IsNullOrWhiteSpace(request.Endpoint)
                || !Uri.TryCreate(request.Endpoint.Trim(), UriKind.Absolute, out var uri)
                || uri.Scheme != Uri.UriSchemeHttps
                || request.Keys is null
                || string.IsNullOrWhiteSpace(request.Keys.P256dh)
                || string.IsNullOrWhiteSpace(request.Keys.Auth))
            {
                return Results.BadRequest(new { success = false, message = "اطلاعات اشتراک اعلان نامعتبر است." });
            }

            var ua = request.UserAgent ?? httpContext.Request.Headers.UserAgent.ToString();
            var normalizedReq = request with { UserAgent = ua.Length > 500 ? ua[..500] : ua };

            await webPushService.UpsertSubscriptionAsync(userId, normalizedReq, ct);
            return Results.Ok(new { success = true });
        }).RequireAuthorization();

        group.MapPost("/unsubscribe", async (
            [FromBody] UnsubscribePushRequest request,
            ClaimsPrincipal principal,
            IWebPushService webPushService,
            CancellationToken ct) =>
        {
            if (!ProfileAndUsersEndpoints.TryGetUserId(principal, out var userId))
            {
                return Results.Unauthorized();
            }

            if (!string.IsNullOrWhiteSpace(request.Endpoint))
            {
                await webPushService.RemoveSubscriptionAsync(userId, request.Endpoint, ct);
            }

            return Results.Ok(new { success = true });
        }).RequireAuthorization();

        return endpoints;
    }
}
