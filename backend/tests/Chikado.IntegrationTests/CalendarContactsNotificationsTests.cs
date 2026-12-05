using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Chikado.Application.Calendar.Contracts;
using Chikado.Application.Contacts.Contracts;
using Chikado.Domain.Entities;
using Chikado.Domain.Enums;
using Chikado.Infrastructure.Auth;
using Chikado.Infrastructure.Jobs;
using Chikado.Infrastructure.Persistence;
using DotNet.Testcontainers.Builders;
using DotNet.Testcontainers.Containers;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Testcontainers.PostgreSql;
using Xunit;

namespace Chikado.IntegrationTests;

public sealed class CalendarContactsNotificationsTests : IAsyncLifetime
{
    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder("postgres:17-alpine")
        .WithDatabase("chikado_ccn_test")
        .WithUsername("chikado")
        .WithPassword("chikado_test_pw")
        .Build();

    private readonly IContainer _redis = new ContainerBuilder("redis:7-alpine")
        .WithPortBinding(6379, true)
        .WithWaitStrategy(Wait.ForUnixContainer().UntilInternalTcpPortIsAvailable(6379))
        .Build();

    private WebApplicationFactory<Program> _factory = null!;
    private Guid _userAId;
    private Guid _userBId;

    public async Task InitializeAsync()
    {
        await Task.WhenAll(_postgres.StartAsync(), _redis.StartAsync());
        var redisConnection = $"{_redis.Hostname}:{_redis.GetMappedPublicPort(6379)}";

        _factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Testing");
            builder.UseSetting("ConnectionStrings:Postgres", _postgres.GetConnectionString());
            builder.UseSetting("ConnectionStrings:Redis", redisConnection);
            builder.UseSetting("Jwt:Issuer", "Chikado.Api");
            builder.UseSetting("Jwt:Audience", "Chikado.Web");
            builder.UseSetting("Jwt:SigningKey", "integration_test_signing_key_32_characters_min");
        });

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ChikadoDbContext>();
        await db.Database.MigrateAsync();

        var userA = new User
        {
            Username = "ccn_a",
            PhoneNumber = "+989126660001",
            Name = "User A",
            PasswordHash = PasswordHashHelper.Hash("Pass123!"),
            BirthDate = new DateOnly(1998, 5, 10),
            IsPhoneVerified = true,
            Role = UserRole.User
        };
        var userB = new User
        {
            Username = "ccn_b",
            PhoneNumber = "+989126660002",
            Name = "Friend B",
            PasswordHash = PasswordHashHelper.Hash("Pass123!"),
            BirthDate = new DateOnly(1999, 11, 26),
            IsPhoneVerified = true,
            Role = UserRole.User
        };
        var admin = new User
        {
            Username = "ccn_admin",
            PhoneNumber = "+989126660003",
            Name = "Admin",
            PasswordHash = PasswordHashHelper.Hash("Pass123!"),
            BirthDate = new DateOnly(1990, 1, 1),
            IsPhoneVerified = true,
            Role = UserRole.Admin
        };

        db.Users.AddRange(userA, userB, admin);
        await db.SaveChangesAsync();

        db.UserFollows.AddRange(
            new UserFollow { FollowerId = userA.Id, FolloweeId = userB.Id, Status = FollowStatus.Accepted },
            new UserFollow { FollowerId = userB.Id, FolloweeId = userA.Id, Status = FollowStatus.Accepted });
        await db.SaveChangesAsync();

        _userAId = userA.Id;
        _userBId = userB.Id;
    }

    public async Task DisposeAsync()
    {
        await _factory.DisposeAsync();
        await Task.WhenAll(_postgres.DisposeAsync().AsTask(), _redis.DisposeAsync().AsTask());
    }

    [Fact]
    public async Task MutualFollowBirthdays_AdminRoleGuard_Contacts_AndBirthdayJob_Work()
    {
        using var clientA = _factory.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = true });
        using var adminClient = _factory.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = true });

        await clientA.PostAsJsonAsync("/api/v1/auth/login", new { identifier = "ccn_a", password = "Pass123!" });
        await adminClient.PostAsJsonAsync("/api/v1/auth/login", new { identifier = "ccn_admin", password = "Pass123!" });

        // 1. Mutual follow birthday appears in calendar
        var eventsRes = await clientA.GetAsync("/api/v1/calendar/events");
        Assert.Equal(HttpStatusCode.OK, eventsRes.StatusCode);
        var eventsJson = await eventsRes.Content.ReadAsStringAsync();
        Assert.Contains("تولد Friend B", eventsJson);

        // 2. Non-admin rejected from admin calendar endpoint (403)
        var nonAdminRes = await clientA.PostAsJsonAsync("/api/v1/admin/calendar/events",
            new UpsertCalendarEventRequest("Admin Event", null, "⭐", null, 1, 2, "yearly"));
        Assert.Equal(HttpStatusCode.Forbidden, nonAdminRes.StatusCode);

        // 3. Admin creates admin event (201)
        var adminRes = await adminClient.PostAsJsonAsync("/api/v1/admin/calendar/events",
            new UpsertCalendarEventRequest("Admin Event", null, "⭐", null, 1, 2, "yearly"));
        Assert.Equal(HttpStatusCode.Created, adminRes.StatusCode);

        // 4. Contacts CRUD
        var addContactRes = await clientA.PostAsJsonAsync("/api/v1/contacts", new CreateContactRequest(_userBId));
        Assert.Equal(HttpStatusCode.Created, addContactRes.StatusCode);

        // 5. BirthdayReminderJob creates 10/7/1-day reminder notifications idempotently in Tehran windows
        using (var scope = _factory.Services.CreateScope())
        {
            var job = scope.ServiceProvider.GetRequiredService<BirthdayReminderJob>();
            // Friend B's birthday is Nov 26; 10 days before (Nov 16) at 21:10 Tehran (17:40 UTC) ensures all window slots for that day are eligible
            var tenDaysBeforeAfterWindowsUtc = new DateTimeOffset(2026, 11, 16, 17, 40, 0, TimeSpan.Zero);
            await job.ExecuteAsync(tenDaysBeforeAfterWindowsUtc);
            await job.ExecuteAsync(tenDaysBeforeAfterWindowsUtc);
        }

        var notifRes = await clientA.GetAsync("/api/v1/notifications");
        Assert.Equal(HttpStatusCode.OK, notifRes.StatusCode);
        var notifs = JsonDocument.Parse(await notifRes.Content.ReadAsStringAsync()).RootElement;
        Assert.Equal(1, notifs.GetArrayLength());

        // 6. Global user search matches ONLY exact username (no prefix/substring or display name)
        var partialSearch = JsonDocument.Parse(await (await clientA.GetAsync("/api/v1/users/search?q=ccn")).Content.ReadAsStringAsync()).RootElement;
        Assert.Equal(0, partialSearch.GetArrayLength());

        var nameSearch = JsonDocument.Parse(await (await clientA.GetAsync("/api/v1/users/search?q=Friend%20B")).Content.ReadAsStringAsync()).RootElement;
        Assert.Equal(0, nameSearch.GetArrayLength());

        var exactSearch = JsonDocument.Parse(await (await clientA.GetAsync("/api/v1/users/search?q=@CCN_B")).Content.ReadAsStringAsync()).RootElement;
        Assert.Equal(1, exactSearch.GetArrayLength());
        Assert.Equal("ccn_b", exactSearch[0].GetProperty("username").GetString());
    }
}
