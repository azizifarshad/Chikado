using Chikado.Application.Auth.Contracts;

namespace Chikado.Application.Auth.Interfaces;

public enum OtpIssueStatus
{
    Issued = 0,
    CooldownActive = 1
}

public enum OtpVerifyStatus
{
    Valid = 0,
    InvalidOrExpired = 1,
    TooManyAttempts = 2
}

public sealed record OtpIssueResult(OtpIssueStatus Status, string? Code = null, int RetryAfterSeconds = 0);

public interface IOtpService
{
    Task<OtpIssueResult> IssueOtpAsync(string normalizedPhone, OtpPurpose purpose, CancellationToken cancellationToken = default);
    Task<OtpVerifyStatus> VerifyAndConsumeOtpAsync(string normalizedPhone, OtpPurpose purpose, string code, CancellationToken cancellationToken = default);
}
