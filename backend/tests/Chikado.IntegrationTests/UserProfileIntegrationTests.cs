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

        // 1. Update profile (including valid username, and reject invalid/duplicate username)
        var invalidUsernameRes = await clientA.PatchAsJsonAsync("/api/v1/profile", new UpdateProfileRequest("Sadra Updated", "New bio", null, Username: "علی رضا"));
        Assert.Equal(HttpStatusCode.BadRequest, invalidUsernameRes.StatusCode);

        var dupUsernameRes = await clientA.PatchAsJsonAsync("/api/v1/profile", new UpdateProfileRequest("Sadra Updated", "New bio", null, Username: "userb"));
        Assert.Equal(HttpStatusCode.Conflict, dupUsernameRes.StatusCode);

        var patchRes = await clientA.PatchAsJsonAsync("/api/v1/profile", new UpdateProfileRequest("Sadra Updated", "New bio", null, Username: "sadra.updated_1"));
        Assert.Equal(HttpStatusCode.OK, patchRes.StatusCode);

        // 2. Upload avatar
        var pngBytes = new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0x00, 0x00 };
        using var form = new MultipartFormDataContent();
        var fileContent = new ByteArrayContent(pngBytes);
        fileContent.Headers.ContentType = new MediaTypeHeaderValue("image/png");
        form.Add(fileContent, "file", "avatar.png");

        var avatarRes = await clientA.PostAsync("/api/v1/profile/avatar", form);
        Assert.Equal(HttpStatusCode.OK, avatarRes.StatusCode);
        var uploadedAvatarUrl = JsonDocument.Parse(await avatarRes.Content.ReadAsStringAsync()).RootElement.GetProperty("url").GetString();
        Assert.StartsWith("/uploads/avatars/", uploadedAvatarUrl);

        // 2b. Upload cover, then delete avatar & cover to revert to defaults
        using var coverForm = new MultipartFormDataContent();
        var coverFileContent = new ByteArrayContent(pngBytes);
        coverFileContent.Headers.ContentType = new MediaTypeHeaderValue("image/png");
        coverForm.Add(coverFileContent, "file", "cover.png");
        var coverRes = await clientA.PostAsync("/api/v1/profile/cover", coverForm);
        Assert.Equal(HttpStatusCode.OK, coverRes.StatusCode);
        Assert.StartsWith("/uploads/covers/", JsonDocument.Parse(await coverRes.Content.ReadAsStringAsync()).RootElement.GetProperty("url").GetString());

        var deleteAvatarRes = await clientA.DeleteAsync("/api/v1/profile/avatar");
        Assert.Equal(HttpStatusCode.OK, deleteAvatarRes.StatusCode);
        var defaultAvatarUrl = JsonDocument.Parse(await deleteAvatarRes.Content.ReadAsStringAsync()).RootElement.GetProperty("url").GetString();
        Assert.Equal("/images/NOT-TO-SAY.webp", defaultAvatarUrl);

        var deleteCoverRes = await clientA.DeleteAsync("/api/v1/profile/cover");
        Assert.Equal(HttpStatusCode.OK, deleteCoverRes.StatusCode);
        var defaultCoverUrl = JsonDocument.Parse(await deleteCoverRes.Content.ReadAsStringAsync()).RootElement.GetProperty("url").GetString();
        Assert.Equal("/images/cover-placeholder.jpg", defaultCoverUrl);

        var profileAfterReset = JsonDocument.Parse(await clientA.GetStringAsync("/api/v1/profile")).RootElement.GetProperty("user");
        Assert.Equal("/images/NOT-TO-SAY.webp", profileAfterReset.GetProperty("avatar").GetString());
        Assert.Equal("/images/cover-placeholder.jpg", profileAfterReset.GetProperty("cover").GetString());

        // 3. Self-follow rejected
        var selfFollowRes = await clientA.PostAsJsonAsync($"/api/v1/users/{_userAId}/follow", new FollowRequest(true));
        Assert.Equal(HttpStatusCode.BadRequest, selfFollowRes.StatusCode);

        // 4. Follow request -> notification -> accept -> mutual follow
        var aRequestsB = await clientA.PostAsJsonAsync($"/api/v1/users/{_userBId}/follow", new FollowRequest(true));
        Assert.Equal(HttpStatusCode.OK, aRequestsB.StatusCode);
        var aRequestsBJson = JsonDocument.Parse(await aRequestsB.Content.ReadAsStringAsync());
        Assert.False(aRequestsBJson.RootElement.GetProperty("isFollowing").GetBoolean());
        Assert.Equal("pending", aRequestsBJson.RootElement.GetProperty("followStatus").GetString());
        Assert.False(aRequestsBJson.RootElement.GetProperty("isMutualFollow").GetBoolean());
        Assert.Equal(0, aRequestsBJson.RootElement.GetProperty("followers").GetInt32());

        // A sees B in sent follow requests and B's public profile does not leak A's sent request count
        var aSentRes = await clientA.GetAsync("/api/v1/profile/follow-requests/sent");
        Assert.Equal(HttpStatusCode.OK, aSentRes.StatusCode);
        var aSentJson = JsonDocument.Parse(await aSentRes.Content.ReadAsStringAsync()).RootElement;
        Assert.Equal(1, aSentJson.GetArrayLength());
        Assert.Equal(_userBId.ToString(), aSentJson[0].GetProperty("id").GetString());
        Assert.Equal("pending", aSentJson[0].GetProperty("followStatus").GetString());

        var aProfilePending = JsonDocument.Parse(await clientA.GetStringAsync("/api/v1/profile")).RootElement.GetProperty("user");
        Assert.Equal(1, aProfilePending.GetProperty("sentFollowRequestsCount").GetInt32());

        var bViewingA = JsonDocument.Parse(await clientB.GetStringAsync($"/api/v1/users/{_userAId}")).RootElement;
        Assert.Equal(0, bViewingA.GetProperty("sentFollowRequestsCount").GetInt32());

        // B sees pending request & follow notification
        var bPendingRes = await clientB.GetAsync("/api/v1/profile/follow-requests");
        Assert.Equal(HttpStatusCode.OK, bPendingRes.StatusCode);
        var bPendingJson = JsonDocument.Parse(await bPendingRes.Content.ReadAsStringAsync()).RootElement;
        Assert.Equal(1, bPendingJson.GetArrayLength());
        Assert.Equal(_userAId.ToString(), bPendingJson[0].GetProperty("id").GetString());

        var bNotifsRes = await clientB.GetAsync("/api/v1/notifications");
        Assert.Equal(HttpStatusCode.OK, bNotifsRes.StatusCode);
        var bNotifsJson = JsonDocument.Parse(await bNotifsRes.Content.ReadAsStringAsync()).RootElement;
        Assert.True(bNotifsJson.GetArrayLength() >= 1);
        Assert.Equal("follow", bNotifsJson[0].GetProperty("type").GetString());
        Assert.Equal("pending", bNotifsJson[0].GetProperty("user").GetProperty("incomingFollowStatus").GetString());

        // B accepts A -> A's sent follow requests list clears
        var bAcceptsA = await clientB.PostAsync($"/api/v1/profile/follow-requests/{_userAId}/accept", null);
        Assert.Equal(HttpStatusCode.OK, bAcceptsA.StatusCode);
        var bAcceptsAJson = JsonDocument.Parse(await bAcceptsA.Content.ReadAsStringAsync()).RootElement;
        Assert.Equal(1, bAcceptsAJson.GetProperty("followers").GetInt32());
        Assert.Equal(0, bAcceptsAJson.GetProperty("pendingFollowRequestsCount").GetInt32());

        var aSentAfterAccept = JsonDocument.Parse(await clientA.GetStringAsync("/api/v1/profile/follow-requests/sent")).RootElement;
        Assert.Equal(0, aSentAfterAccept.GetArrayLength());

        // A sees acceptance notification
        var aNotifsRes = await clientA.GetAsync("/api/v1/notifications");
        Assert.Equal(HttpStatusCode.OK, aNotifsRes.StatusCode);
        var aNotifsJson = JsonDocument.Parse(await aNotifsRes.Content.ReadAsStringAsync()).RootElement;
        Assert.True(aNotifsJson.GetArrayLength() >= 1);
        Assert.Equal("follow", aNotifsJson[0].GetProperty("type").GetString());

        // B requests to follow A, then A accepts B -> mutual follow!
        var bRequestsA = await clientB.PostAsJsonAsync($"/api/v1/users/{_userAId}/follow", new FollowRequest(true));
        Assert.Equal(HttpStatusCode.OK, bRequestsA.StatusCode);
        Assert.Equal("pending", JsonDocument.Parse(await bRequestsA.Content.ReadAsStringAsync()).RootElement.GetProperty("followStatus").GetString());

        var aAcceptsB = await clientA.PostAsync($"/api/v1/profile/follow-requests/{_userBId}/accept", null);
        Assert.Equal(HttpStatusCode.OK, aAcceptsB.StatusCode);
        var aAcceptsBJson = JsonDocument.Parse(await aAcceptsB.Content.ReadAsStringAsync()).RootElement;
        Assert.True(aAcceptsBJson.GetProperty("isMutualFollow").GetBoolean());

        // Owner B sees A in followers list, while A (even as a mutual follower) cannot inspect B's lists
        var bFollowersRes = await clientB.GetAsync($"/api/v1/users/{_userBId}/followers");
        Assert.Equal(HttpStatusCode.OK, bFollowersRes.StatusCode);
        var bFollowersJson = JsonDocument.Parse(await bFollowersRes.Content.ReadAsStringAsync()).RootElement;
        Assert.Equal(1, bFollowersJson.GetArrayLength());

        var aViewingBFollowers = await clientA.GetAsync($"/api/v1/users/{_userBId}/followers");
        Assert.Equal(HttpStatusCode.Forbidden, aViewingBFollowers.StatusCode);

        var aViewingBFollowing = await clientA.GetAsync($"/api/v1/users/{_userBId}/following");
        Assert.Equal(HttpStatusCode.Forbidden, aViewingBFollowing.StatusCode);

        // Unfollow & cancel flow
        var aUnfollowsB = await clientA.PostAsJsonAsync($"/api/v1/users/{_userBId}/follow", new FollowRequest(false));
        Assert.Equal(HttpStatusCode.OK, aUnfollowsB.StatusCode);
        Assert.Equal("none", JsonDocument.Parse(await aUnfollowsB.Content.ReadAsStringAsync()).RootElement.GetProperty("followStatus").GetString());
    }
}
