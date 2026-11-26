using Chikado.Application.Auth.Interfaces;
using Microsoft.Extensions.Logging;

namespace Chikado.Infrastructure.Auth;

public sealed class MockSmsSender(ILogger<MockSmsSender> logger) : ISmsSender
{
    public Task SendOtpAsync(string normalizedPhone, string code, CancellationToken cancellationToken = default)
    {
        logger.LogInformation("Mock SMS OTP dispatched to {PhoneNumber}", normalizedPhone);
        logger.LogDebug("Mock SMS OTP code for {PhoneNumber}: {OtpCode}", normalizedPhone, code);
        return Task.CompletedTask;
    }
}
