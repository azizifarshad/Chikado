using Chikado.Application.Auth.Contracts;

namespace Chikado.Application.Auth.Interfaces;

public interface IAuthService
{
    Task<AuthOperationResult> RegisterAsync(RegisterRequest request, CancellationToken cancellationToken = default);
    Task<AuthOperationResult> VerifyRegistrationOtpAsync(VerifyOtpRequest request, CancellationToken cancellationToken = default);
    Task<AuthOperationResult> SendOtpAsync(SendOtpRequest request, CancellationToken cancellationToken = default);
    Task<AuthOperationResult> LoginWithPasswordAsync(LoginWithPasswordRequest request, CancellationToken cancellationToken = default);
    Task<AuthOperationResult> LoginAdminWithPasswordAsync(LoginWithPasswordRequest request, CancellationToken cancellationToken = default);
    Task<AuthOperationResult> LoginWithOtpAsync(LoginWithOtpRequest request, CancellationToken cancellationToken = default);
    Task<AuthOperationResult> RefreshSessionAsync(string? refreshToken, CancellationToken cancellationToken = default);
    Task LogoutAsync(string? refreshToken, CancellationToken cancellationToken = default);
    Task<AuthOperationResult> ResetPasswordAsync(ResetPasswordRequest request, CancellationToken cancellationToken = default);
    Task<AuthUserDto?> GetCurrentUserAsync(Guid userId, CancellationToken cancellationToken = default);
}
