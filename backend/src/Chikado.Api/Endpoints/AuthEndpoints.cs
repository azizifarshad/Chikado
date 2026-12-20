using System.Net;
using System.Security.Claims;
using Chikado.Application.Auth.Contracts;
using Chikado.Application.Auth.Interfaces;
using Chikado.Infrastructure.Auth.Options;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace Chikado.Api.Endpoints;

public static class AuthEndpoints
{
    public const string AccessTokenCookieName = "chikado_access_token";
    public const string RefreshTokenCookieName = "chikado_refresh_token";
    private const string LegacyRefreshCookiePath = "/api/v1/auth";

    public static IEndpointRouteBuilder MapAuthEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/v1/auth").WithTags("Auth");

        group.MapPost("/register", async (
            [FromBody] RegisterRequest request,
            IAuthService authService,
            CancellationToken ct) =>
        {
            var result = await authService.RegisterAsync(request, ct);
            return ToActionResult(result);
        });

        group.MapPost("/verify-otp", async (
            [FromBody] VerifyOtpRequest request,
            IAuthService authService,
            HttpContext httpContext,
            IHostEnvironment environment,
            CancellationToken ct) =>
        {
            var result = await authService.VerifyRegistrationOtpAsync(request, ct);
            if (result.Succeeded && result.Tokens is not null)
            {
                SetAuthCookies(httpContext, result.Tokens, environment);
            }
            return ToActionResult(result);
        });

        group.MapPost("/send-otp", async (
            [FromBody] SendOtpRequest request,
            IAuthService authService,
            CancellationToken ct) =>
        {
            var result = await authService.SendOtpAsync(request, ct);
            return ToActionResult(result);
        });

        group.MapPost("/login", async (
            [FromBody] LoginWithPasswordRequest request,
            IAuthService authService,
            HttpContext httpContext,
            IHostEnvironment environment,
            CancellationToken ct) =>
        {
            var result = await authService.LoginWithPasswordAsync(request, ct);
            if (result.Succeeded && result.Tokens is not null)
            {
                SetAuthCookies(httpContext, result.Tokens, environment);
            }
            return ToActionResult(result);
        });

        group.MapPost("/login-otp", async (
            [FromBody] LoginWithOtpRequest request,
            IAuthService authService,
            HttpContext httpContext,
            IHostEnvironment environment,
            CancellationToken ct) =>
        {
            var result = await authService.LoginWithOtpAsync(request, ct);
            if (result.Succeeded && result.Tokens is not null)
            {
                SetAuthCookies(httpContext, result.Tokens, environment);
            }
            return ToActionResult(result);
        });

        group.MapPost("/refresh", async (
            IAuthService authService,
            HttpContext httpContext,
            IHostEnvironment environment,
            CancellationToken ct) =>
        {
            var candidates = ExtractRefreshTokenCandidates(httpContext.Request);
            if (candidates.Count == 0)
            {
                return ToActionResult(await authService.RefreshSessionAsync(null, ct));
            }

            AuthOperationResult? lastResult = null;
            foreach (var candidate in candidates)
            {
                var result = await authService.RefreshSessionAsync(candidate, ct);
                if (result.Succeeded && result.Tokens is not null)
                {
                    SetAuthCookies(httpContext, result.Tokens, environment);
                    return ToActionResult(result);
                }

                lastResult = result;
            }

            return ToActionResult(lastResult!);
        });

        group.MapPost("/logout", async (
            IAuthService authService,
            HttpContext httpContext,
            IHostEnvironment environment,
            CancellationToken ct) =>
        {
            foreach (var token in ExtractRefreshTokenCandidates(httpContext.Request))
            {
                await authService.LogoutAsync(token, ct);
            }
            ClearAuthCookies(httpContext, environment);
            return Results.Ok(new { success = true, message = "Signed out successfully." });
        });

        group.MapPost("/reset-password", async (
            [FromBody] ResetPasswordRequest request,
            IAuthService authService,
            CancellationToken ct) =>
        {
            var result = await authService.ResetPasswordAsync(request, ct);
            return ToActionResult(result);
        });

