using System.Security.Claims;
using System.Text.Json;
using Chikado.Infrastructure.Realtime;

namespace Chikado.Api.Endpoints;

public static class RealtimeEndpoints
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private static readonly TimeSpan HeartbeatInterval = TimeSpan.FromSeconds(20);

    public static IEndpointRouteBuilder MapRealtimeEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/api/v1/realtime/events", async Task (
            ClaimsPrincipal principal,
            SseRealtimeNotifier notifier,
            HttpContext httpContext,
            CancellationToken ct) =>
        {
            if (!ProfileAndUsersEndpoints.TryGetUserId(principal, out var userId))
            {
                httpContext.Response.StatusCode = StatusCodes.Status401Unauthorized;
                return;
            }

            httpContext.Response.StatusCode = StatusCodes.Status200OK;
            httpContext.Response.Headers.ContentType = "text/event-stream; charset=utf-8";
            httpContext.Response.Headers.CacheControl = "no-cache, no-store, no-transform";
            httpContext.Response.Headers["X-Accel-Buffering"] = "no";

            var (connectionId, reader) = notifier.Subscribe(userId);
            try
            {
                await httpContext.Response.WriteAsync("event: connected\ndata: {\"ok\":true}\n\n", ct);
                await httpContext.Response.Body.FlushAsync(ct);

                while (!ct.IsCancellationRequested)
                {
                    using var heartbeatCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
                    heartbeatCts.CancelAfter(HeartbeatInterval);

                    bool hasItem;
                    try
                    {
                        hasItem = await reader.WaitToReadAsync(heartbeatCts.Token);
                    }
                    catch (OperationCanceledException) when (!ct.IsCancellationRequested)
                    {
                        await httpContext.Response.WriteAsync(": keepalive\n\n", ct);
                        await httpContext.Response.Body.FlushAsync(ct);
                        continue;
                    }

                    if (!hasItem)
                    {
                        break;
                    }

                    while (reader.TryRead(out var evt))
                    {
                        var json = JsonSerializer.Serialize(evt, JsonOptions);
                        await httpContext.Response.WriteAsync($"event: {evt.Type}\ndata: {json}\n\n", ct);
                    }
                    await httpContext.Response.Body.FlushAsync(ct);
                }
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                // Client disconnected normally.
            }
            finally
            {
                notifier.Unsubscribe(userId, connectionId);
            }
        }).WithTags("Realtime").RequireAuthorization();

        return endpoints;
    }
}
