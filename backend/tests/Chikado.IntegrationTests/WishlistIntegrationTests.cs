using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Chikado.Application.Wishlists.Contracts;
using Chikado.Domain.Entities;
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

public sealed class WishlistIntegrationTests : IAsyncLifetime
{
    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder("postgres:17-alpine")
        .WithDatabase("chikado_wishlist_test")
        .WithUsername("chikado")
        .WithPassword("chikado_test_pw")
        .Build();

    private readonly IContainer _redis = new ContainerBuilder("redis:7-alpine")
        .WithPortBinding(6379, true)
        .WithWaitStrategy(Wait.ForUnixContainer().UntilInternalTcpPortIsAvailable(6379))
        .Build();

    private readonly string _uploadsDir = Path.Combine(Path.GetTempPath(), $"chikado_wl_uploads_{Guid.NewGuid():N}");
    private WebApplicationFactory<Program> _factory = null!;
    private Guid _ownerId;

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

        var owner = new User
        {
            Username = "wlowner",
            PhoneNumber = "+989125550001",
            Name = "Owner",
            PasswordHash = PasswordHashHelper.Hash("Pass123!"),
            BirthDate = new DateOnly(1998, 1, 1),
            IsPhoneVerified = true
        };
        var guest1 = new User
        {
            Username = "guest1",
            PhoneNumber = "+989125550002",
            Name = "Guest 1",
            PasswordHash = PasswordHashHelper.Hash("Pass123!"),
            BirthDate = new DateOnly(1999, 2, 2),
            IsPhoneVerified = true
        };
        var guest2 = new User
        {
            Username = "guest2",
            PhoneNumber = "+989125550003",
            Name = "Guest 2",
            PasswordHash = PasswordHashHelper.Hash("Pass123!"),
            BirthDate = new DateOnly(2000, 3, 3),
            IsPhoneVerified = true
        };

        db.Users.AddRange(owner, guest1, guest2);
        await db.SaveChangesAsync();
        _ownerId = owner.Id;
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
    public async Task WishlistCrud_SingleReserverConcurrency_AndPrivacy_AreEnforced()
    {
        using var ownerClient = _factory.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = true });
        using var guest1Client = _factory.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = true });
        using var guest2Client = _factory.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = true });

        await ownerClient.PostAsJsonAsync("/api/v1/auth/login", new { identifier = "wlowner", password = "Pass123!" });
        await guest1Client.PostAsJsonAsync("/api/v1/auth/login", new { identifier = "guest1", password = "Pass123!" });
        await guest2Client.PostAsJsonAsync("/api/v1/auth/login", new { identifier = "guest2", password = "Pass123!" });

        // 1. Upload wishlist image
        var pngBytes = new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0x00, 0x00 };
        using var form = new MultipartFormDataContent();
        var fileContent = new ByteArrayContent(pngBytes);
        fileContent.Headers.ContentType = new MediaTypeHeaderValue("image/png");
        form.Add(fileContent, "file", "gift.png");
        var uploadRes = await ownerClient.PostAsync("/api/v1/wishlist/upload-image", form);
        Assert.Equal(HttpStatusCode.OK, uploadRes.StatusCode);
        var imageUrl = JsonDocument.Parse(await uploadRes.Content.ReadAsStringAsync()).RootElement.GetProperty("url").GetString();

        // 2. Create item
        var createRes = await ownerClient.PostAsJsonAsync($"/api/v1/users/{_ownerId}/wishlist",
            new CreateWishlistItemRequest("Keyboard", "https://example.com/kb", "Mechanical", 5000000, imageUrl));
        Assert.Equal(HttpStatusCode.Created, createRes.StatusCode);
        var createdJson = JsonDocument.Parse(await createRes.Content.ReadAsStringAsync());
        var itemId = createdJson.RootElement.GetProperty("id").GetGuid();

        // 3. Unauthorized edit returns 403
        var forbiddenEdit = await guest1Client.PatchAsJsonAsync($"/api/v1/wishlist/items/{itemId}",
            new UpdateWishlistItemRequest("Hacked", null, null, null, null, null, null));
        Assert.Equal(HttpStatusCode.Forbidden, forbiddenEdit.StatusCode);

        // 4. Owner cannot reserve own item (400)
        var selfReserve = await ownerClient.PostAsJsonAsync($"/api/v1/users/{_ownerId}/wishlist/{itemId}/reserve", new ReserveWishlistItemRequest(true));
        Assert.Equal(HttpStatusCode.BadRequest, selfReserve.StatusCode);

        // 5. Guest1 reserves item (200)
        var g1Reserve = await guest1Client.PostAsJsonAsync($"/api/v1/users/{_ownerId}/wishlist/{itemId}/reserve", new ReserveWishlistItemRequest(true));
        Assert.Equal(HttpStatusCode.OK, g1Reserve.StatusCode);

        // 6. Guest2 cannot reserve same item (409 Conflict)
        var g2Reserve = await guest2Client.PostAsJsonAsync($"/api/v1/users/{_ownerId}/wishlist/{itemId}/reserve", new ReserveWishlistItemRequest(true));
        Assert.Equal(HttpStatusCode.Conflict, g2Reserve.StatusCode);

        // 7. Owner sees isReserved=true, but reservedBy is hidden (null) and reservedByMe=false!
        var ownerView = await ownerClient.GetAsync($"/api/v1/users/{_ownerId}/wishlist/{itemId}");
        Assert.Equal(HttpStatusCode.OK, ownerView.StatusCode);
        var ownerItem = JsonDocument.Parse(await ownerView.Content.ReadAsStringAsync()).RootElement.GetProperty("item");
        Assert.True(ownerItem.GetProperty("isReserved").GetBoolean());
        Assert.False(ownerItem.GetProperty("reservedByMe").GetBoolean());
        Assert.Equal(JsonValueKind.Null, ownerItem.GetProperty("reservedBy").ValueKind);

        // 8. Guest1 sees it in /api/v1/profile/reserved
        var reservedList = await guest1Client.GetAsync("/api/v1/profile/reserved");
        Assert.Equal(HttpStatusCode.OK, reservedList.StatusCode);
        var reservedArr = JsonDocument.Parse(await reservedList.Content.ReadAsStringAsync()).RootElement;
        Assert.Equal(1, reservedArr.GetArrayLength());
    }
}
