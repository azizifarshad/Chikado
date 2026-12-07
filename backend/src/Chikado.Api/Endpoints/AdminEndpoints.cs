using System.Security.Claims;
using Chikado.Api.Auth;
using Chikado.Application.Admin.Contracts;
using Chikado.Application.Admin.Interfaces;
using Chikado.Application.Auth.Contracts;
using Chikado.Application.Auth.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace Chikado.Api.Endpoints;

public static class AdminEndpoints
{
    public static IEndpointRouteBuilder MapAdminEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPost("/api/v1/admin/auth/login", async (
            [FromBody] LoginWithPasswordRequest request,
            IAuthService authService,
            HttpContext httpContext,
            IHostEnvironment environment,
            CancellationToken ct) =>
        {
            var result = await authService.LoginAdminWithPasswordAsync(request, ct);
            if (result.Succeeded && result.Tokens is not null)
            {
                AuthEndpoints.SetAuthCookies(httpContext, result.Tokens, environment);
            }
            return AuthEndpoints.ToActionResult(result);
        }).WithTags("Admin");

        var adminGroup = endpoints.MapGroup("/api/v1/admin")
            .WithTags("Admin")
            .RequireAuthorization(AdminRoleRequirement.PolicyName);

        adminGroup.MapGet("/users", async (
            IAdminService adminService,
            CancellationToken ct) =>
        {
            var users = await adminService.GetUsersAsync(ct);
            return Results.Ok(users);
        });

        adminGroup.MapGet("/users/{id:guid}/relations", async (
            Guid id,
            IAdminService adminService,
            CancellationToken ct) =>
        {
            var relations = await adminService.GetUserRelationsAsync(id, ct);
            return relations is null
                ? Results.NotFound(new { success = false, message = "کاربر مورد نظر یافت نشد." })
                : Results.Ok(relations);
        });

        adminGroup.MapPatch("/users/{id:guid}", async (
            Guid id,
            [FromBody] AdminUpdateUserRequest request,
            ClaimsPrincipal principal,
            IAdminService adminService,
            CancellationToken ct) =>
        {
            if (!ProfileAndUsersEndpoints.TryGetUserId(principal, out var actingAdminId))
            {
                return Results.Unauthorized();
            }

            var (succeeded, statusCode, message, updated) =
                await adminService.UpdateUserAsync(actingAdminId, id, request, ct);
            return succeeded
                ? Results.Ok(updated)
                : Results.Json(new { success = false, message }, statusCode: statusCode);
        });

        adminGroup.MapDelete("/users/{id:guid}", async (
            Guid id,
            ClaimsPrincipal principal,
            IAdminService adminService,
            CancellationToken ct) =>
        {
            if (!ProfileAndUsersEndpoints.TryGetUserId(principal, out var actingAdminId))
            {
                return Results.Unauthorized();
            }

            var (succeeded, statusCode, message) = await adminService.DeleteUserAsync(actingAdminId, id, ct);
            return succeeded
                ? Results.Ok(new { success = true, message })
                : Results.Json(new { success = false, message }, statusCode: statusCode);
        });

        return endpoints;
    }
}
