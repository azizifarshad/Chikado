using System.Security.Claims;
using Chikado.Application.Auth.Contracts;
using Chikado.Application.Auth.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace Chikado.Api.Endpoints;

public static class AuthEndpoints
{
    public const string AccessTokenCookieName = "chikado_access_token";
    public const string RefreshTokenCookieName = "chikado_refresh_token";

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
            var refreshToken = httpContext.Request.Cookies[RefreshTokenCookieName];
            var result = await authService.RefreshSessionAsync(refreshToken, ct);
            if (result.Succeeded && result.Tokens is not null)
            {
                SetAuthCookies(httpContext, result.Tokens, environment);
            }
            return ToActionResult(result);
        });

        group.MapPost("/logout", async (
            IAuthService authService,
            HttpContext httpContext,
            IHostEnvironment environment,
            CancellationToken ct) =>
        {
            var refreshToken = httpContext.Request.Cookies[RefreshTokenCookieName];
            await authService.LogoutAsync(refreshToken, ct);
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

    private static IResult ToActionResult(AuthOperationResult result)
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

    private static void SetAuthCookies(HttpContext context, SessionTokens tokens, IHostEnvironment environment)
    {
        var isSecure = !environment.IsDevelopment() && !environment.IsEnvironment("Testing");

        context.Response.Cookies.Append(AccessTokenCookieName, tokens.AccessToken, new CookieOptions
        {
            HttpOnly = true,
            Secure = isSecure,
            SameSite = SameSiteMode.Lax,
            Expires = tokens.AccessTokenExpiresAt,
            Path = "/"
        });

        context.Response.Cookies.Append(RefreshTokenCookieName, tokens.RefreshToken, new CookieOptions
        {
            HttpOnly = true,
            Secure = isSecure,
            SameSite = SameSiteMode.Lax,
            Expires = tokens.RefreshTokenExpiresAt,
            Path = "/api/v1/auth"
        });
    }

    private static void ClearAuthCookies(HttpContext context, IHostEnvironment environment)
    {
        var isSecure = !environment.IsDevelopment() && !environment.IsEnvironment("Testing");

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
            Path = "/api/v1/auth"
        });
    }
}
