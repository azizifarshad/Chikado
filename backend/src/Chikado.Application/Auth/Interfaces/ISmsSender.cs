namespace Chikado.Application.Auth.Interfaces;

public interface ISmsSender
{
    Task SendOtpAsync(string normalizedPhone, string code, CancellationToken cancellationToken = default);
}
