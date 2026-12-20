using Chikado.Domain.Entities;
using Chikado.Domain.Enums;
using Chikado.Infrastructure.Persistence;
using Chikado.Infrastructure.Persistence.Seed;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Testcontainers.PostgreSql;
using Xunit;

namespace Chikado.IntegrationTests;

public sealed class DatabaseSchemaTests : IAsyncLifetime
{
    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder("postgres:17-alpine")
        .WithDatabase("chikado_test")
        .WithUsername("chikado")
        .WithPassword("chikado_test_pw")
        .Build();

    public async Task InitializeAsync()
    {
        await _postgres.StartAsync();
        await using var db = CreateDbContext();
        await db.Database.MigrateAsync();
        await SystemCalendarSeeder.SeedAsync(db);
    }

    public async Task DisposeAsync()
    {
        await _postgres.DisposeAsync();
    }

    [Fact]
    public async Task SystemCalendarSeeder_IsIdempotent_AndSeedsPermanentEvents()
    {
        await using var db = CreateDbContext();
        var initialCount = await db.CalendarEvents.CountAsync(e => e.Source == CalendarEventSource.System);
        await SystemCalendarSeeder.SeedAsync(db);

        var systemEvents = await db.CalendarEvents
            .Where(e => e.Source == CalendarEventSource.System)
            .ToListAsync();

        Assert.Equal(initialCount, systemEvents.Count);
        Assert.True(systemEvents.Count >= 25);
        Assert.Contains(systemEvents, e => e.JalaliMonth == 1 && e.JalaliDay == 1);
        Assert.Contains(systemEvents, e => e.Title.Contains("روز پزشک"));
        Assert.Contains(systemEvents, e => e.Title.Contains("روز مهندس"));
        Assert.Contains(systemEvents, e => e.Title.Contains("روز مادر"));
        Assert.Contains(systemEvents, e => e.Title.Contains("روز پدر"));
        Assert.Contains(systemEvents, e => e.Title.Contains("ولنتاین"));
        Assert.Contains(systemEvents, e => e.Title.Contains("برنامه‌نویس"));
    }

    [Fact]
    public async Task Users_DuplicateUsernameOrPhoneNumber_ThrowsUniqueViolation()
    {
        await using var db = CreateDbContext();
        db.Users.Add(CreateUser("alice_u", "+989121111111"));
        await db.SaveChangesAsync();

        db.Users.Add(CreateUser("alice_u", "+989122222222"));
        var dupUserEx = await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
        Assert.Equal("23505", Assert.IsType<PostgresException>(dupUserEx.InnerException).SqlState);

        db.ChangeTracker.Clear();
        db.Users.Add(CreateUser("bob_u", "+989121111111"));
        var dupPhoneEx = await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
        Assert.Equal("23505", Assert.IsType<PostgresException>(dupPhoneEx.InnerException).SqlState);
    }

    [Fact]
    public async Task UserFollows_DuplicateFollow_ThrowsUniqueViolation()
    {
        await using var db = CreateDbContext();
        var u1 = CreateUser("follower_1", "+989123333331");
        var u2 = CreateUser("followee_1", "+989123333332");
        db.Users.AddRange(u1, u2);
        await db.SaveChangesAsync();

        db.UserFollows.Add(new UserFollow { FollowerId = u1.Id, FolloweeId = u2.Id });
        await db.SaveChangesAsync();

        await using var db2 = CreateDbContext();
        db2.UserFollows.Add(new UserFollow { FollowerId = u1.Id, FolloweeId = u2.Id });
        var ex = await Assert.ThrowsAsync<DbUpdateException>(() => db2.SaveChangesAsync());
        Assert.Equal("23505", Assert.IsType<PostgresException>(ex.InnerException).SqlState);
    }

