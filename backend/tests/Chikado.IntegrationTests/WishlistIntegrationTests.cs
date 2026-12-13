using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Chikado.Application.Users.Contracts;
using Chikado.Application.Wishlists.Contracts;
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
    private Guid _guest1Id;
    private Guid _guest2Id;
    private Guid _closeFriendId;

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

        var closeFriend = new User
        {
            Username = "closefriend",
            PhoneNumber = "+989125550004",
            Name = "Close Friend",
            PasswordHash = PasswordHashHelper.Hash("Pass123!"),
            BirthDate = new DateOnly(2001, 4, 4),
            IsPhoneVerified = true
        };

        db.Users.AddRange(owner, guest1, guest2, closeFriend);
        await db.SaveChangesAsync();
        _ownerId = owner.Id;
        _guest1Id = guest1.Id;
        _guest2Id = guest2.Id;
        _closeFriendId = closeFriend.Id;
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

        // 3. Non-followers cannot view or reserve followers wishlist (403)
        var nonFollowerGet = await guest1Client.GetAsync($"/api/v1/users/{_ownerId}/wishlist");
        Assert.Equal(HttpStatusCode.Forbidden, nonFollowerGet.StatusCode);

        var nonFollowerReserve = await guest1Client.PostAsJsonAsync($"/api/v1/users/{_ownerId}/wishlist/{itemId}/reserve", new ReserveWishlistItemRequest(true));
        Assert.Equal(HttpStatusCode.Forbidden, nonFollowerReserve.StatusCode);

        // Guest1 and Guest2 follow Owner and Owner accepts
        await guest1Client.PostAsJsonAsync($"/api/v1/users/{_ownerId}/follow", new FollowRequest(true));
        await guest2Client.PostAsJsonAsync($"/api/v1/users/{_ownerId}/follow", new FollowRequest(true));
        await ownerClient.PostAsync($"/api/v1/profile/follow-requests/{_guest1Id}/accept", null);
        await ownerClient.PostAsync($"/api/v1/profile/follow-requests/{_guest2Id}/accept", null);

        // 4. Unauthorized edit returns 403
        var forbiddenEdit = await guest1Client.PatchAsJsonAsync($"/api/v1/wishlist/items/{itemId}",
            new UpdateWishlistItemRequest("Hacked", null, null, null, null, null, null));
        Assert.Equal(HttpStatusCode.Forbidden, forbiddenEdit.StatusCode);

        // 5. Owner cannot reserve own item (400)
        var selfReserve = await ownerClient.PostAsJsonAsync($"/api/v1/users/{_ownerId}/wishlist/{itemId}/reserve", new ReserveWishlistItemRequest(true));
        Assert.Equal(HttpStatusCode.BadRequest, selfReserve.StatusCode);

        // 6. Guest1 (follower) reserves item (200) and response omits reserver identity
        var g1Reserve = await guest1Client.PostAsJsonAsync($"/api/v1/users/{_ownerId}/wishlist/{itemId}/reserve", new ReserveWishlistItemRequest(true));
        Assert.Equal(HttpStatusCode.OK, g1Reserve.StatusCode);
        var g1ReserveJson = JsonDocument.Parse(await g1Reserve.Content.ReadAsStringAsync()).RootElement;
        Assert.True(g1ReserveJson.GetProperty("isReserved").GetBoolean());
        Assert.True(g1ReserveJson.GetProperty("reservedByMe").GetBoolean());
        Assert.Equal(JsonValueKind.Null, g1ReserveJson.GetProperty("reservedBy").ValueKind);

        // 7. Guest2 cannot reserve same item (409 Conflict)
        var g2Reserve = await guest2Client.PostAsJsonAsync($"/api/v1/users/{_ownerId}/wishlist/{itemId}/reserve", new ReserveWishlistItemRequest(true));
        Assert.Equal(HttpStatusCode.Conflict, g2Reserve.StatusCode);

        // 8. Owner sees isReserved=false, reservedByMe=false, and reservedBy=null across item, wishlist, and profile endpoints
        var ownerView = await ownerClient.GetAsync($"/api/v1/users/{_ownerId}/wishlist/{itemId}");
        Assert.Equal(HttpStatusCode.OK, ownerView.StatusCode);
        var ownerItem = JsonDocument.Parse(await ownerView.Content.ReadAsStringAsync()).RootElement.GetProperty("item");
        Assert.False(ownerItem.GetProperty("isReserved").GetBoolean());
        Assert.False(ownerItem.GetProperty("reservedByMe").GetBoolean());
        Assert.Equal(JsonValueKind.Null, ownerItem.GetProperty("reservedBy").ValueKind);

        var ownerListView = await ownerClient.GetAsync($"/api/v1/users/{_ownerId}/wishlist");
        Assert.Equal(HttpStatusCode.OK, ownerListView.StatusCode);
        var ownerListItem = JsonDocument.Parse(await ownerListView.Content.ReadAsStringAsync()).RootElement.GetProperty("items")[0];
        Assert.False(ownerListItem.GetProperty("isReserved").GetBoolean());
        Assert.False(ownerListItem.GetProperty("reservedByMe").GetBoolean());
        Assert.Equal(JsonValueKind.Null, ownerListItem.GetProperty("reservedBy").ValueKind);

        var ownerProfile = await ownerClient.GetAsync("/api/v1/profile");
        Assert.Equal(HttpStatusCode.OK, ownerProfile.StatusCode);
        var ownerProfileJson = JsonDocument.Parse(await ownerProfile.Content.ReadAsStringAsync()).RootElement;
        var ownerPreview = ownerProfileJson.GetProperty("wishlist")[0];
        Assert.False(ownerPreview.GetProperty("isReserved").GetBoolean());
        var ownerSummaryPreview = ownerProfileJson.GetProperty("user").GetProperty("wishlists")[0].GetProperty("items")[0];
        Assert.False(ownerSummaryPreview.GetProperty("isReserved").GetBoolean());

        var ownerPublicProfile = await ownerClient.GetAsync($"/api/v1/users/{_ownerId}");
        Assert.Equal(HttpStatusCode.OK, ownerPublicProfile.StatusCode);
        var ownerPublicPreview = JsonDocument.Parse(await ownerPublicProfile.Content.ReadAsStringAsync()).RootElement.GetProperty("wishlist")[0];
        Assert.False(ownerPublicPreview.GetProperty("isReserved").GetBoolean());

        // 8b. Third-party visitor (Guest2) sees isReserved=true, reservedByMe=false, and reservedBy=null (anonymous reserver!)
        var g2ItemView = await guest2Client.GetAsync($"/api/v1/users/{_ownerId}/wishlist/{itemId}");
        Assert.Equal(HttpStatusCode.OK, g2ItemView.StatusCode);
        var g2Item = JsonDocument.Parse(await g2ItemView.Content.ReadAsStringAsync()).RootElement.GetProperty("item");
        Assert.True(g2Item.GetProperty("isReserved").GetBoolean());
        Assert.False(g2Item.GetProperty("reservedByMe").GetBoolean());
        Assert.Equal(JsonValueKind.Null, g2Item.GetProperty("reservedBy").ValueKind);

        var g2ListView = await guest2Client.GetAsync($"/api/v1/users/{_ownerId}/wishlist");
        Assert.Equal(HttpStatusCode.OK, g2ListView.StatusCode);
        var g2ListItem = JsonDocument.Parse(await g2ListView.Content.ReadAsStringAsync()).RootElement.GetProperty("items")[0];
        Assert.True(g2ListItem.GetProperty("isReserved").GetBoolean());
        Assert.False(g2ListItem.GetProperty("reservedByMe").GetBoolean());
        Assert.Equal(JsonValueKind.Null, g2ListItem.GetProperty("reservedBy").ValueKind);

        var g2ProfileView = await guest2Client.GetAsync($"/api/v1/users/{_ownerId}");
        Assert.Equal(HttpStatusCode.OK, g2ProfileView.StatusCode);
        var g2Preview = JsonDocument.Parse(await g2ProfileView.Content.ReadAsStringAsync()).RootElement.GetProperty("wishlist")[0];
        Assert.True(g2Preview.GetProperty("isReserved").GetBoolean());

        // 8c. Reserver (Guest1) still knows reservedByMe=true and reservedBy=null
        var g1ItemView = await guest1Client.GetAsync($"/api/v1/users/{_ownerId}/wishlist/{itemId}");
        Assert.Equal(HttpStatusCode.OK, g1ItemView.StatusCode);
        var g1Item = JsonDocument.Parse(await g1ItemView.Content.ReadAsStringAsync()).RootElement.GetProperty("item");
        Assert.True(g1Item.GetProperty("isReserved").GetBoolean());
        Assert.True(g1Item.GetProperty("reservedByMe").GetBoolean());
        Assert.Equal(JsonValueKind.Null, g1Item.GetProperty("reservedBy").ValueKind);

        // 9. Guest1 sees it in /api/v1/profile/reserved
        var reservedList = await guest1Client.GetAsync("/api/v1/profile/reserved");
        Assert.Equal(HttpStatusCode.OK, reservedList.StatusCode);
        var reservedArr = JsonDocument.Parse(await reservedList.Content.ReadAsStringAsync()).RootElement;
        Assert.Equal(1, reservedArr.GetArrayLength());

        // 10. Dual wishlists & Close Friends access control
        using var cfClient = _factory.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = true });
        await cfClient.PostAsJsonAsync("/api/v1/auth/login", new { identifier = "closefriend", password = "Pass123!" });

        var renameRes = await ownerClient.PatchAsJsonAsync("/api/v1/profile/wishlists/close_friends", new UpdateWishlistTitleRequest("VIP List"));
        Assert.Equal(HttpStatusCode.OK, renameRes.StatusCode);

        var cfCreateRes = await ownerClient.PostAsJsonAsync($"/api/v1/users/{_ownerId}/wishlist",
            new CreateWishlistItemRequest("Watch", null, "Special", 12000000, imageUrl, Visibility: "close_friends"));
        Assert.Equal(HttpStatusCode.Created, cfCreateRes.StatusCode);
        var cfItemId = JsonDocument.Parse(await cfCreateRes.Content.ReadAsStringAsync()).RootElement.GetProperty("id").GetGuid();

        // Follower guest1 cannot see close_friends wishlist
        var followerCfGet = await guest1Client.GetAsync($"/api/v1/users/{_ownerId}/wishlist?visibility=close_friends");
        Assert.Equal(HttpStatusCode.Forbidden, followerCfGet.StatusCode);

        // Add non-follower closeFriend to Close Friends list
        var addCfRes = await ownerClient.PostAsync($"/api/v1/profile/wishlists/close-friends/{_closeFriendId}", null);
        Assert.Equal(HttpStatusCode.OK, addCfRes.StatusCode);

        // closeFriend (even without following) cannot see followers wishlist, CAN see close_friends wishlist!
        var cfFollowersGet = await cfClient.GetAsync($"/api/v1/users/{_ownerId}/wishlist?visibility=followers");
        Assert.Equal(HttpStatusCode.Forbidden, cfFollowersGet.StatusCode);

        var cfAllowedGet = await cfClient.GetAsync($"/api/v1/users/{_ownerId}/wishlist?visibility=close_friends");
        Assert.Equal(HttpStatusCode.OK, cfAllowedGet.StatusCode);
        var cfAllowedJson = JsonDocument.Parse(await cfAllowedGet.Content.ReadAsStringAsync()).RootElement;
        Assert.Equal("VIP List", cfAllowedJson.GetProperty("title").GetString());
        Assert.Equal(1, cfAllowedJson.GetProperty("items").GetArrayLength());

        var cfReserveRes = await cfClient.PostAsJsonAsync($"/api/v1/users/{_ownerId}/wishlist/{cfItemId}/reserve", new ReserveWishlistItemRequest(true));
        Assert.Equal(HttpStatusCode.OK, cfReserveRes.StatusCode);

        // Moving item from close_friends to followers updates visibility for both followers and close friends
        var moveRes = await ownerClient.PatchAsJsonAsync($"/api/v1/wishlist/items/{cfItemId}",
            new UpdateWishlistItemRequest("Watch Moved", null, null, null, null, null, null, "followers"));
        Assert.Equal(HttpStatusCode.OK, moveRes.StatusCode);

        var followerNowSees = await guest1Client.GetAsync($"/api/v1/users/{_ownerId}/wishlist/{cfItemId}");
        Assert.Equal(HttpStatusCode.OK, followerNowSees.StatusCode);

        // Removing from Close Friends revokes access immediately
        var removeCfRes = await ownerClient.DeleteAsync($"/api/v1/profile/wishlists/close-friends/{_closeFriendId}");
        Assert.Equal(HttpStatusCode.OK, removeCfRes.StatusCode);

        var cfAfterRemove = await cfClient.GetAsync($"/api/v1/users/{_ownerId}/wishlist?visibility=close_friends");
        Assert.Equal(HttpStatusCode.Forbidden, cfAfterRemove.StatusCode);

        // Verify image lifecycle on disk: replacing unshared image deletes old file, deleting item deletes only unreferenced files, clearing list deletes remaining files
        var pngBytes2 = new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0x01, 0x02 };
        using var form2 = new MultipartFormDataContent();
        var fileContent2 = new ByteArrayContent(pngBytes2);
        fileContent2.Headers.ContentType = new MediaTypeHeaderValue("image/png");
        form2.Add(fileContent2, "file", "gift2.png");
        var uploadRes2 = await ownerClient.PostAsync("/api/v1/wishlist/upload-image", form2);
        Assert.Equal(HttpStatusCode.OK, uploadRes2.StatusCode);
        var replacementUrl = JsonDocument.Parse(await uploadRes2.Content.ReadAsStringAsync()).RootElement.GetProperty("url").GetString()!;

        using var form3 = new MultipartFormDataContent();
        var fileContent3 = new ByteArrayContent(pngBytes2);
        fileContent3.Headers.ContentType = new MediaTypeHeaderValue("image/png");
        form3.Add(fileContent3, "file", "gift3.png");
        var uploadRes3 = await ownerClient.PostAsync("/api/v1/wishlist/upload-image", form3);
        Assert.Equal(HttpStatusCode.OK, uploadRes3.StatusCode);
        var replacementUrl2 = JsonDocument.Parse(await uploadRes3.Content.ReadAsStringAsync()).RootElement.GetProperty("url").GetString()!;

        string ResolveDiskPath(string relativeUrl) => Path.Combine(
            _uploadsDir,
            relativeUrl["/uploads/".Length..].Replace('/', Path.DirectorySeparatorChar));

        Assert.True(File.Exists(ResolveDiskPath(imageUrl!)));
        Assert.True(File.Exists(ResolveDiskPath(replacementUrl)));
        Assert.True(File.Exists(ResolveDiskPath(replacementUrl2)));

        // Replace cfItem image with unique replacementUrl -> shared imageUrl still exists
        var swapRes1 = await ownerClient.PatchAsJsonAsync($"/api/v1/wishlist/items/{cfItemId}",
            new UpdateWishlistItemRequest(null, null, null, null, replacementUrl, null, null));
        Assert.Equal(HttpStatusCode.OK, swapRes1.StatusCode);
        Assert.True(File.Exists(ResolveDiskPath(imageUrl!)));
        Assert.True(File.Exists(ResolveDiskPath(replacementUrl)));

        // Replace unique replacementUrl with replacementUrl2 -> old unique replacementUrl must be deleted from disk
        var swapRes2 = await ownerClient.PatchAsJsonAsync($"/api/v1/wishlist/items/{cfItemId}",
            new UpdateWishlistItemRequest(null, null, null, null, replacementUrl2, null, null));
        Assert.Equal(HttpStatusCode.OK, swapRes2.StatusCode);
        Assert.False(File.Exists(ResolveDiskPath(replacementUrl)));
        Assert.True(File.Exists(ResolveDiskPath(replacementUrl2)));

        // Delete cfItem -> unreferenced replacementUrl2 must be deleted, shared imageUrl still used by itemId
        var delItemRes = await ownerClient.DeleteAsync($"/api/v1/wishlist/items/{cfItemId}");
        Assert.Equal(HttpStatusCode.OK, delItemRes.StatusCode);
        Assert.False(File.Exists(ResolveDiskPath(replacementUrl2)));
        Assert.True(File.Exists(ResolveDiskPath(imageUrl!)));

        // Delete followers wishlist -> last reference to imageUrl is gone, so imageUrl must be deleted from disk
        var delListRes = await ownerClient.DeleteAsync("/api/v1/profile/wishlists/followers");
        Assert.Equal(HttpStatusCode.OK, delListRes.StatusCode);
        Assert.False(File.Exists(ResolveDiskPath(imageUrl!)));

        var afterClear = await ownerClient.GetAsync($"/api/v1/users/{_ownerId}/wishlist?visibility=followers");
        Assert.Equal(HttpStatusCode.OK, afterClear.StatusCode);
        Assert.Equal(0, JsonDocument.Parse(await afterClear.Content.ReadAsStringAsync()).RootElement.GetProperty("items").GetArrayLength());
    }
}
