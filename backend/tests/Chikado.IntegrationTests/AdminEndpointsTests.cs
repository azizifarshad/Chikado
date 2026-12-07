using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Chikado.Application.Admin.Contracts;
using Chikado.Domain.Entities;
using Chikado.Domain.Enums;
using Chikado.Infrastructure.Auth;
using Chikado.Infrastructure.Persistence;
using Chikado.Infrastructure.Persistence.Seed;
using DotNet.Testcontainers.Builders;
using DotNet.Testcontainers.Containers;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Testcontainers.PostgreSql;
using Xunit;

namespace Chikado.IntegrationTests;

public sealed class AdminEndpointsTests : IAsyncLifetime
{
    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder("postgres:17-alpine")
        .WithDatabase("chikado_admin_test")
        .WithUsername("chikado")
        .WithPassword("chikado_test_pw")
        .Build();

    private readonly IContainer _redis = new ContainerBuilder("redis:7-alpine")
        .WithPortBinding(6379, true)
        .WithWaitStrategy(Wait.ForUnixContainer().UntilInternalTcpPortIsAvailable(6379))
        .Build();

    private WebApplicationFactory<Program> _factory = null!;
    private Guid _targetUserId;
    private Guid _contactUserId;
    private Guid _followerUserId;
    private Guid _followingUserId;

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

        var fishiaz = new User
        {
            Username = "fishiaz",
            PhoneNumber = "+989199857900",
            Name = "Site Admin",
            PasswordHash = PasswordHashHelper.Hash("Pass123!"),
            BirthDate = new DateOnly(1995, 3, 21),
            IsPhoneVerified = true,
            Role = UserRole.User
        };

        var mahtab = new User
        {
            Username = "mahtab",
            PhoneNumber = "+989129384246",
            Name = "مهتاب",
            PasswordHash = PasswordHashHelper.Hash("Pass123!"),
            BirthDate = new DateOnly(1996, 4, 15),
            IsPhoneVerified = true,
            Role = UserRole.User
        };

        var targetUser = new User
        {
            Username = "ali_user",
            PhoneNumber = "+989121112233",
            Name = "Ali",
            PasswordHash = PasswordHashHelper.Hash("Pass123!"),
            BirthDate = new DateOnly(1998, 5, 10),
            IsPhoneVerified = true,
            Role = UserRole.User
        };

        var contactUser = new User
        {
            Username = "sara_c",
            PhoneNumber = "+989121114455",
            Name = "Sara",
            PasswordHash = PasswordHashHelper.Hash("Pass123!"),
            BirthDate = new DateOnly(1999, 6, 15),
            IsPhoneVerified = true,
            Role = UserRole.User
        };

        var followerUser = new User
        {
            Username = "reza_f",
            PhoneNumber = "+989121116677",
            Name = "Reza",
            PasswordHash = PasswordHashHelper.Hash("Pass123!"),
            BirthDate = new DateOnly(1997, 8, 20),
            IsPhoneVerified = true,
            Role = UserRole.User
        };

        var followingUser = new User
        {
            Username = "mina_g",
            PhoneNumber = "+989121118899",
            Name = "Mina",
            PasswordHash = PasswordHashHelper.Hash("Pass123!"),
            BirthDate = new DateOnly(2000, 1, 5),
            IsPhoneVerified = true,
            Role = UserRole.User
        };

        var pendingUser = new User
        {
            Username = "pending_u",
            PhoneNumber = "+989121119900",
            Name = "Pending",
            PasswordHash = PasswordHashHelper.Hash("Pass123!"),
            BirthDate = new DateOnly(1996, 2, 12),
            IsPhoneVerified = true,
            Role = UserRole.User
        };

        db.Users.AddRange(fishiaz, mahtab, targetUser, contactUser, followerUser, followingUser, pendingUser);
        await db.SaveChangesAsync();

        await SystemAdminSeeder.SeedAsync(db);

        db.Contacts.Add(new Contact
        {
            OwnerId = targetUser.Id,
            TargetUserId = contactUser.Id,
            DisplayName = "Sara Nickname"
        });

