using Chikado.Api.Endpoints;
using Chikado.Domain.Enums;
using Chikado.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;

namespace Chikado.Api.Auth;

public sealed class AdminRoleRequirement : IAuthorizationRequirement
{
    public const string PolicyName = "AdminOnly";
}

/// <summary>
/// Verifies current Admin role against PostgreSQL so newly promoted admins work without waiting for JWT expiry.
/// </summary>
public sealed class AdminRoleHandler(ChikadoDbContext dbContext) : AuthorizationHandler<AdminRoleRequirement>
{
    protected override async Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        AdminRoleRequirement requirement)
    {
        if (!ProfileAndUsersEndpoints.TryGetUserId(context.User, out var userId))
        {
            return;
        }

        var isAdmin = await dbContext.Users
            .AsNoTracking()
            .AnyAsync(u => u.Id == userId && u.Role == UserRole.Admin);

        if (isAdmin)
        {
            context.Succeed(requirement);
        }
    }
}
