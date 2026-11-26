using System.Net.Http.Json;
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
    public async Task SendOtpAsync(string normalizedPhone, string code, CancellationToken cancellationToken = default)
    {
        var settings = options.Value;
        var payload = new
        {
            username = settings.MelipayamakUsername,
            password = settings.MelipayamakPassword,
            to = normalizedPhone,
            from = settings.MelipayamakFrom,
            text = $"کد تایید چیکادو: {code}"
        };

        using var response = await httpClient.PostAsJsonAsync(settings.MelipayamakEndpoint, payload, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            logger.LogError(
                "Melipayamak SMS delivery failed with status {StatusCode} for {PhoneNumber}",
                (int)response.StatusCode,
                normalizedPhone);
            throw new InvalidOperationException("SMS delivery failed.");
        }

        logger.LogInformation("Melipayamak SMS OTP sent to {PhoneNumber}", normalizedPhone);
    }
}