        db.UserFollows.AddRange(
            new UserFollow { FollowerId = followerUser.Id, FolloweeId = targetUser.Id, Status = FollowStatus.Accepted },
            new UserFollow { FollowerId = targetUser.Id, FolloweeId = followingUser.Id, Status = FollowStatus.Accepted },
            new UserFollow { FollowerId = pendingUser.Id, FolloweeId = targetUser.Id, Status = FollowStatus.Pending },
            new UserFollow { FollowerId = targetUser.Id, FolloweeId = pendingUser.Id, Status = FollowStatus.Pending });

        await db.SaveChangesAsync();

        _targetUserId = targetUser.Id;
        _contactUserId = contactUser.Id;
        _followerUserId = followerUser.Id;
        _followingUserId = followingUser.Id;
    }

    public async Task DisposeAsync()
    {
        await _factory.DisposeAsync();
        await Task.WhenAll(_postgres.DisposeAsync().AsTask(), _redis.DisposeAsync().AsTask());
    }

    [Fact]
    public async Task AdminEndpoints_EnforceRole_AndReturnUsersAndRelations()
    {
        using var anonymousClient = _factory.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = true });
        using var regularClient = _factory.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = true });
        using var adminClient = _factory.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = true });

        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymousClient.GetAsync("/api/v1/admin/users")).StatusCode);

        await regularClient.PostAsJsonAsync("/api/v1/auth/login", new { identifier = "ali_user", password = "Pass123!" });
        await adminClient.PostAsJsonAsync("/api/v1/auth/login", new { identifier = "fishiaz", password = "Pass123!" });

        Assert.Equal(HttpStatusCode.Forbidden, (await regularClient.GetAsync("/api/v1/admin/users")).StatusCode);
        Assert.Equal(
            HttpStatusCode.Forbidden,
            (await regularClient.GetAsync($"/api/v1/admin/users/{_targetUserId}/relations")).StatusCode);

        var usersRes = await adminClient.GetAsync("/api/v1/admin/users");
        Assert.Equal(HttpStatusCode.OK, usersRes.StatusCode);

        var users = await usersRes.Content.ReadFromJsonAsync<List<AdminUserSummaryDto>>();
        Assert.NotNull(users);

        var ali = Assert.Single(users, u => u.Id == _targetUserId);
        Assert.Equal("ali_user", ali.Username);
        Assert.Equal("Ali", ali.Name);
        Assert.Equal("+989121112233", ali.PhoneNumber);
        Assert.Equal(new DateOnly(1998, 5, 10), ali.BirthDate);
        Assert.Equal(1, ali.ContactsCount);
        Assert.Equal(1, ali.FollowersCount);
        Assert.Equal(1, ali.FollowingCount);

        var admin = Assert.Single(users, u => u.Username == "fishiaz");
        Assert.Equal("Admin", admin.Role);

        var secondAdmin = Assert.Single(users, u => u.Username == "mahtab");
        Assert.Equal("Admin", secondAdmin.Role);

        var relRes = await adminClient.GetAsync($"/api/v1/admin/users/{_targetUserId}/relations");
        Assert.Equal(HttpStatusCode.OK, relRes.StatusCode);

        var relations = await relRes.Content.ReadFromJsonAsync<AdminUserRelationsDto>();
        Assert.NotNull(relations);
        Assert.Single(relations.Contacts);
        Assert.Equal(_contactUserId, relations.Contacts[0].UserId);
        Assert.Equal("Sara Nickname", relations.Contacts[0].SavedName);
        Assert.Equal("Sara", relations.Contacts[0].Name);

        Assert.Single(relations.Followers);
        Assert.Equal(_followerUserId, relations.Followers[0].UserId);

        Assert.Single(relations.Following);
        Assert.Equal(_followingUserId, relations.Following[0].UserId);

        var missingRes = await adminClient.GetAsync($"/api/v1/admin/users/{Guid.NewGuid()}/relations");
        Assert.Equal(HttpStatusCode.NotFound, missingRes.StatusCode);
    }
}
