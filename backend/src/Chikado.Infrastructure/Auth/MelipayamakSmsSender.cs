using System.Net.Http.Json;
using System.Text.Json;
using Chikado.Application.Auth.Interfaces;
using Chikado.Infrastructure.Auth.Options;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Chikado.Infrastructure.Auth;

public sealed class MelipayamakSmsSender(
    HttpClient httpClient,
    IOptions<SmsOptions> options,
    ILogger<MelipayamakSmsSender> logger) : ISmsSender
{
    private const string ConsoleSharedBaseUrl = "https://console.melipayamak.com/api/send/shared";
    private const string ClassicPatternEndpoint = "https://rest.payamak-panel.com/api/SendSMS/BaseServiceNumber";
    private const string ClassicSendSmsEndpoint = "https://rest.payamak-panel.com/api/SendSMS/SendSMS";

    public async Task SendOtpAsync(string normalizedPhone, string code, CancellationToken cancellationToken = default)
    {
        var settings = options.Value;
        var localPhone = ToLocalIranPhone(normalizedPhone);

        // Classic panel (rest.payamak-panel.com) pattern endpoint when username + bodyId are configured
        if (!string.IsNullOrWhiteSpace(settings.MelipayamakUsername) && settings.MelipayamakBodyId > 0)
        {
            var endpoint = string.IsNullOrWhiteSpace(settings.MelipayamakEndpoint)
                ? ClassicPatternEndpoint
                : settings.MelipayamakEndpoint;

            var secret = !string.IsNullOrWhiteSpace(settings.MelipayamakPassword)
                ? settings.MelipayamakPassword.Trim()
                : settings.MelipayamakApiKey.Trim();

            var payload = new
            {
                username = settings.MelipayamakUsername.Trim(),
                password = secret,
                to = localPhone,
                bodyId = settings.MelipayamakBodyId,
                text = code
            };

            await SendClassicAsync(endpoint, payload, localPhone, cancellationToken);
            return;
        }

        // Console panel (console.melipayamak.com) shared pattern endpoint when only Console ApiKey + bodyId are configured
        if (!string.IsNullOrWhiteSpace(settings.MelipayamakApiKey) && settings.MelipayamakBodyId > 0)
        {
            var endpoint = string.IsNullOrWhiteSpace(settings.MelipayamakEndpoint)
                ? $"{ConsoleSharedBaseUrl}/{settings.MelipayamakApiKey.Trim()}"
                : settings.MelipayamakEndpoint;

            var payload = new
            {
                bodyId = settings.MelipayamakBodyId,
                to = localPhone,
                args = new[] { code }
            };

            using var response = await httpClient.PostAsJsonAsync(endpoint, payload, cancellationToken);
            var responseBody = await response.Content.ReadAsStringAsync(cancellationToken);

            if (!response.IsSuccessStatusCode || !IsConsoleSharedSuccess(responseBody, out var detail))
            {
                logger.LogError(
                    "Melipayamak console shared SMS failed with HTTP {StatusCode} for {PhoneNumber}. Response: {ResponseBody}",
                    (int)response.StatusCode,
                    localPhone,
                    responseBody);
                throw new InvalidOperationException("SMS delivery failed.");
            }

            logger.LogInformation("Melipayamak console pattern OTP sent to {PhoneNumber} (bodyId={BodyId}, detail={Detail})",
                localPhone, settings.MelipayamakBodyId, detail);
            return;
        }

        var smsEndpoint = string.IsNullOrWhiteSpace(settings.MelipayamakEndpoint)
            ? ClassicSendSmsEndpoint
            : settings.MelipayamakEndpoint;

        var classicPayload = new
        {
            username = settings.MelipayamakUsername.Trim(),
            password = settings.MelipayamakPassword,
            to = localPhone,
            from = settings.MelipayamakFrom,
            text = $"کد تایید چیکادو: {code}"
        };

        await SendClassicAsync(smsEndpoint, classicPayload, localPhone, cancellationToken);
    }

    private async Task SendClassicAsync(string endpoint, object payload, string localPhone, CancellationToken cancellationToken)
    {
        using var response = await httpClient.PostAsJsonAsync(endpoint, payload, cancellationToken);
        var responseBody = await response.Content.ReadAsStringAsync(cancellationToken);

        if (!response.IsSuccessStatusCode || !IsClassicSuccess(responseBody))
        {
            logger.LogError(
                "Melipayamak classic SMS failed with HTTP {StatusCode} for {PhoneNumber}. Response: {ResponseBody}",
                (int)response.StatusCode,
                localPhone,
                responseBody);
            throw new InvalidOperationException("SMS delivery failed.");
        }

        logger.LogInformation("Melipayamak classic SMS OTP sent to {PhoneNumber}", localPhone);
    }

    public static string ToLocalIranPhone(string normalizedPhone)
    {
        var trimmed = normalizedPhone.Trim();
        if (trimmed.StartsWith("+98", StringComparison.Ordinal) && trimmed.Length >= 4)
        {
            return $"0{trimmed[3..]}";
        }
        if (trimmed.StartsWith("0098", StringComparison.Ordinal) && trimmed.Length >= 5)
        {
            return $"0{trimmed[4..]}";
        }
        if (trimmed.StartsWith("98", StringComparison.Ordinal) && trimmed.Length == 12)
        {
            return $"0{trimmed[2..]}";
        }
        return trimmed;
    }

    public static bool IsConsoleSharedSuccess(string jsonBody, out string? detail)
    {
        detail = null;
        if (string.IsNullOrWhiteSpace(jsonBody))
        {
            return false;
        }

        try
        {
            using var doc = JsonDocument.Parse(jsonBody);
            var root = doc.RootElement;
            if (root.ValueKind != JsonValueKind.Object)
            {
                return false;
            }

            if (root.TryGetProperty("status", out var statusEl))
            {
                detail = statusEl.ToString();
            }

            if (root.TryGetProperty("recId", out var recIdEl))
            {
                if (recIdEl.ValueKind == JsonValueKind.Number && recIdEl.TryGetInt64(out var numId))
                {
                    return numId > 0;
                }
                if (recIdEl.ValueKind == JsonValueKind.String
                    && long.TryParse(recIdEl.GetString(), out var strNumId))
                {
                    return strNumId > 0;
                }
            }

            return false;
        }
        catch (JsonException)
        {
            return false;
        }
    }

    public static bool IsClassicSuccess(string jsonBody)
    {
        if (string.IsNullOrWhiteSpace(jsonBody))
        {
            return false;
        }

        try
        {
            using var doc = JsonDocument.Parse(jsonBody);
            var root = doc.RootElement;
            if (root.ValueKind != JsonValueKind.Object)
            {
                return false;
            }

            if (root.TryGetProperty("RetStatus", out var retEl) && retEl.TryGetInt32(out var ret))
            {
                if (ret != 1)
                {
                    return false;
                }

                if (root.TryGetProperty("Value", out var valEl))
                {
                    return long.TryParse(valEl.ToString(), out var recVal) && recVal > 100;
                }

                return true;
            }

            return IsConsoleSharedSuccess(jsonBody, out _);
        }
        catch (JsonException)
        {
            return false;
        }
    }
}
