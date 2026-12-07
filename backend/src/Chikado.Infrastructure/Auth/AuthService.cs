using Chikado.Application.Admin;
using Chikado.Application.Auth;
using Chikado.Application.Auth.Contracts;
using Chikado.Application.Auth.Interfaces;
using Chikado.Application.Users;
using Chikado.Domain.Entities;
using Chikado.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Chikado.Infrastructure.Auth;

public sealed class AuthService(
    ChikadoDbContext dbContext,
    IOtpService otpService,
    ISmsSender smsSender,
    IJwtTokenService jwtTokenService,
    ILogger<AuthService> logger) : IAuthService
{
    public async Task<AuthOperationResult> RegisterAsync(RegisterRequest request, CancellationToken cancellationToken = default)
    {
        var normalizedPhone = PhoneNormalizer.NormalizeIranPhone(request.PhoneNumber);
        if (normalizedPhone is null)
        {
            return new AuthOperationResult(false, 400, "شماره موبایل واردشده معتبر نیست.");
        }

        var normalizedUsername = PhoneNormalizer.NormalizeAndValidateUsername(request.Username, out var usernameError);
        if (normalizedUsername is null)
        {
            return new AuthOperationResult(false, 400, usernameError!);
        }

        if (string.IsNullOrWhiteSpace(request.Password) || request.Password.Length < 6)
        {
            return new AuthOperationResult(false, 400, "گذرواژه باید حداقل ۶ کاراکتر باشد.");
        }

        if (!UserGenderMapper.TryParseApiString(request.Gender, out var parsedGender))
        {
            return new AuthOperationResult(false, 400, "مقدار جنسیت انتخاب‌شده معتبر نیست.");
        }

        var existingByPhone = await dbContext.Users
            .FirstOrDefaultAsync(u => u.PhoneNumber == normalizedPhone, cancellationToken);

        if (existingByPhone is not null && existingByPhone.IsPhoneVerified)
        {
            return new AuthOperationResult(false, 409, "این شماره موبایل قبلاً ثبت شده است.");
        }

        var usernameOwner = await dbContext.Users
            .FirstOrDefaultAsync(u => u.Username == normalizedUsername, cancellationToken);

        if (usernameOwner is not null && usernameOwner.Id != existingByPhone?.Id)
        {
            if (usernameOwner.IsPhoneVerified)
            {
                return new AuthOperationResult(false, 409, "این نام کاربری قبلاً انتخاب شده است.");
            }

            if (existingByPhone is null)
            {
                // Allow the user to replace the phone on an unverified registration draft.
                existingByPhone = usernameOwner;
                existingByPhone.PhoneNumber = normalizedPhone;
            }
            else
            {
                dbContext.Users.Remove(usernameOwner);
                await dbContext.SaveChangesAsync(cancellationToken);
            }
        }

        User targetUser;
        if (existingByPhone is not null)
        {
            existingByPhone.Username = normalizedUsername;
            existingByPhone.Name = string.IsNullOrWhiteSpace(request.Name) ? normalizedUsername : request.Name.Trim();
            existingByPhone.PasswordHash = PasswordHashHelper.Hash(request.Password);
            existingByPhone.BirthDate = request.BirthDate;
            existingByPhone.Gender = parsedGender;
            existingByPhone.UpdatedAt = DateTimeOffset.UtcNow;
            targetUser = existingByPhone;
        }
        else
        {
            targetUser = new User
            {
                Username = normalizedUsername,
                PhoneNumber = normalizedPhone,
                Name = string.IsNullOrWhiteSpace(request.Name) ? normalizedUsername : request.Name.Trim(),
                PasswordHash = PasswordHashHelper.Hash(request.Password),
                BirthDate = request.BirthDate,
                Gender = parsedGender,
                IsPhoneVerified = false
            };
            dbContext.Users.Add(targetUser);
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        var otpResult = await otpService.IssueOtpAsync(normalizedPhone, OtpPurpose.Registration, cancellationToken);
        if (otpResult.Status == OtpIssueStatus.CooldownActive)
        {
            return new AuthOperationResult(false, 429, $"لطفاً {otpResult.RetryAfterSeconds} ثانیه دیگر برای دریافت کد جدید صبر کنید.");
        }

        if (!await TrySendOtpAsync(normalizedPhone, otpResult.Code!, cancellationToken))
        {
            return new AuthOperationResult(false, 502, "ارسال پیامک تایید با خطا مواجه شد؛ لطفاً لحظاتی دیگر دوباره تلاش کنید.");
        }

        return new AuthOperationResult(true, 201, "کد تایید ارسال شد.", MapUser(targetUser));
    }

    public async Task<AuthOperationResult> VerifyRegistrationOtpAsync(VerifyOtpRequest request, CancellationToken cancellationToken = default)
    {
        var normalizedPhone = PhoneNormalizer.NormalizeIranPhone(request.PhoneNumber);
        if (normalizedPhone is null || string.IsNullOrWhiteSpace(request.Code))
        {
            return new AuthOperationResult(false, 400, "شماره موبایل و کد تایید الزامی هستند.");
        }

        var user = await dbContext.Users
            .FirstOrDefaultAsync(u => u.PhoneNumber == normalizedPhone, cancellationToken);
        if (user is null)
        {
            return new AuthOperationResult(false, 404, "کاربری با این مشخصات یافت نشد.");
        }

        var verifyStatus = await otpService.VerifyAndConsumeOtpAsync(normalizedPhone, OtpPurpose.Registration, request.Code, cancellationToken);
        if (verifyStatus != OtpVerifyStatus.Valid)
        {
            var message = verifyStatus == OtpVerifyStatus.TooManyAttempts
                ? "تعداد تلاش‌های نامعتبر بیش از حد مجاز است؛ لطفاً کد جدید دریافت کنید."
                : "کد تایید نامعتبر یا منقضی شده است.";
            return new AuthOperationResult(false, 401, message);
        }

        user.IsPhoneVerified = true;
        if (AdminIdentity.IsDesignatedAdmin(user.Username, user.PhoneNumber))
        {
            user.Role = Domain.Enums.UserRole.Admin;
        }
        user.UpdatedAt = DateTimeOffset.UtcNow;
        var tokens = await IssueSessionTokensAsync(user, cancellationToken);

        return new AuthOperationResult(true, 200, "شماره موبایل با موفقیت تایید شد.", MapUser(user), tokens);
    }

    public async Task<AuthOperationResult> SendOtpAsync(SendOtpRequest request, CancellationToken cancellationToken = default)
    {
        var normalizedPhone = PhoneNormalizer.NormalizeIranPhone(request.PhoneNumber);
        if (normalizedPhone is null)
        {
            return new AuthOperationResult(false, 400, "شماره موبایل واردشده معتبر نیست.");
        }

        if (request.Purpose is OtpPurpose.Login or OtpPurpose.PasswordReset)
        {
            var userExists = await dbContext.Users
                .AnyAsync(u => u.PhoneNumber == normalizedPhone && u.IsPhoneVerified, cancellationToken);
            if (!userExists)
            {
                return new AuthOperationResult(false, 404, "حساب تاییدشده‌ای با این شماره موبایل یافت نشد.");
            }
        }

        var otpResult = await otpService.IssueOtpAsync(normalizedPhone, request.Purpose, cancellationToken);
        if (otpResult.Status == OtpIssueStatus.CooldownActive)
        {
            return new AuthOperationResult(false, 429, $"لطفاً {otpResult.RetryAfterSeconds} ثانیه دیگر برای دریافت کد جدید صبر کنید.");
        }

        if (!await TrySendOtpAsync(normalizedPhone, otpResult.Code!, cancellationToken))
        {
            return new AuthOperationResult(false, 502, "ارسال پیامک تایید با خطا مواجه شد؛ لطفاً لحظاتی دیگر دوباره تلاش کنید.");
        }

        return new AuthOperationResult(true, 200, "کد تایید ارسال شد.");
    }

    private async Task<bool> TrySendOtpAsync(string normalizedPhone, string code, CancellationToken cancellationToken)
    {
        try
        {
            await smsSender.SendOtpAsync(normalizedPhone, code, cancellationToken);
            return true;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogError(ex, "Failed to deliver OTP SMS to {PhoneNumber}", normalizedPhone);
            return false;
        }
    }

    public async Task<AuthOperationResult> LoginWithPasswordAsync(LoginWithPasswordRequest request, CancellationToken cancellationToken = default)
    {
        var (user, errorResult) = await ValidatePasswordCredentialsAsync(request, cancellationToken);
        if (errorResult is not null)
        {
            return errorResult;
        }

        var tokens = await IssueSessionTokensAsync(user!, cancellationToken);
        return new AuthOperationResult(true, 200, "ورود با موفقیت انجام شد.", MapUser(user!), tokens);
    }

    public async Task<AuthOperationResult> LoginAdminWithPasswordAsync(LoginWithPasswordRequest request, CancellationToken cancellationToken = default)
    {
        var (user, errorResult) = await ValidatePasswordCredentialsAsync(request, cancellationToken);
        if (errorResult is not null)
        {
            return errorResult;
        }

        if (user!.Role != Domain.Enums.UserRole.Admin)
        {
            return new AuthOperationResult(false, 403, "فقط مدیران سیستم مجاز به ورود به پنل مدیریت هستند.");
        }

        var tokens = await IssueSessionTokensAsync(user, cancellationToken);
        return new AuthOperationResult(true, 200, "ورود با موفقیت انجام شد.", MapUser(user), tokens);
    }

    private async Task<(User? User, AuthOperationResult? Error)> ValidatePasswordCredentialsAsync(
        LoginWithPasswordRequest request,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Identifier) || string.IsNullOrWhiteSpace(request.Password))
        {
            return (null, new AuthOperationResult(false, 400, "وارد کردن نام کاربری/شماره موبایل و گذرواژه الزامی است."));
        }

        var normalizedPhone = PhoneNormalizer.NormalizeIranPhone(request.Identifier);
        var normalizedUsername = PhoneNormalizer.NormalizeUsername(request.Identifier);

        var user = await dbContext.Users.FirstOrDefaultAsync(
            u => (normalizedPhone != null && u.PhoneNumber == normalizedPhone) || u.Username == normalizedUsername,
            cancellationToken);

        if (user is null || !PasswordHashHelper.Verify(request.Password, user.PasswordHash))
        {
            return (null, new AuthOperationResult(false, 401, "نام کاربری، شماره موبایل یا گذرواژه اشتباه است."));
        }

        if (!user.IsPhoneVerified)
        {
            return (null, new AuthOperationResult(false, 403, "شماره موبایل شما هنوز تایید نشده است."));
        }

        return (user, null);
    }

    public async Task<AuthOperationResult> LoginWithOtpAsync(LoginWithOtpRequest request, CancellationToken cancellationToken = default)
    {
        var normalizedPhone = PhoneNormalizer.NormalizeIranPhone(request.PhoneNumber);
        if (normalizedPhone is null || string.IsNullOrWhiteSpace(request.Code))
        {
            return new AuthOperationResult(false, 400, "شماره موبایل و کد تایید الزامی هستند.");
        }

        var user = await dbContext.Users
            .FirstOrDefaultAsync(u => u.PhoneNumber == normalizedPhone && u.IsPhoneVerified, cancellationToken);
        if (user is null)
        {
            return new AuthOperationResult(false, 401, "نام کاربری، شماره موبایل یا گذرواژه اشتباه است.");
        }

        var verifyStatus = await otpService.VerifyAndConsumeOtpAsync(normalizedPhone, OtpPurpose.Login, request.Code, cancellationToken);
        if (verifyStatus != OtpVerifyStatus.Valid)
        {
            return new AuthOperationResult(false, 401, "کد تایید نامعتبر یا منقضی شده است.");
        }

        var tokens = await IssueSessionTokensAsync(user, cancellationToken);
        return new AuthOperationResult(true, 200, "ورود با موفقیت انجام شد.", MapUser(user), tokens);
    }

    public async Task<AuthOperationResult> RefreshSessionAsync(string? refreshToken, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(refreshToken))
        {
            return new AuthOperationResult(false, 401, "نشست کاربری یافت نشد.");
        }

        var tokenHash = jwtTokenService.HashRefreshToken(refreshToken);
        var now = DateTimeOffset.UtcNow;

        var existingToken = await dbContext.RefreshTokens
            .Include(rt => rt.User)
            .FirstOrDefaultAsync(rt => rt.TokenHash == tokenHash, cancellationToken);

        if (existingToken is null)
        {
            return new AuthOperationResult(false, 401, "نشست کاربری منقضی شده است؛ لطفاً دوباره وارد شوید.");
        }

        if (existingToken.IsActive(now))
        {
            existingToken.RevokedAt = now;
            existingToken.ReplacedAt = now;
        }
        else if (!existingToken.IsWithinRotationGrace(now, TimeSpan.FromSeconds(15)))
        {
            return new AuthOperationResult(false, 401, "نشست کاربری منقضی شده است؛ لطفاً دوباره وارد شوید.");
        }

        var newTokens = await IssueSessionTokensAsync(existingToken.User, cancellationToken);

        return new AuthOperationResult(true, 200, "Session refreshed.", MapUser(existingToken.User), newTokens);
    }

    public async Task LogoutAsync(string? refreshToken, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(refreshToken))
        {
            return;
        }

        var tokenHash = jwtTokenService.HashRefreshToken(refreshToken);
        var existingToken = await dbContext.RefreshTokens
            .FirstOrDefaultAsync(rt => rt.TokenHash == tokenHash && rt.RevokedAt == null, cancellationToken);

        if (existingToken is not null)
        {
            existingToken.RevokedAt = DateTimeOffset.UtcNow;
            await dbContext.SaveChangesAsync(cancellationToken);
        }
    }

    public async Task<AuthOperationResult> ResetPasswordAsync(ResetPasswordRequest request, CancellationToken cancellationToken = default)
    {
        var normalizedPhone = PhoneNormalizer.NormalizeIranPhone(request.PhoneNumber);
        if (normalizedPhone is null || string.IsNullOrWhiteSpace(request.Code) || string.IsNullOrWhiteSpace(request.NewPassword) || request.NewPassword.Length < 6)
        {
            return new AuthOperationResult(false, 400, "شماره موبایل معتبر، کد تایید و گذرواژه (حداقل ۶ کاراکتر) الزامی هستند.");
        }

        var user = await dbContext.Users
            .FirstOrDefaultAsync(u => u.PhoneNumber == normalizedPhone && u.IsPhoneVerified, cancellationToken);
        if (user is null)
        {
            return new AuthOperationResult(false, 404, "کاربری با این مشخصات یافت نشد.");
        }

        var verifyStatus = await otpService.VerifyAndConsumeOtpAsync(normalizedPhone, OtpPurpose.PasswordReset, request.Code, cancellationToken);
        if (verifyStatus != OtpVerifyStatus.Valid)
        {
            return new AuthOperationResult(false, 401, "کد تایید نامعتبر یا منقضی شده است.");
        }

        user.PasswordHash = PasswordHashHelper.Hash(request.NewPassword);
        user.UpdatedAt = DateTimeOffset.UtcNow;

        var activeTokens = await dbContext.RefreshTokens
            .Where(rt => rt.UserId == user.Id && rt.RevokedAt == null)
            .ToListAsync(cancellationToken);
        foreach (var token in activeTokens)
        {
            token.RevokedAt = DateTimeOffset.UtcNow;
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        return new AuthOperationResult(true, 200, "Password reset successfully.");
    }

    public async Task<AuthUserDto?> GetCurrentUserAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var user = await dbContext.Users
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.Id == userId, cancellationToken);

        return user is null ? null : MapUser(user);
    }

    private async Task<SessionTokens> IssueSessionTokensAsync(User user, CancellationToken cancellationToken)
    {
        var tokens = jwtTokenService.GenerateTokens(user);
        var refreshEntity = new RefreshToken
        {
            UserId = user.Id,
            TokenHash = jwtTokenService.HashRefreshToken(tokens.RefreshToken),
            ExpiresAt = tokens.RefreshTokenExpiresAt
        };
        dbContext.RefreshTokens.Add(refreshEntity);
        await dbContext.SaveChangesAsync(cancellationToken);
        return tokens;
    }

    private static AuthUserDto MapUser(User user) => new(
        user.Id,
        user.Username,
        user.PhoneNumber,
        user.Name,
        DefaultAvatars.Resolve(user.AvatarUrl, user.Gender),
        user.BirthDate,
        UserGenderMapper.ToApiString(user.Gender),
        user.Role.ToString(),
        user.IsPhoneVerified);
}
