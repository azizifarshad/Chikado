using Chikado.Application.Admin;
using Chikado.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Chikado.Infrastructure.Persistence.Seed;

public static class SystemAdminSeeder
{
    public static async Task SeedAsync(ChikadoDbContext dbContext, CancellationToken cancellationToken = default)
    {
        var candidates = await dbContext.Users
            .Where(u => u.Role != UserRole.Admin
                && (u.Username.ToLower() == AdminIdentity.AdminUsername
                    || u.PhoneNumber == AdminIdentity.AdminPhoneNumber))
            .ToListAsync(cancellationToken);

        if (candidates.Count == 0)
        {
            return;
        }

        var now = DateTimeOffset.UtcNow;
        foreach (var user in candidates)
        {
            user.Role = UserRole.Admin;
            user.UpdatedAt = now;
        }

        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
