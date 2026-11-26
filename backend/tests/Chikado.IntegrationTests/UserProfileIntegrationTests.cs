using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Chikado.Application.Auth.Interfaces;
using Chikado.Application.Users.Contracts;
using Chikado.Domain.Entities;
using Chikado.Infrastructure.Auth;
using Chikado.Infrastructure.Persistence;
using DotNet.Testcontainers.Builders;
using DotNet.Testcontainers.Containers;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Testcontainers.PostgreSql;
using Xunit;

namespace Chikado.IntegrationTests;

public sealed class UserProfileIntegrationTests : IAsyncLifetime
{
    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder("postgres:17-alpine")
        .WithDatabase("chikado_profile_test")
        .WithUsername("chikado")
        .WithPassword("chikado_test_pw")
        .Build();

    private readonly IContainer _redis = new ContainerBuilder("redis:7-alpine")
        .WithPortBinding(6379, true)
        .WithWaitStrategy(Wait.ForUnixContainer().UntilInternalTcpPortIsAvailable(6379))
        .Build();

    private readonly string _uploadsDir = Path.Combine(Path.GetTempPath(), $"chikado_uploads_{Guid.NewGuid():N}");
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
            builder.UseSetting("Storage:LocalPath", _uploadsDir);
        });

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ChikadoDbContext>();
        await db.Database.MigrateAsync();

        var userA = new User
        {
            Username = "usera",
            PhoneNumber = "+989120000001",
            Name = "User A",
            PasswordHash = PasswordHashHelper.Hash("Pass123!"),
            BirthDate = new DateOnly(1998, 1, 1),
            IsPhoneVerified = true
        };
        var userB = new User
        {
            Username = "userb",
            PhoneNumber = "+989120000002",
            Name = "User B",
            PasswordHash = PasswordHashHelper.Hash("Pass123!"),
            BirthDate = new DateOnly(1999, 2, 2),
            IsPhoneVerified = true
        };

        db.Users.AddRange(userA, userB);
        await db.SaveChangesAsync();
        _userAId = userA.Id;
        _userBId = userB.Id;
    }

    public async Task DisposeAsync()
    {
        await _factory.DisposeAsync();
        await Task.WhenAll(_postgres.DisposeAsync().AsTask(), _redis.DisposeAsync().AsTask());
        if (Directory.Exists(_uploadsDir))
        {
            Directory.Delete(_uploadsDir, recursive: true);
        }
    }

    [Fact]
    public async Task ProfileEditAvatarUploadAndMutualFollow_WorkEndToEnd()
    {
        using var clientA = _factory.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = true });
        using var clientB = _factory.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = true });

        await clientA.PostAsJsonAsync("/api/v1/auth/login", new { identifier = "usera", password = "Pass123!" });
        await clientB.PostAsJsonAsync("/api/v1/auth/login", new { identifier = "userb", password = "Pass123!" });

        // 1. Update profile
        var patchRes = await clientA.PatchAsJsonAsync("/api/v1/profile", new UpdateProfileRequest("Sadra Updated", "New bio", null));
        Assert.Equal(HttpStatusCode.OK, patchRes.StatusCode);

        // 2. Upload avatar
        var pngBytes = new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0x00, 0x00 };
        using var form = new MultipartFormDataContent();
        var fileContent = new ByteArrayContent(pngBytes);
        fileContent.Headers.ContentType = new MediaTypeHeaderValue("image/png");
        form.Add(fileContent, "file", "avatar.png");

        var avatarRes = await clientA.PostAsync("/api/v1/profile/avatar", form);
        Assert.Equal(HttpStatusCode.OK, avatarRes.StatusCode);

        // 3. Self-follow rejected
        var selfFollowRes = await clientA.PostAsJsonAsync($"/api/v1/users/{_userAId}/follow", new FollowRequest(true));
        Assert.Equal(HttpStatusCode.BadRequest, selfFollowRes.StatusCode);

        // 4. Mutual follow: A follows B (not mutual yet), then B follows A (mutual!)
        var aFollowsB = await clientA.PostAsJsonAsync($"/api/v1/users/{_userBId}/follow", new FollowRequest(true));
        Assert.Equal(HttpStatusCode.OK, aFollowsB.StatusCode);
        var aFollowsBJson = JsonDocument.Parse(await aFollowsB.Content.ReadAsStringAsync());
        Assert.True(aFollowsBJson.RootElement.GetProperty("isFollowing").GetBoolean());
        Assert.False(aFollowsBJson.RootElement.GetProperty("isMutualFollow").GetBoolean());

        var bFollowsA = await clientB.PostAsJsonAsync($"/api/v1/users/{_userAId}/follow", new FollowRequest(true));
        Assert.Equal(HttpStatusCode.OK, bFollowsA.StatusCode);
        var bFollowsAJson = JsonDocument.Parse(await bFollowsA.Content.ReadAsStringAsync());
        Assert.True(bFollowsAJson.RootElement.GetProperty("isFollowing").GetBoolean());
        Assert.True(bFollowsAJson.RootElement.GetProperty("isMutualFollow").GetBoolean());
    }
}