        group.MapGet("/me", async (
            ClaimsPrincipal principal,
            IAuthService authService,
            CancellationToken ct) =>
        {
            var sub = principal.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!Guid.TryParse(sub, out var userId))
            {
                return Results.Unauthorized();
            }

            var user = await authService.GetCurrentUserAsync(userId, ct);
            return user is null ? Results.Unauthorized() : Results.Ok(user);
        }).RequireAuthorization();

        return endpoints;
    }

    internal static IResult ToActionResult(AuthOperationResult result)
    {
        var payload = new
        {
            success = result.Succeeded,
            message = result.Message,
            user = result.User
        };

        return result.StatusCode switch
        {
            200 => Results.Ok(payload),
            201 => Results.Created(string.Empty, payload),
            400 => Results.BadRequest(payload),
            401 => Results.Json(payload, statusCode: StatusCodes.Status401Unauthorized),
            403 => Results.Json(payload, statusCode: StatusCodes.Status403Forbidden),
            404 => Results.NotFound(payload),
            409 => Results.Conflict(payload),
            429 => Results.Json(payload, statusCode: StatusCodes.Status429TooManyRequests),
            _ => Results.Json(payload, statusCode: result.StatusCode)
        };
    }

    public static string? NormalizeCookieDomain(string? rawDomain)
    {
        if (string.IsNullOrWhiteSpace(rawDomain))
        {
            return null;
        }

        var trimmed = rawDomain.Trim();
        var bare = trimmed.TrimStart('.');
        if (string.IsNullOrWhiteSpace(bare)
            || string.Equals(bare, "localhost", StringComparison.OrdinalIgnoreCase)
            || IPAddress.TryParse(bare, out _)
            || !bare.Contains('.', StringComparison.Ordinal))
        {
            return null;
        }

        return $".{bare}";
    }

    internal static string? ResolveCookieDomain(HttpContext context)
    {
        var configured = context.RequestServices
            .GetService<IOptions<JwtOptions>>()?
            .Value
            .CookieDomain;

        return NormalizeCookieDomain(configured);
    }

    internal static void SetAuthCookies(HttpContext context, SessionTokens tokens, IHostEnvironment environment)
    {
        var isSecure = !environment.IsDevelopment() && !environment.IsEnvironment("Testing");
        var cookieDomain = ResolveCookieDomain(context);

        // Expire any legacy host-only or narrow-path cookies BEFORE setting the current cookies
        // so stale host-only cookies from earlier logins cannot shadow shared subdomain cookies.
        if (!string.IsNullOrEmpty(cookieDomain))
        {
            AppendExpiredCookieHeader(context.Response, AccessTokenCookieName, "/", isSecure);
            AppendExpiredCookieHeader(context.Response, RefreshTokenCookieName, "/", isSecure);
            AppendExpiredCookieHeader(context.Response, RefreshTokenCookieName, LegacyRefreshCookiePath, isSecure, cookieDomain);
        }

        AppendExpiredCookieHeader(context.Response, RefreshTokenCookieName, LegacyRefreshCookiePath, isSecure);

        context.Response.Cookies.Append(AccessTokenCookieName, tokens.AccessToken, new CookieOptions
        {
            HttpOnly = true,
            Secure = isSecure,
            SameSite = SameSiteMode.Lax,
            IsEssential = true,
            Expires = tokens.AccessTokenExpiresAt,
            Path = "/",
            Domain = cookieDomain
        });

        context.Response.Cookies.Append(RefreshTokenCookieName, tokens.RefreshToken, new CookieOptions
        {
            HttpOnly = true,
            Secure = isSecure,
            SameSite = SameSiteMode.Lax,
            IsEssential = true,
            Expires = tokens.RefreshTokenExpiresAt,
            Path = "/",
            Domain = cookieDomain
        });
    }

    private static void ClearAuthCookies(HttpContext context, IHostEnvironment environment)
    {
        var isSecure = !environment.IsDevelopment() && !environment.IsEnvironment("Testing");
        var cookieDomain = ResolveCookieDomain(context);

        context.Response.Cookies.Delete(AccessTokenCookieName, new CookieOptions
        {
            HttpOnly = true,
            Secure = isSecure,
            SameSite = SameSiteMode.Lax,
            Path = "/"
        });

        context.Response.Cookies.Delete(RefreshTokenCookieName, new CookieOptions
        {
            HttpOnly = true,
            Secure = isSecure,
            SameSite = SameSiteMode.Lax,
            Path = "/"
        });

        if (!string.IsNullOrEmpty(cookieDomain))
        {
            context.Response.Cookies.Delete(AccessTokenCookieName, new CookieOptions
            {
                HttpOnly = true,
                Secure = isSecure,
                SameSite = SameSiteMode.Lax,
                Path = "/",
                Domain = cookieDomain
            });

            context.Response.Cookies.Delete(RefreshTokenCookieName, new CookieOptions
            {
                HttpOnly = true,
                Secure = isSecure,
                SameSite = SameSiteMode.Lax,
                Path = "/",
                Domain = cookieDomain
            });

            AppendExpiredCookieHeader(context.Response, RefreshTokenCookieName, LegacyRefreshCookiePath, isSecure, cookieDomain);
        }

        AppendExpiredCookieHeader(context.Response, RefreshTokenCookieName, LegacyRefreshCookiePath, isSecure);
    }

    private static void AppendExpiredCookieHeader(
        HttpResponse response,
        string cookieName,
        string path,
        bool isSecure,
        string? domain = null)
    {
        var secureFlag = isSecure ? "; Secure" : string.Empty;
        var domainFlag = string.IsNullOrEmpty(domain) ? string.Empty : $"; Domain={domain}";
        response.Headers.Append(
            "Set-Cookie",
            $"{cookieName}=; Expires=Thu, 01 Jan 1970 00:00:00 GMT; Max-Age=0; Path={path}{domainFlag}; SameSite=Lax; HttpOnly{secureFlag}");
    }

    private static List<string> ExtractRefreshTokenCandidates(HttpRequest request)
    {
        var candidates = new List<string>();
        var rawCookieHeaders = request.Headers.Cookie;
        if (!Microsoft.Extensions.Primitives.StringValues.IsNullOrEmpty(rawCookieHeaders)
            && Microsoft.Net.Http.Headers.CookieHeaderValue.TryParseList(rawCookieHeaders, out var parsedCookies))
        {
            // Browsers order longest-path cookies first (/api/v1/auth before /), so check newest/root-scoped values first.
            foreach (var cookie in parsedCookies)
            {
                if (!string.Equals(cookie.Name.Value, RefreshTokenCookieName, StringComparison.Ordinal))
                {
                    continue;
                }

                var decoded = Uri.UnescapeDataString(cookie.Value.Value ?? string.Empty);
                if (!string.IsNullOrWhiteSpace(decoded) && !candidates.Contains(decoded, StringComparer.Ordinal))
                {
                    candidates.Add(decoded);
                }
            }

            if (candidates.Count > 1)
            {
                candidates.Reverse();
                return candidates;
            }
        }

        if (candidates.Count == 0
            && request.Cookies.TryGetValue(RefreshTokenCookieName, out var fallback)
            && !string.IsNullOrWhiteSpace(fallback))
        {
            candidates.Add(fallback);
        }

        return candidates;
    }
}