    [Fact]
    public async Task GiftReservations_OnlyOneActiveReservationAllowedPerItem()
    {
        await using var db = CreateDbContext();
        var owner = CreateUser("owner_1", "+989124444441");
        var reserver1 = CreateUser("reserver_1", "+989124444442");
        var reserver2 = CreateUser("reserver_2", "+989124444443");
        var wishlist = new Wishlist { OwnerId = owner.Id, Title = "Birthday" };
        var item = new WishlistItem { WishlistId = wishlist.Id, Title = "Headphones", Price = 1000000 };

        db.Users.AddRange(owner, reserver1, reserver2);
        db.Wishlists.Add(wishlist);
        db.WishlistItems.Add(item);
        await db.SaveChangesAsync();

        db.GiftReservations.Add(new GiftReservation
        {
            WishlistItemId = item.Id,
            OwnerId = owner.Id,
            ReserverId = reserver1.Id,
            TargetDate = new DateOnly(2027, 1, 15),
            Status = ReservationStatus.Active
        });
        await db.SaveChangesAsync();

        await using var db2 = CreateDbContext();
        db2.GiftReservations.Add(new GiftReservation
        {
            WishlistItemId = item.Id,
            OwnerId = owner.Id,
            ReserverId = reserver2.Id,
            TargetDate = new DateOnly(2027, 1, 15),
            Status = ReservationStatus.Active
        });
        var ex = await Assert.ThrowsAsync<DbUpdateException>(() => db2.SaveChangesAsync());
        Assert.Equal("23505", Assert.IsType<PostgresException>(ex.InnerException).SqlState);
    }

    [Fact]
    public async Task GiftReservations_OnlyOneActiveReservationAllowedPerOwnerAndReserver()
    {
        await using var db = CreateDbContext();
        var owner = CreateUser("owner_2", "+989124444451");
        var reserver = CreateUser("reserver_single", "+989124444452");
        var wishlist = new Wishlist { OwnerId = owner.Id, Title = "Birthday" };
        var item1 = new WishlistItem { WishlistId = wishlist.Id, Title = "Mug", Price = 200000 };
        var item2 = new WishlistItem { WishlistId = wishlist.Id, Title = "Book", Price = 300000 };

        db.Users.AddRange(owner, reserver);
        db.Wishlists.Add(wishlist);
        db.WishlistItems.AddRange(item1, item2);
        await db.SaveChangesAsync();

        db.GiftReservations.Add(new GiftReservation
        {
            WishlistItemId = item1.Id,
            OwnerId = owner.Id,
            ReserverId = reserver.Id,
            TargetDate = new DateOnly(2027, 1, 20),
            Status = ReservationStatus.Active
        });
        await db.SaveChangesAsync();

        await using var db2 = CreateDbContext();
        db2.GiftReservations.Add(new GiftReservation
        {
            WishlistItemId = item2.Id,
            OwnerId = owner.Id,
            ReserverId = reserver.Id,
            TargetDate = new DateOnly(2027, 1, 20),
            Status = ReservationStatus.Active
        });
        var ex = await Assert.ThrowsAsync<DbUpdateException>(() => db2.SaveChangesAsync());
        var pgEx = Assert.IsType<PostgresException>(ex.InnerException);
        Assert.Equal("23505", pgEx.SqlState);
        Assert.Equal("ix_gift_reservations_owner_id_reserver_id", pgEx.ConstraintName);
    }

    [Fact]
    public async Task Model_HasNoPendingMigrations_AndFeedbackRepliesCascadeOnDelete()
    {
        await using var db = CreateDbContext();
        Assert.False(db.Database.HasPendingModelChanges());

        var author = CreateUser("fb_author", "+989124444461");
        var admin = CreateUser("fb_admin", "+989124444462");
        admin.Role = UserRole.Admin;
        db.Users.AddRange(author, admin);
        await db.SaveChangesAsync();

        var feedback = new Feedback
        {
            UserId = author.Id,
            Message = "پیشنهاد تست",
            ImageUrls = ["/uploads/feedback/sample.png"]
        };
        db.Feedbacks.Add(feedback);
        db.FeedbackReplies.Add(new FeedbackReply
        {
            FeedbackId = feedback.Id,
            AdminUserId = admin.Id,
            Message = "پاسخ تست"
        });
        await db.SaveChangesAsync();

        Assert.Equal(1, await db.Feedbacks.CountAsync(f => f.Id == feedback.Id));
        Assert.Equal(1, await db.FeedbackReplies.CountAsync(r => r.FeedbackId == feedback.Id));

        db.Feedbacks.Remove(feedback);
        await db.SaveChangesAsync();

        Assert.Equal(0, await db.FeedbackReplies.CountAsync(r => r.FeedbackId == feedback.Id));
    }

    private ChikadoDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<ChikadoDbContext>()
            .UseNpgsql(_postgres.GetConnectionString())
            .UseSnakeCaseNamingConvention()
            .Options;
        return new ChikadoDbContext(options);
    }

    private static User CreateUser(string username, string phone) => new()
    {
        Username = username,
        PhoneNumber = phone,
        Name = username,
        PasswordHash = "hashed",
        BirthDate = new DateOnly(1997, 3, 21)
    };
}
