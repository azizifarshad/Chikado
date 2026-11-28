namespace Chikado.Application.Auth.Contracts;

public enum OtpPurpose
{
    Registration = 0,
    Login = 1,
    PasswordReset = 2
}

public sealed record RegisterRequest(
    string Username,
    string PhoneNumber,
    string Password,
    DateOnly BirthDate,
    string? Name = null,
    string? Gender = null);

public sealed record VerifyOtpRequest(
    string PhoneNumber,
    string Code);

public sealed record SendOtpRequest(
    string PhoneNumber,
    OtpPurpose Purpose = OtpPurpose.Login);

public sealed record LoginWithPasswordRequest(
    string Identifier,
    string Password);

public sealed record LoginWithOtpRequest(
    string PhoneNumber,
    string Code);

public sealed record ResetPasswordRequest(
    string PhoneNumber,
    string Code,
    string NewPassword);

public sealed record AuthUserDto(
    Guid Id,
    string Username,
    string PhoneNumber,
    string Name,
    string Avatar,
    DateOnly BirthDate,
    string Gender,
    string Role,
    bool IsPhoneVerified);

public sealed record SessionTokens(
    string AccessToken,
    string RefreshToken,
    DateTimeOffset AccessTokenExpiresAt,
    DateTimeOffset RefreshTokenExpiresAt);

public sealed record AuthOperationResult(
    bool Succeeded,
    int StatusCode,
    string Message,
    AuthUserDto? User = null,
    SessionTokens? Tokens = null);
