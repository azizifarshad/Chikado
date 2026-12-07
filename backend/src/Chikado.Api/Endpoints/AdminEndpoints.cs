using Chikado.Api.Auth;
using Chikado.Application.Admin.Interfaces;

namespace Chikado.Api.Endpoints;

public static class AdminEndpoints
{
    public static IEndpointRouteBuilder MapAdminEndpoints(this IEndpointRouteBuilder endpoints)
    {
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

        return endpoints;
    }
}
