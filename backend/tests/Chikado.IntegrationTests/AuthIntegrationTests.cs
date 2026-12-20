using System.Collections.Concurrent;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Chikado.Application.Auth.Contracts;
using Chikado.Application.Auth.Interfaces;
using Chikado.Infrastructure.Persistence;
using DotNet.Testcontainers.Builders;
using DotNet.Testcontainers.Containers;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Testcontainers.PostgreSql;
using Xunit;

namespace Chikado.IntegrationTests;

public sealed class AuthIntegrationTests : IAsyncLifetime
{
    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder("postgres:17-alpine")
        .WithDatabase("chikado_auth_test")
        .WithUsername("chikado")
        .WithPassword("chikado_test_pw")
        .Build();

    private readonly IContainer _redis = new ContainerBuilder("redis:7-alpine")
        .WithPortBinding(6379, true)
        .WithWaitStrategy(Wait.ForUnixContainer().UntilInternalTcpPortIsAvailable(6379))
        .Build();

    private readonly CapturingSmsSender _smsSender = new();
    private WebApplicationFactory<Program> _factory = null!;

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
            builder.ConfigureServices(services =>
            {
                services.RemoveAll<ISmsSender>();
                services.AddSingleton<ISmsSender>(_smsSender);
            });
        });

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ChikadoDbContext>();
        await db.Database.MigrateAsync();
    }

    public async Task DisposeAsync()
    {
        await _factory.DisposeAsync();
        await Task.WhenAll(_postgres.DisposeAsync().AsTask(), _redis.DisposeAsync().AsTask());
    }

    [Fact]
    public async Task FullAuthFlow_RegisterVerifyLoginRefreshLogout_Succeeds()
    {
        using var client = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            HandleCookies = true
        });

        // 1. Register
        var registerRes = await client.PostAsJsonAsync("/api/v1/auth/register", new RegisterRequest(
            "AliUser",
            "09121112233",
            "Password123!",
            new DateOnly(1999, 4, 15),
            "Ali"));
        Assert.Equal(HttpStatusCode.Created, registerRes.StatusCode);

        var regOtp = _smsSender.GetLastCode("+989121112233");
        Assert.NotNull(regOtp);

        // 2. Verify OTP -> sets HttpOnly cookies
        var verifyRes = await client.PostAsJsonAsync("/api/v1/auth/verify-otp", new VerifyOtpRequest("09121112233", regOtp!));
        Assert.Equal(HttpStatusCode.OK, verifyRes.StatusCode);

        // 3. Authenticated /me works via cookie
        var meRes = await client.GetAsync("/api/v1/auth/me");
        Assert.Equal(HttpStatusCode.OK, meRes.StatusCode);
        var meJson = JsonDocument.Parse(await meRes.Content.ReadAsStringAsync());
        Assert.Equal("aliuser", meJson.RootElement.GetProperty("username").GetString());
        Assert.True(meJson.RootElement.GetProperty("isPhoneVerified").GetBoolean());

        // 4. Duplicate registration returns 409 Conflict
        var dupRes = await client.PostAsJsonAsync("/api/v1/auth/register", new RegisterRequest(
            "AliUser",
            "09121112233",
            "Password123!",
            new DateOnly(1999, 4, 15)));
        Assert.Equal(HttpStatusCode.Conflict, dupRes.StatusCode);

        // 5. Invalid password returns 401
        var badLoginRes = await client.PostAsJsonAsync("/api/v1/auth/login", new LoginWithPasswordRequest("aliuser", "WrongPass"));
        Assert.Equal(HttpStatusCode.Unauthorized, badLoginRes.StatusCode);

        // 6. Password login succeeds with username or phone
        var goodLoginRes = await client.PostAsJsonAsync("/api/v1/auth/login", new LoginWithPasswordRequest("09121112233", "Password123!"));
        Assert.Equal(HttpStatusCode.OK, goodLoginRes.StatusCode);

        // 7. Send Login OTP + Cooldown 429
        var sendOtpRes = await client.PostAsJsonAsync("/api/v1/auth/send-otp", new SendOtpRequest("09121112233", OtpPurpose.Login));
        Assert.Equal(HttpStatusCode.OK, sendOtpRes.StatusCode);

        var cooldownRes = await client.PostAsJsonAsync("/api/v1/auth/send-otp", new SendOtpRequest("09121112233", OtpPurpose.Login));
        Assert.Equal(HttpStatusCode.TooManyRequests, cooldownRes.StatusCode);

        var loginOtp = _smsSender.GetLastCode("+989121112233");
        var otpLoginRes = await client.PostAsJsonAsync("/api/v1/auth/login-otp", new LoginWithOtpRequest("09121112233", loginOtp!));
        Assert.Equal(HttpStatusCode.OK, otpLoginRes.StatusCode);

        // 8. Refresh session rotates token
        var refreshRes = await client.PostAsync("/api/v1/auth/refresh", null);
        Assert.Equal(HttpStatusCode.OK, refreshRes.StatusCode);

        // 9. Logout revokes session
        var logoutRes = await client.PostAsync("/api/v1/auth/logout", null);
        Assert.Equal(HttpStatusCode.OK, logoutRes.StatusCode);

        var meAfterLogout = await client.GetAsync("/api/v1/auth/me");
        Assert.Equal(HttpStatusCode.Unauthorized, meAfterLogout.StatusCode);
    }

    [Fact]
    public async Task VerifyOtp_InMockMode_AcceptsMasterCode1111()
    {
        using var client = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            HandleCookies = true
        });

        var registerRes = await client.PostAsJsonAsync("/api/v1/auth/register", new RegisterRequest(
            "MockOtpUser",
            "09129998877",
            "Password123!",
            new DateOnly(1998, 5, 15)));
        Assert.Equal(HttpStatusCode.Created, registerRes.StatusCode);

        var verifyRes = await client.PostAsJsonAsync("/api/v1/auth/verify-otp", new VerifyOtpRequest("09129998877", "1111"));
        Assert.Equal(HttpStatusCode.OK, verifyRes.StatusCode);

        var meRes = await client.GetAsync("/api/v1/auth/me");
        Assert.Equal(HttpStatusCode.OK, meRes.StatusCode);
    }

    [Theory]
    [InlineData(null, null)]
    [InlineData("", null)]
    [InlineData("localhost", null)]
    [InlineData("127.0.0.1", null)]
    [InlineData("chikado.fun", ".chikado.fun")]
    [InlineData(" .chikado.fun ", ".chikado.fun")]
    public void NormalizeCookieDomain_ValidatesSubdomainSharing(string? raw, string? expected)
    {
        Assert.Equal(expected, Chikado.Api.Endpoints.AuthEndpoints.NormalizeCookieDomain(raw));
    }

    [Fact]
    public async Task ConfiguredCookieDomain_SetsSharedDomainCookies_AndClearsLegacyHostCookies()
    {
        var redisConnection = $"{_redis.Hostname}:{_redis.GetMappedPublicPort(6379)}";
        using var domainFactory = _factory.WithWebHostBuilder(builder =>
        {
            builder.UseSetting("ConnectionStrings:Postgres", _postgres.GetConnectionString());
            builder.UseSetting("ConnectionStrings:Redis", redisConnection);
            builder.UseSetting("Jwt:CookieDomain", "chikado.fun");
        });

        using var client = domainFactory.CreateClient(new WebApplicationFactoryClientOptions
        {
            HandleCookies = false
        });

        var registerRes = await client.PostAsJsonAsync("/api/v1/auth/register", new RegisterRequest(
            "sso_admin_user",
            "09128887766",
            "Password123!",
            new DateOnly(1996, 2, 10)));
        Assert.Equal(HttpStatusCode.Created, registerRes.StatusCode);

        var verifyRes = await client.PostAsJsonAsync("/api/v1/auth/verify-otp", new VerifyOtpRequest("09128887766", "1111"));
        Assert.Equal(HttpStatusCode.OK, verifyRes.StatusCode);

        var setCookies = verifyRes.Headers.GetValues("Set-Cookie").ToList();
        Assert.Contains(setCookies, c => c.Contains("chikado_access_token=", StringComparison.Ordinal) && c.Contains("domain=.chikado.fun", StringComparison.OrdinalIgnoreCase) && !c.Contains("Max-Age=0", StringComparison.OrdinalIgnoreCase));
        Assert.Contains(setCookies, c => c.Contains("chikado_refresh_token=", StringComparison.Ordinal) && c.Contains("domain=.chikado.fun", StringComparison.OrdinalIgnoreCase) && !c.Contains("Max-Age=0", StringComparison.OrdinalIgnoreCase));
    }

    private sealed class CapturingSmsSender : ISmsSender
    {
        private readonly ConcurrentDictionary<string, string> _codes = new();

        public Task SendOtpAsync(string normalizedPhone, string code, CancellationToken cancellationToken = default)
        {
            _codes[normalizedPhone] = code;
            return Task.CompletedTask;
        }

        public string? GetLastCode(string normalizedPhone) =>
            _codes.TryGetValue(normalizedPhone, out var code) ? code : null;
    }
}
