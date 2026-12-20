using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Chikado.Application.Feedback.Contracts;
using Chikado.Application.Notifications.Contracts;
using Chikado.Domain.Entities;
using Chikado.Domain.Enums;
using Chikado.Infrastructure.Auth;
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

public sealed class FeedbackEndpointsTests : IAsyncLifetime
{
    // Valid 1x1 transparent PNG
    private static readonly byte[] SamplePngBytes = Convert.FromBase64String(
        "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mNkYAAAAAYAAjCB0C8AAAAASUVORK5CYII=");

    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder("postgres:17-alpine")
        .WithDatabase("chikado_feedback_test")
        .WithUsername("chikado")
        .WithPassword("chikado_test_pw")
        .Build();

    private readonly IContainer _redis = new ContainerBuilder("redis:7-alpine")
        .WithPortBinding(6379, true)
        .WithWaitStrategy(Wait.ForUnixContainer().UntilInternalTcpPortIsAvailable(6379))
        .Build();

    private readonly string _uploadsDir = Path.Combine(Path.GetTempPath(), $"chikado_feedback_uploads_{Guid.NewGuid():N}");
    private WebApplicationFactory<Program> _factory = null!;
    private Guid _userAId;
    private Guid _userBId;
    private Guid _adminId;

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
            Username = "fb_user_a",
            PhoneNumber = "+989121010101",
            Name = "کاربر الف",
            PasswordHash = PasswordHashHelper.Hash("Pass123!"),
            BirthDate = new DateOnly(1998, 5, 10),
            IsPhoneVerified = true,
            Role = UserRole.User
        };

        var userB = new User
        {
            Username = "fb_user_b",
            PhoneNumber = "+989121010102",
            Name = "کاربر ب",
            PasswordHash = PasswordHashHelper.Hash("Pass123!"),
            BirthDate = new DateOnly(1997, 6, 12),
            IsPhoneVerified = true,
            Role = UserRole.User
        };

        var admin = new User
        {
            Username = "fb_admin",
            PhoneNumber = "+989199857900",
            Name = "مدیر سیستم",
            PasswordHash = PasswordHashHelper.Hash("Pass123!"),
            BirthDate = new DateOnly(1995, 3, 21),
            IsPhoneVerified = true,
            Role = UserRole.Admin
        };

        db.Users.AddRange(userA, userB, admin);
        await db.SaveChangesAsync();

        _userAId = userA.Id;
        _userBId = userB.Id;
        _adminId = admin.Id;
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
    public async Task FeedbackLifecycle_EnforcesPrivacy_SupportsImageAttachment_NotifiesOnReply_AndCleansDiskOnDelete()
    {
        using var anonClient = _factory.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = true });
        using var userAClient = _factory.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = true });
        using var userBClient = _factory.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = true });
        using var adminClient = _factory.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = true });

        Assert.Equal(HttpStatusCode.Unauthorized, (await anonClient.GetAsync("/api/v1/feedback")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await anonClient.PostAsJsonAsync("/api/v1/feedback", new { message = "test" })).StatusCode);

        await userAClient.PostAsJsonAsync("/api/v1/auth/login", new { identifier = "fb_user_a", password = "Pass123!" });
        await userBClient.PostAsJsonAsync("/api/v1/auth/login", new { identifier = "fb_user_b", password = "Pass123!" });
        await adminClient.PostAsJsonAsync("/api/v1/auth/login", new { identifier = "fb_admin", password = "Pass123!" });

        // Reject invalid attachment paths or more than 4 images
        Assert.Equal(
            HttpStatusCode.BadRequest,
            (await userAClient.PostAsJsonAsync("/api/v1/feedback", new
            {
                message = "Bad url",
                imageUrls = new[] { "https://evil.example/hack.png" }
            })).StatusCode);

        Assert.Equal(
            HttpStatusCode.BadRequest,
            (await userAClient.PostAsJsonAsync("/api/v1/feedback", new
            {
                message = "Too many images",
                imageUrls = new[]
                {
                    "/uploads/feedback/1.png",
                    "/uploads/feedback/2.png",
                    "/uploads/feedback/3.png",
                    "/uploads/feedback/4.png",
                    "/uploads/feedback/5.png"
                }
            })).StatusCode);

        // User A uploads a valid screenshot
        using var uploadForm = new MultipartFormDataContent();
        using var fileContent = new ByteArrayContent(SamplePngBytes);
        fileContent.Headers.ContentType = MediaTypeHeaderValue.Parse("image/png");
        uploadForm.Add(fileContent, "file", "screenshot.png");

        var uploadRes = await userAClient.PostAsync("/api/v1/feedback/upload-image", uploadForm);
        Assert.Equal(HttpStatusCode.OK, uploadRes.StatusCode);
        var uploadPayload = await uploadRes.Content.ReadFromJsonAsync<UploadResponse>();
        Assert.NotNull(uploadPayload);
        Assert.StartsWith("/uploads/feedback/", uploadPayload.Url);

        var uploadedRelative = uploadPayload.Url["/uploads/".Length..].Replace('/', Path.DirectorySeparatorChar);
        var uploadedFullPath = Path.Combine(_uploadsDir, uploadedRelative);
        Assert.True(File.Exists(uploadedFullPath));

        // User A creates feedback with message and image
        var createARes = await userAClient.PostAsJsonAsync("/api/v1/feedback", new
        {
            message = "صفحه تقویم عالی است، لطفاً این بخش هم اضافه شود.",
            imageUrls = new[] { uploadPayload.Url }
        });
        Assert.Equal(HttpStatusCode.Created, createARes.StatusCode);
        var feedbackA = await createARes.Content.ReadFromJsonAsync<FeedbackItemDto>();
        Assert.NotNull(feedbackA);
        Assert.Equal(_userAId, feedbackA.Author.Id);
        Assert.Single(feedbackA.ImageUrls);
        Assert.True(feedbackA.IsMine);

        // Privacy check: User B must NOT see User A's feedback
        var userBInitialList = await userBClient.GetFromJsonAsync<List<FeedbackItemDto>>("/api/v1/feedback");
        Assert.NotNull(userBInitialList);
        Assert.Empty(userBInitialList);

        // User B creates their own feedback
        var createBRes = await userBClient.PostAsJsonAsync("/api/v1/feedback", new
        {
            message = "پیشنهاد کاربر ب"
        });
        Assert.Equal(HttpStatusCode.Created, createBRes.StatusCode);
        var feedbackB = await createBRes.Content.ReadFromJsonAsync<FeedbackItemDto>();
        Assert.NotNull(feedbackB);

        var userAList = await userAClient.GetFromJsonAsync<List<FeedbackItemDto>>("/api/v1/feedback");
        var userBList = await userBClient.GetFromJsonAsync<List<FeedbackItemDto>>("/api/v1/feedback");
        Assert.NotNull(userAList);
        Assert.NotNull(userBList);
        Assert.Equal(feedbackA.Id, Assert.Single(userAList).Id);
        Assert.Equal(feedbackB.Id, Assert.Single(userBList).Id);

        // Non-admin user cannot reply or delete
        Assert.Equal(
            HttpStatusCode.Forbidden,
            (await userBClient.PostAsJsonAsync($"/api/v1/feedback/{feedbackA.Id}/replies", new { message = "hack reply" })).StatusCode);
        Assert.Equal(
            HttpStatusCode.Forbidden,
            (await userBClient.DeleteAsync($"/api/v1/feedback/{feedbackA.Id}")).StatusCode);
        Assert.Equal(
            HttpStatusCode.Forbidden,
            (await userBClient.GetAsync("/api/v1/admin/feedback")).StatusCode);

        // Admin sees all users' feedback on both /api/v1/feedback and /api/v1/admin/feedback
        var adminWebList = await adminClient.GetFromJsonAsync<List<FeedbackItemDto>>("/api/v1/feedback");
        var adminPanelList = await adminClient.GetFromJsonAsync<List<FeedbackItemDto>>("/api/v1/admin/feedback");
        Assert.NotNull(adminWebList);
        Assert.NotNull(adminPanelList);
        Assert.Equal(2, adminWebList.Count);
        Assert.Equal(2, adminPanelList.Count);

        // Admin replies to User A's feedback
        var replyRes = await adminClient.PostAsJsonAsync(
            $"/api/v1/feedback/{feedbackA.Id}/replies",
            new { message = "ممنون از نظر شما، حتماً بررسی می‌کنیم." });
        Assert.Equal(HttpStatusCode.OK, replyRes.StatusCode);

        var repliedItem = await replyRes.Content.ReadFromJsonAsync<FeedbackItemDto>();
        Assert.NotNull(repliedItem);
        var reply = Assert.Single(repliedItem.Replies);
        Assert.Equal(_adminId, reply.Admin?.Id);
        Assert.Equal("ممنون از نظر شما، حتماً بررسی می‌کنیم.", reply.Message);

        // User A sees admin reply when returning to /feedback
        var userAAfterReply = await userAClient.GetFromJsonAsync<List<FeedbackItemDto>>("/api/v1/feedback");
        Assert.NotNull(userAAfterReply);
        Assert.Single(Assert.Single(userAAfterReply).Replies);

        // User A received an in-app System notification pointing to /feedback
        var notifications = await userAClient.GetFromJsonAsync<List<NotificationDto>>("/api/v1/notifications");
        Assert.NotNull(notifications);
        var feedbackNotif = Assert.Single(notifications, n => n.Type == "system" && n.TargetUrl == "/feedback");
        Assert.Contains("بررسی می‌کنیم", feedbackNotif.Message);

        // Admin deletes User A's feedback and uploaded image is removed from disk
        var deleteRes = await adminClient.DeleteAsync($"/api/v1/admin/feedback/{feedbackA.Id}");
        Assert.Equal(HttpStatusCode.OK, deleteRes.StatusCode);
        Assert.False(File.Exists(uploadedFullPath));

        var remainingAdminList = await adminClient.GetFromJsonAsync<List<FeedbackItemDto>>("/api/v1/admin/feedback");
        Assert.NotNull(remainingAdminList);
        Assert.Equal(feedbackB.Id, Assert.Single(remainingAdminList).Id);

        var userAAfterDelete = await userAClient.GetFromJsonAsync<List<FeedbackItemDto>>("/api/v1/feedback");
        Assert.NotNull(userAAfterDelete);
        Assert.Empty(userAAfterDelete);
    }

    private sealed record UploadResponse(string Url);
}
