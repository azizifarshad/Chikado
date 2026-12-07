using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace Chikado.Api.Middleware;

/// <summary>
/// Converts unhandled exceptions into RFC 9457 ProblemDetails responses without leaking stack traces in production.
/// </summary>
public sealed class GlobalExceptionHandler(
    ILogger<GlobalExceptionHandler> logger,
    IHostEnvironment environment) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        logger.LogError(
            exception,
            "Unhandled exception occurred while processing {Method} {Path}",
            httpContext.Request.Method,
            httpContext.Request.Path);

        if (exception is BadHttpRequestException badRequestEx)
        {
            var isTooLarge = badRequestEx.StatusCode == StatusCodes.Status413PayloadTooLarge;
            var statusCode = isTooLarge ? StatusCodes.Status413PayloadTooLarge : StatusCodes.Status400BadRequest;
            var userMessage = isTooLarge
                ? "حجم فایل ارسالی بیش از حد مجاز است. لطفاً تصویر سبک‌تری انتخاب کنید."
                : "اطلاعات ارسالی نامعتبر است. لطفاً دوباره تلاش کنید.";

            httpContext.Response.StatusCode = statusCode;
            await httpContext.Response.WriteAsJsonAsync(
                new { success = false, message = userMessage },
                cancellationToken);
            return true;
        }

        var problemDetails = new ProblemDetails
        {
            Status = StatusCodes.Status500InternalServerError,
            Title = "An unexpected error occurred.",
            Type = "https://tools.ietf.org/html/rfc9110#section-15.6.1",
            Instance = httpContext.Request.Path,
            Detail = environment.IsDevelopment() ? exception.Message : null,
        };

        httpContext.Response.StatusCode = StatusCodes.Status500InternalServerError;
        await httpContext.Response.WriteAsJsonAsync(problemDetails, cancellationToken);
        return true;
    }
}
