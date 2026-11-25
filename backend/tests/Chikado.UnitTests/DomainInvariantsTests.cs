using Chikado.Domain.Entities;
using Chikado.Domain.Enums;
using Xunit;

namespace Chikado.UnitTests;

public sealed class DomainInvariantsTests
{
    [Fact]
    public void User_DefaultsToUserRoleAndGeneratesVersion7Id()
    {
        var user = new User
        {
            Username = "sadra",
            PhoneNumber = "+989120000000",
            Name = "Sadra",
            PasswordHash = "hash",
            BirthDate = new DateOnly(1998, 5, 10)
        };

        Assert.NotEqual(Guid.Empty, user.Id);
        Assert.Equal(7, user.Id.Version);
        Assert.Equal(UserRole.User, user.Role);
        Assert.False(user.IsPhoneVerified);
    }

    [Fact]
    public void RefreshToken_IsActive_RespectsRevocationAndExpiration()
    {
        var now = DateTimeOffset.UtcNow;
        var active = new RefreshToken
        {
            UserId = Guid.NewGuid(),
            TokenHash = "hash-1",
            ExpiresAt = now.AddDays(7)
        };
        var expired = new RefreshToken
        {
            UserId = Guid.NewGuid(),
            TokenHash = "hash-2",
            ExpiresAt = now.AddMinutes(-1)
        };
        var revoked = new RefreshToken
        {
            UserId = Guid.NewGuid(),
            TokenHash = "hash-3",
            ExpiresAt = now.AddDays(7),
            RevokedAt = now.AddMinutes(-1)
        };

        Assert.True(active.IsActive(now));
        Assert.False(expired.IsActive(now));
        Assert.False(revoked.IsActive(now));
    }
}
