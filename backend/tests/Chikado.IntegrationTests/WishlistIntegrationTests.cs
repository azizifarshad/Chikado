using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Chikado.Application.Users.Contracts;
using Chikado.Application.Wishlists.Contracts;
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

        // 0. Non-follower sees hasLockedWishlist=false when owner has no followers items yet
        var emptyProfileRes = await guest1Client.GetAsync($"/api/v1/users/{_ownerId}");
        Assert.Equal(HttpStatusCode.OK, emptyProfileRes.StatusCode);
        Assert.False(JsonDocument.Parse(await emptyProfileRes.Content.ReadAsStringAsync()).RootElement.GetProperty("hasLockedWishlist").GetBoolean());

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

        var validTargetDate = DateOnly.FromDateTime(ReminderScheduleSelector.ToTehranDateTime(DateTimeOffset.UtcNow)).AddDays(5);

        // 3. Non-followers cannot view or reserve followers wishlist (403)
        // Profile exposes only hasLockedWishlist=true without leaking item details/count
        var nonFollowerProfileRes = await guest1Client.GetAsync($"/api/v1/users/{_ownerId}");
        Assert.Equal(HttpStatusCode.OK, nonFollowerProfileRes.StatusCode);
        var nonFollowerProfileJson = JsonDocument.Parse(await nonFollowerProfileRes.Content.ReadAsStringAsync()).RootElement;
        Assert.True(nonFollowerProfileJson.GetProperty("hasLockedWishlist").GetBoolean());
        Assert.Equal(0, nonFollowerProfileJson.GetProperty("wishlistCount").GetInt32());
        Assert.Equal(0, nonFollowerProfileJson.GetProperty("wishlist").GetArrayLength());
        Assert.Equal(0, nonFollowerProfileJson.GetProperty("wishlists").GetArrayLength());

        var nonFollowerGet = await guest1Client.GetAsync($"/api/v1/users/{_ownerId}/wishlist");
        Assert.Equal(HttpStatusCode.Forbidden, nonFollowerGet.StatusCode);

        var nonFollowerReserve = await guest1Client.PostAsJsonAsync($"/api/v1/users/{_ownerId}/wishlist/{itemId}/reserve", new ReserveWishlistItemRequest(true, validTargetDate));
        Assert.Equal(HttpStatusCode.Forbidden, nonFollowerReserve.StatusCode);

        // Guest1 and Guest2 follow Owner and Owner accepts
        await guest1Client.PostAsJsonAsync($"/api/v1/users/{_ownerId}/follow", new FollowRequest(true));
        await guest2Client.PostAsJsonAsync($"/api/v1/users/{_ownerId}/follow", new FollowRequest(true));
        await ownerClient.PostAsync($"/api/v1/profile/follow-requests/{_guest1Id}/accept", null);
        await ownerClient.PostAsync($"/api/v1/profile/follow-requests/{_guest2Id}/accept", null);

        var followerProfileRes = await guest1Client.GetAsync($"/api/v1/users/{_ownerId}");
        Assert.Equal(HttpStatusCode.OK, followerProfileRes.StatusCode);
        var followerProfileJson = JsonDocument.Parse(await followerProfileRes.Content.ReadAsStringAsync()).RootElement;
        Assert.False(followerProfileJson.GetProperty("hasLockedWishlist").GetBoolean());
        Assert.Equal(1, followerProfileJson.GetProperty("wishlistCount").GetInt32());

        // 4. Unauthorized edit returns 403
        var forbiddenEdit = await guest1Client.PatchAsJsonAsync($"/api/v1/wishlist/items/{itemId}",
            new UpdateWishlistItemRequest("Hacked", null, null, null, null, null, null));
        Assert.Equal(HttpStatusCode.Forbidden, forbiddenEdit.StatusCode);

        // 5. Owner cannot reserve own item (400)
        var selfReserve = await ownerClient.PostAsJsonAsync($"/api/v1/users/{_ownerId}/wishlist/{itemId}/reserve", new ReserveWishlistItemRequest(true, validTargetDate));
        Assert.Equal(HttpStatusCode.BadRequest, selfReserve.StatusCode);

        // 6. Guest1 (follower) reserves item (200) with targetDate and response omits reserver identity
        var g1Reserve = await guest1Client.PostAsJsonAsync($"/api/v1/users/{_ownerId}/wishlist/{itemId}/reserve", new ReserveWishlistItemRequest(true, validTargetDate));
        Assert.Equal(HttpStatusCode.OK, g1Reserve.StatusCode);
        var g1ReserveJson = JsonDocument.Parse(await g1Reserve.Content.ReadAsStringAsync()).RootElement;
        Assert.True(g1ReserveJson.GetProperty("isReserved").GetBoolean());
        Assert.True(g1ReserveJson.GetProperty("reservedByMe").GetBoolean());
        Assert.Equal(validTargetDate.ToString("yyyy-MM-dd"), g1ReserveJson.GetProperty("reservationDate").GetString());
        Assert.Equal(JsonValueKind.Null, g1ReserveJson.GetProperty("reservedBy").ValueKind);

        // 7. Guest2 cannot reserve same item (409 Conflict)
        var g2Reserve = await guest2Client.PostAsJsonAsync($"/api/v1/users/{_ownerId}/wishlist/{itemId}/reserve", new ReserveWishlistItemRequest(true, validTargetDate));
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
        var ownerPublicJson = JsonDocument.Parse(await ownerPublicProfile.Content.ReadAsStringAsync()).RootElement;
        Assert.False(ownerPublicJson.GetProperty("hasLockedWishlist").GetBoolean());
        var ownerPublicPreview = ownerPublicJson.GetProperty("wishlist")[0];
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

        var cfReserveRes = await cfClient.PostAsJsonAsync($"/api/v1/users/{_ownerId}/wishlist/{cfItemId}/reserve", new ReserveWishlistItemRequest(true, validTargetDate));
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

        // Creating a close_friends-only item while unfollowing does NOT expose hasLockedWishlist to non-allowed visitors
        var cfOnlyRes = await ownerClient.PostAsJsonAsync($"/api/v1/users/{_ownerId}/wishlist",
            new CreateWishlistItemRequest("Secret Gift", null, null, 900000, null, Visibility: "close_friends"));
        Assert.Equal(HttpStatusCode.Created, cfOnlyRes.StatusCode);
        await guest1Client.PostAsJsonAsync($"/api/v1/users/{_ownerId}/follow", new FollowRequest(false));

        var guest1AfterUnfollow = await guest1Client.GetAsync($"/api/v1/users/{_ownerId}");
        Assert.Equal(HttpStatusCode.OK, guest1AfterUnfollow.StatusCode);
        Assert.False(JsonDocument.Parse(await guest1AfterUnfollow.Content.ReadAsStringAsync()).RootElement.GetProperty("hasLockedWishlist").GetBoolean());
    }

    [Fact]
    public async Task TimedPerProfileReservation_EnforcesBoundsSinglePerProfileAndTwoDayFollowUpWorkflow()
    {
        using var ownerClient = _factory.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = true });
        using var guest1Client = _factory.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = true });
        using var guest2Client = _factory.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = true });

        await ownerClient.PostAsJsonAsync("/api/v1/auth/login", new { identifier = "wlowner", password = "Pass123!" });
        await guest1Client.PostAsJsonAsync("/api/v1/auth/login", new { identifier = "guest1", password = "Pass123!" });
        await guest2Client.PostAsJsonAsync("/api/v1/auth/login", new { identifier = "guest2", password = "Pass123!" });

        // 0. Non-follower sees hasLockedWishlist=false when owner has no followers items yet
        var emptyProfileRes = await guest1Client.GetAsync($"/api/v1/users/{_ownerId}");
        Assert.Equal(HttpStatusCode.OK, emptyProfileRes.StatusCode);
        Assert.False(JsonDocument.Parse(await emptyProfileRes.Content.ReadAsStringAsync()).RootElement.GetProperty("hasLockedWishlist").GetBoolean());

        // Establish follower access on both owner and guest2 profiles for guest1
        await guest1Client.PostAsJsonAsync($"/api/v1/users/{_ownerId}/follow", new FollowRequest(true));
        await guest1Client.PostAsJsonAsync($"/api/v1/users/{_guest2Id}/follow", new FollowRequest(true));
        await ownerClient.PostAsync($"/api/v1/profile/follow-requests/{_guest1Id}/accept", null);
        await guest2Client.PostAsync($"/api/v1/profile/follow-requests/{_guest1Id}/accept", null);

        // Upload image for itemA so owner confirmation cleanup on disk can be verified
        var pngBytes = new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0x09, 0x08 };
        using var form = new MultipartFormDataContent();
        var fileContent = new ByteArrayContent(pngBytes);
        fileContent.Headers.ContentType = new MediaTypeHeaderValue("image/png");
        form.Add(fileContent, "file", "followup-gift.png");
        var uploadRes = await ownerClient.PostAsync("/api/v1/wishlist/upload-image", form);
        Assert.Equal(HttpStatusCode.OK, uploadRes.StatusCode);
        var giftImageUrl = JsonDocument.Parse(await uploadRes.Content.ReadAsStringAsync()).RootElement.GetProperty("url").GetString()!;
        var giftImagePath = Path.Combine(
            _uploadsDir,
            giftImageUrl["/uploads/".Length..].Replace('/', Path.DirectorySeparatorChar));
        Assert.True(File.Exists(giftImagePath));

        // Create two items for owner (one in followers, one in close_friends) and one for guest2
        var itemARes = await ownerClient.PostAsJsonAsync($"/api/v1/users/{_ownerId}/wishlist",
            new CreateWishlistItemRequest("Watch", null, null, 2500000, giftImageUrl, Visibility: "followers"));
        Assert.Equal(HttpStatusCode.Created, itemARes.StatusCode);
        var itemAId = JsonDocument.Parse(await itemARes.Content.ReadAsStringAsync()).RootElement.GetProperty("id").GetGuid();

        var itemBRes = await ownerClient.PostAsJsonAsync($"/api/v1/users/{_ownerId}/wishlist",
            new CreateWishlistItemRequest("Perfume", null, null, 1800000, null, Visibility: "close_friends"));
        Assert.Equal(HttpStatusCode.Created, itemBRes.StatusCode);
        var itemBId = JsonDocument.Parse(await itemBRes.Content.ReadAsStringAsync()).RootElement.GetProperty("id").GetGuid();

        await ownerClient.PostAsync($"/api/v1/profile/wishlists/close-friends/{_guest1Id}", null);

        var g2ItemRes = await guest2Client.PostAsJsonAsync($"/api/v1/users/{_guest2Id}/wishlist",
            new CreateWishlistItemRequest("Mug", null, null, 400000, null, Visibility: "followers"));
        Assert.Equal(HttpStatusCode.Created, g2ItemRes.StatusCode);
        var g2ItemId = JsonDocument.Parse(await g2ItemRes.Content.ReadAsStringAsync()).RootElement.GetProperty("id").GetGuid();

        var todayTehran = DateOnly.FromDateTime(ReminderScheduleSelector.ToTehranDateTime(DateTimeOffset.UtcNow));

        // Date validation: missing, yesterday, and >1 year rejected with 400 BadRequest
        var missingDate = await guest1Client.PostAsJsonAsync($"/api/v1/users/{_ownerId}/wishlist/{itemAId}/reserve",
            new ReserveWishlistItemRequest(true, null));
        Assert.Equal(HttpStatusCode.BadRequest, missingDate.StatusCode);

        var pastDate = await guest1Client.PostAsJsonAsync($"/api/v1/users/{_ownerId}/wishlist/{itemAId}/reserve",
            new ReserveWishlistItemRequest(true, todayTehran.AddDays(-1)));
        Assert.Equal(HttpStatusCode.BadRequest, pastDate.StatusCode);

        var tooFarDate = await guest1Client.PostAsJsonAsync($"/api/v1/users/{_ownerId}/wishlist/{itemAId}/reserve",
            new ReserveWishlistItemRequest(true, todayTehran.AddYears(1).AddDays(1)));
        Assert.Equal(HttpStatusCode.BadRequest, tooFarDate.StatusCode);

        // Max boundary (+1 year) succeeds, then date update succeeds
        var maxDate = todayTehran.AddYears(1);
        var reserveA = await guest1Client.PostAsJsonAsync($"/api/v1/users/{_ownerId}/wishlist/{itemAId}/reserve",
            new ReserveWishlistItemRequest(true, maxDate));
        Assert.Equal(HttpStatusCode.OK, reserveA.StatusCode);

        var editedDate = todayTehran.AddDays(3);
        var editDateRes = await guest1Client.PostAsJsonAsync($"/api/v1/users/{_ownerId}/wishlist/{itemAId}/reserve",
            new ReserveWishlistItemRequest(true, editedDate));
        Assert.Equal(HttpStatusCode.OK, editDateRes.StatusCode);
        var editDateJson = JsonDocument.Parse(await editDateRes.Content.ReadAsStringAsync()).RootElement;
        Assert.Equal(editedDate.ToString("yyyy-MM-dd"), editDateJson.GetProperty("reservationDate").GetString());

        // Owner never sees reservationDate or isReserved
        var ownerItemDetail = await ownerClient.GetAsync($"/api/v1/users/{_ownerId}/wishlist/{itemAId}");
        var ownerItemJson = JsonDocument.Parse(await ownerItemDetail.Content.ReadAsStringAsync()).RootElement.GetProperty("item");
        Assert.False(ownerItemJson.GetProperty("isReserved").GetBoolean());
        Assert.Equal(JsonValueKind.Null, ownerItemJson.GetProperty("reservationDate").ValueKind);

        // Guest1 sees targetDate on /profile/reserved
        var reservedSummary = await guest1Client.GetAsync("/api/v1/profile/reserved");
        var reservedArr = JsonDocument.Parse(await reservedSummary.Content.ReadAsStringAsync()).RootElement;
        Assert.Equal(editedDate.ToString("yyyy-MM-dd"), reservedArr[0].GetProperty("targetDate").GetString());

        // Per-profile restriction: Guest1 cannot reserve second item on Owner (close_friends) -> 409 Conflict
        var secondOnSameProfile = await guest1Client.PostAsJsonAsync($"/api/v1/users/{_ownerId}/wishlist/{itemBId}/reserve",
            new ReserveWishlistItemRequest(true, todayTehran.AddDays(2)));
        Assert.Equal(HttpStatusCode.Conflict, secondOnSameProfile.StatusCode);

        // Guest1 CAN still reserve an item on a different profile (Guest2)
        var reserveOtherProfile = await guest1Client.PostAsJsonAsync($"/api/v1/users/{_guest2Id}/wishlist/{g2ItemId}/reserve",
            new ReserveWishlistItemRequest(true, todayTehran.AddDays(20)));
        Assert.Equal(HttpStatusCode.OK, reserveOtherProfile.StatusCode);

        // Before TargetDate + 2 days -> Hangfire job does NOT expire reservation
        using (var scope = _factory.Services.CreateScope())
        {
            var job = scope.ServiceProvider.GetRequiredService<ReservationFollowUpJob>();
            var oneDayAfter = new DateTimeOffset(editedDate.AddDays(1).ToDateTime(new TimeOnly(18, 0)), TimeSpan.Zero);
            await job.ExecuteAsync(oneDayAfter);
        }

        // Still active so second reservation on owner still conflicts
        var stillBlocked = await guest1Client.PostAsJsonAsync($"/api/v1/users/{_ownerId}/wishlist/{itemBId}/reserve",
            new ReserveWishlistItemRequest(true, todayTehran.AddDays(10)));
        Assert.Equal(HttpStatusCode.Conflict, stillBlocked.StatusCode);

        // At TargetDate + 2 days after 21:00 Tehran (18:00 UTC) -> job expires reservation & notifies both parties
        using (var scope = _factory.Services.CreateScope())
        {
            var job = scope.ServiceProvider.GetRequiredService<ReservationFollowUpJob>();
            var twoDaysAfter = new DateTimeOffset(editedDate.AddDays(2).ToDateTime(new TimeOnly(18, 0)), TimeSpan.Zero);
            await job.ExecuteAsync(twoDaysAfter);
            // Second execution at same timestamp is idempotent
            await job.ExecuteAsync(twoDaysAfter);
        }

        // Per-profile slot is now free: Guest1 can reserve itemB on Owner!
        var reserveBAfterExpiry = await guest1Client.PostAsJsonAsync($"/api/v1/users/{_ownerId}/wishlist/{itemBId}/reserve",
            new ReserveWishlistItemRequest(true, todayTehran.AddDays(10)));
        Assert.Equal(HttpStatusCode.OK, reserveBAfterExpiry.StatusCode);

        // Reserver (Guest1) receives follow-up notification naming owner & gift
        var g1NotifsRes = await guest1Client.GetAsync("/api/v1/notifications");
        Assert.Equal(HttpStatusCode.OK, g1NotifsRes.StatusCode);
        var g1FollowUp = JsonDocument.Parse(await g1NotifsRes.Content.ReadAsStringAsync()).RootElement
            .EnumerateArray()
            .FirstOrDefault(n => n.GetProperty("actionKind").GetString() == "reservation_reserver_followup");
        Assert.NotEqual(JsonValueKind.Undefined, g1FollowUp.ValueKind);
        var g1FollowUpId = g1FollowUp.GetProperty("id").GetGuid();
        Assert.Equal(_ownerId, g1FollowUp.GetProperty("user").GetProperty("id").GetGuid());
        Assert.Equal(itemAId, g1FollowUp.GetProperty("gift").GetProperty("id").GetGuid());

        // Owner receives follow-up notification with complete anonymity (user == null!)
        var ownerNotifsRes = await ownerClient.GetAsync("/api/v1/notifications");
        Assert.Equal(HttpStatusCode.OK, ownerNotifsRes.StatusCode);
        var ownerFollowUp = JsonDocument.Parse(await ownerNotifsRes.Content.ReadAsStringAsync()).RootElement
            .EnumerateArray()
            .FirstOrDefault(n => n.GetProperty("actionKind").GetString() == "reservation_owner_followup");
        Assert.NotEqual(JsonValueKind.Undefined, ownerFollowUp.ValueKind);
        var ownerFollowUpId = ownerFollowUp.GetProperty("id").GetGuid();
        Assert.Equal(JsonValueKind.Null, ownerFollowUp.GetProperty("user").ValueKind);
        Assert.Equal(itemAId, ownerFollowUp.GetProperty("gift").GetProperty("id").GetGuid());

        // Reserver answers "no" -> recorded, idempotency check prevents second response (409), item remains in wishlist
        var reserverNo = await guest1Client.PostAsJsonAsync($"/api/v1/notifications/{g1FollowUpId}/reservation-response", new { answer = "no" });
        Assert.Equal(HttpStatusCode.OK, reserverNo.StatusCode);
        var reserverRepeat = await guest1Client.PostAsJsonAsync($"/api/v1/notifications/{g1FollowUpId}/reservation-response", new { answer = "yes" });
        Assert.Equal(HttpStatusCode.Conflict, reserverRepeat.StatusCode);

        var stillExists = await ownerClient.GetAsync($"/api/v1/users/{_ownerId}/wishlist/{itemAId}");
        Assert.Equal(HttpStatusCode.OK, stillExists.StatusCode);

        // Owner answers "yes" -> gift item is deleted from wishlist and orphaned uploaded image is removed from disk
        var ownerYes = await ownerClient.PostAsJsonAsync($"/api/v1/notifications/{ownerFollowUpId}/reservation-response", new { answer = "yes" });
        Assert.Equal(HttpStatusCode.OK, ownerYes.StatusCode);
        var ownerYesJson = JsonDocument.Parse(await ownerYes.Content.ReadAsStringAsync()).RootElement;
        Assert.Equal("yes", ownerYesJson.GetProperty("notification").GetProperty("actionResponse").GetString());
        Assert.True(ownerYesJson.GetProperty("notification").GetProperty("isRead").GetBoolean());

        var afterDeleteItem = await ownerClient.GetAsync($"/api/v1/users/{_ownerId}/wishlist/{itemAId}");
        Assert.Equal(HttpStatusCode.NotFound, afterDeleteItem.StatusCode);
        Assert.False(File.Exists(giftImagePath));

        // Notification remains in history with actionResponse="yes" and gift=null (SetNull)
        var ownerNotifsAfterRes = await ownerClient.GetAsync("/api/v1/notifications");
        Assert.Equal(HttpStatusCode.OK, ownerNotifsAfterRes.StatusCode);
        var ownerFollowUpAfter = JsonDocument.Parse(await ownerNotifsAfterRes.Content.ReadAsStringAsync()).RootElement
            .EnumerateArray()
            .First(n => n.GetProperty("id").GetGuid() == ownerFollowUpId);
        Assert.Equal("yes", ownerFollowUpAfter.GetProperty("actionResponse").GetString());
        Assert.Equal(JsonValueKind.Null, ownerFollowUpAfter.GetProperty("gift").ValueKind);
    }

    [Fact]
    public async Task PreviewWishlistLink_RequiresAuthAndBlocksUnsafeUrls()
    {
        using var anonClient = _factory.CreateClient();
        var anonRes = await anonClient.PostAsJsonAsync("/api/v1/wishlist/preview-link", new PreviewWishlistLinkRequest("https://example.com"));
        Assert.Equal(HttpStatusCode.Unauthorized, anonRes.StatusCode);

        using var authClient = _factory.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = true });
        await authClient.PostAsJsonAsync("/api/v1/auth/login", new { identifier = "wlowner", password = "Pass123!" });

        var loopbackRes = await authClient.PostAsJsonAsync("/api/v1/wishlist/preview-link", new PreviewWishlistLinkRequest("http://127.0.0.1:8080/health"));
        Assert.Equal(HttpStatusCode.BadRequest, loopbackRes.StatusCode);

        var badSchemeRes = await authClient.PostAsJsonAsync("/api/v1/wishlist/preview-link", new PreviewWishlistLinkRequest("ftp://example.com/file"));
        Assert.Equal(HttpStatusCode.BadRequest, badSchemeRes.StatusCode);
    }

    [Fact]
    public async Task PublicMainWishlist_AllowsGuestAndNonFollowerView_HidesReservationFromGuest_BlocksCloseFriendsPublic()
    {
        using var ownerClient = _factory.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = true });
        using var nonFollowerClient = _factory.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = true });
        using var anonClient = _factory.CreateClient();

        await ownerClient.PostAsJsonAsync("/api/v1/auth/login", new { identifier = "wlowner", password = "Pass123!" });
        await nonFollowerClient.PostAsJsonAsync("/api/v1/auth/login", new { identifier = "guest2", password = "Pass123!" });

        // CloseFriends wishlist cannot be made public
        var cfPublicAttempt = await ownerClient.PatchAsJsonAsync("/api/v1/profile/wishlists/close_friends/privacy",
            new UpdateWishlistPrivacyRequest(true));
        Assert.Equal(HttpStatusCode.BadRequest, cfPublicAttempt.StatusCode);

        // Create one item in main (followers) list and one item in close_friends list
        var itemRes = await ownerClient.PostAsJsonAsync($"/api/v1/users/{_ownerId}/wishlist",
            new CreateWishlistItemRequest("Public Lamp", null, null, 750000, null, Visibility: "followers"));
        Assert.Equal(HttpStatusCode.Created, itemRes.StatusCode);
        var itemId = JsonDocument.Parse(await itemRes.Content.ReadAsStringAsync()).RootElement.GetProperty("id").GetGuid();

        var cfItemRes = await ownerClient.PostAsJsonAsync($"/api/v1/users/{_ownerId}/wishlist",
            new CreateWishlistItemRequest("Private Diary", null, null, 350000, null, Visibility: "close_friends"));
        Assert.Equal(HttpStatusCode.Created, cfItemRes.StatusCode);
        var cfItemId = JsonDocument.Parse(await cfItemRes.Content.ReadAsStringAsync()).RootElement.GetProperty("id").GetGuid();

        // Private by default: anon gets 401 on list/item and hasLockedWishlist=true on profile; non-follower gets 403
        Assert.Equal(HttpStatusCode.Unauthorized, (await anonClient.GetAsync($"/api/v1/users/{_ownerId}/wishlist")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await anonClient.GetAsync($"/api/v1/users/{_ownerId}/wishlist/{itemId}")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await nonFollowerClient.GetAsync($"/api/v1/users/{_ownerId}/wishlist")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await nonFollowerClient.GetAsync($"/api/v1/users/{_ownerId}/wishlist/{itemId}")).StatusCode);

        var lockedProfile = JsonDocument.Parse(await (await anonClient.GetAsync($"/api/v1/users/{_ownerId}")).Content.ReadAsStringAsync()).RootElement;
        Assert.True(lockedProfile.GetProperty("hasLockedWishlist").GetBoolean());
        Assert.Equal(0, lockedProfile.GetProperty("wishlists").GetArrayLength());

        // Owner toggles main wishlist to public
        var makePublicRes = await ownerClient.PatchAsJsonAsync("/api/v1/profile/wishlists/followers/privacy",
            new UpdateWishlistPrivacyRequest(true));
        Assert.Equal(HttpStatusCode.OK, makePublicRes.StatusCode);
        Assert.True(JsonDocument.Parse(await makePublicRes.Content.ReadAsStringAsync()).RootElement.GetProperty("isPublic").GetBoolean());

        // Non-follower can view AND reserve item on public wishlist
        var nfListRes = await nonFollowerClient.GetAsync($"/api/v1/users/{_ownerId}/wishlist");
        Assert.Equal(HttpStatusCode.OK, nfListRes.StatusCode);
        Assert.True(JsonDocument.Parse(await nfListRes.Content.ReadAsStringAsync()).RootElement.GetProperty("isPublic").GetBoolean());

        var targetDate = DateOnly.FromDateTime(ReminderScheduleSelector.ToTehranDateTime(DateTimeOffset.UtcNow)).AddDays(5);
        var nfReserveRes = await nonFollowerClient.PostAsJsonAsync(
            $"/api/v1/users/{_ownerId}/wishlist/{itemId}/reserve",
            new ReserveWishlistItemRequest(true, targetDate));
        Assert.Equal(HttpStatusCode.OK, nfReserveRes.StatusCode);
        var nfReserveJson = JsonDocument.Parse(await nfReserveRes.Content.ReadAsStringAsync()).RootElement;
        Assert.True(nfReserveJson.GetProperty("isReserved").GetBoolean());
        Assert.True(nfReserveJson.GetProperty("reservedByMe").GetBoolean());

        // Unauthenticated guest can view profile, list, and item, and MUST NOT see reservation status (no incognito spoiler)
        var anonProfileRes = await anonClient.GetAsync($"/api/v1/users/{_ownerId}");
        Assert.Equal(HttpStatusCode.OK, anonProfileRes.StatusCode);
        var anonProfileJson = JsonDocument.Parse(await anonProfileRes.Content.ReadAsStringAsync()).RootElement;
        Assert.False(anonProfileJson.GetProperty("hasLockedWishlist").GetBoolean());
        Assert.Equal(1, anonProfileJson.GetProperty("wishlists").GetArrayLength());
        Assert.True(anonProfileJson.GetProperty("wishlists")[0].GetProperty("isPublic").GetBoolean());
        Assert.False(anonProfileJson.GetProperty("wishlists")[0].GetProperty("items")[0].GetProperty("isReserved").GetBoolean());

        var anonListRes = await anonClient.GetAsync($"/api/v1/users/{_ownerId}/wishlist");
        Assert.Equal(HttpStatusCode.OK, anonListRes.StatusCode);
        var anonListJson = JsonDocument.Parse(await anonListRes.Content.ReadAsStringAsync()).RootElement;
        Assert.True(anonListJson.GetProperty("isPublic").GetBoolean());
        Assert.False(anonListJson.GetProperty("items")[0].GetProperty("isReserved").GetBoolean());

        var anonItemRes = await anonClient.GetAsync($"/api/v1/users/{_ownerId}/wishlist/{itemId}");
        Assert.Equal(HttpStatusCode.OK, anonItemRes.StatusCode);
        var anonItemJson = JsonDocument.Parse(await anonItemRes.Content.ReadAsStringAsync()).RootElement;
        Assert.True(anonItemJson.GetProperty("isPublic").GetBoolean());
        Assert.False(anonItemJson.GetProperty("item").GetProperty("isReserved").GetBoolean());

        // Unauthenticated guest attempting to reserve gets 401
        var anonReserveRes = await anonClient.PostAsJsonAsync(
            $"/api/v1/users/{_ownerId}/wishlist/{itemId}/reserve",
            new ReserveWishlistItemRequest(true, targetDate));
        Assert.Equal(HttpStatusCode.Unauthorized, anonReserveRes.StatusCode);

        // CloseFriends remains private even when followers list is public
        Assert.Equal(HttpStatusCode.Unauthorized, (await anonClient.GetAsync($"/api/v1/users/{_ownerId}/wishlist?visibility=close_friends")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await anonClient.GetAsync($"/api/v1/users/{_ownerId}/wishlist/{cfItemId}")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await nonFollowerClient.GetAsync($"/api/v1/users/{_ownerId}/wishlist?visibility=close_friends")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await nonFollowerClient.GetAsync($"/api/v1/users/{_ownerId}/wishlist/{cfItemId}")).StatusCode);

        // Owner toggles main wishlist back to private
        var makePrivateRes = await ownerClient.PatchAsJsonAsync("/api/v1/profile/wishlists/followers/privacy",
            new UpdateWishlistPrivacyRequest(false));
        Assert.Equal(HttpStatusCode.OK, makePrivateRes.StatusCode);
        Assert.False(JsonDocument.Parse(await makePrivateRes.Content.ReadAsStringAsync()).RootElement.GetProperty("isPublic").GetBoolean());

        Assert.Equal(HttpStatusCode.Unauthorized, (await anonClient.GetAsync($"/api/v1/users/{_ownerId}/wishlist")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await nonFollowerClient.GetAsync($"/api/v1/users/{_ownerId}/wishlist")).StatusCode);
        var relockedProfile = JsonDocument.Parse(await (await anonClient.GetAsync($"/api/v1/users/{_ownerId}")).Content.ReadAsStringAsync()).RootElement;
        Assert.True(relockedProfile.GetProperty("hasLockedWishlist").GetBoolean());
    }
}
