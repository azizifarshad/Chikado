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

    [Fact]
    public void RefreshToken_IsWithinRotationGrace_AllowsShortWindowOnlyForRotatedTokens()
    {
        var now = DateTimeOffset.UtcNow;
        var grace = TimeSpan.FromSeconds(15);

        var justRotated = new RefreshToken
        {
            UserId = Guid.NewGuid(),
            TokenHash = "hash-r1",
            ExpiresAt = now.AddDays(30),
            RevokedAt = now.AddSeconds(-5),
            ReplacedAt = now.AddSeconds(-5)
        };

        var staleRotated = new RefreshToken
        {
            UserId = Guid.NewGuid(),
            TokenHash = "hash-r2",
            ExpiresAt = now.AddDays(30),
            RevokedAt = now.AddSeconds(-20),
            ReplacedAt = now.AddSeconds(-20)
        };

        var loggedOut = new RefreshToken
        {
            UserId = Guid.NewGuid(),
            TokenHash = "hash-r3",
            ExpiresAt = now.AddDays(30),
            RevokedAt = now.AddSeconds(-2),
            ReplacedAt = null
        };

        Assert.False(justRotated.IsActive(now));
        Assert.True(justRotated.IsWithinRotationGrace(now, grace));
        Assert.False(staleRotated.IsWithinRotationGrace(now, grace));
        Assert.False(loggedOut.IsWithinRotationGrace(now, grace));
    }

    [Fact]
    public void GiftReservation_DefaultsToActiveAndSupportsExpiredFollowUpTracking()
    {
        var reservation = new GiftReservation
        {
            WishlistItemId = Guid.NewGuid(),
            OwnerId = Guid.NewGuid(),
            ReserverId = Guid.NewGuid(),
            TargetDate = new DateOnly(2027, 3, 21)
        };

        Assert.NotEqual(Guid.Empty, reservation.Id);
        Assert.Equal(ReservationStatus.Active, reservation.Status);
        Assert.Null(reservation.FollowUpSentAt);
        Assert.Null(reservation.ReserverConfirmedPurchase);
        Assert.Null(reservation.OwnerConfirmedReceipt);

        reservation.Status = ReservationStatus.Expired;
        Assert.Equal(ReservationStatus.Expired, reservation.Status);
    }

    [Fact]
    public void Wishlist_DefaultsToPrivateFollowersVisibility()
    {
        var wishlist = new Wishlist
        {
            OwnerId = Guid.NewGuid(),
            Title = "لیست کادو من"
        };

        Assert.Equal(WishlistVisibility.Followers, wishlist.Visibility);
        Assert.False(wishlist.IsPublic);
    }
}
