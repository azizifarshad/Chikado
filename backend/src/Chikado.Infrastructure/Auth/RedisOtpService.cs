using System.Security.Cryptography;
using Chikado.Application.Auth.Contracts;
using Chikado.Application.Auth.Interfaces;
using Chikado.Infrastructure.Auth.Options;
using Microsoft.Extensions.Options;
using StackExchange.Redis;

namespace Chikado.Infrastructure.Auth;

public sealed class RedisOtpService(
    IConnectionMultiplexer redis,
    IOptions<SmsOptions> smsOptions) : IOtpService
{
    public static readonly TimeSpan OtpTtl = TimeSpan.FromMinutes(2);
    public static readonly TimeSpan CooldownTtl = TimeSpan.FromSeconds(60);
    public const int MaxAttempts = 5;

    public async Task<OtpIssueResult> IssueOtpAsync(
        string normalizedPhone,
        OtpPurpose purpose,
        CancellationToken cancellationToken = default)
    {
        var db = redis.GetDatabase();
        var cooldownKey = BuildCooldownKey(normalizedPhone, purpose);

        var remainingCooldown = await db.KeyTimeToLiveAsync(cooldownKey);
        if (remainingCooldown.HasValue && remainingCooldown.Value > TimeSpan.Zero)
        {
            return new OtpIssueResult(
                OtpIssueStatus.CooldownActive,
                RetryAfterSeconds: Math.Max(1, (int)Math.Ceiling(remainingCooldown.Value.TotalSeconds)));
        }

        var code = RandomNumberGenerator.GetInt32(100000, 1000000).ToString();
        var otpKey = BuildOtpKey(normalizedPhone, purpose);
        var attemptsKey = BuildAttemptsKey(normalizedPhone, purpose);

        await db.StringSetAsync(otpKey, code, OtpTtl);
        await db.KeyDeleteAsync(attemptsKey);
        await db.StringSetAsync(cooldownKey, "1", CooldownTtl);

        return new OtpIssueResult(OtpIssueStatus.Issued, Code: code);
    }

    public async Task<OtpVerifyStatus> VerifyAndConsumeOtpAsync(
        string normalizedPhone,
        OtpPurpose purpose,
        string code,
        CancellationToken cancellationToken = default)
    {
        var db = redis.GetDatabase();
        var otpKey = BuildOtpKey(normalizedPhone, purpose);
        var attemptsKey = BuildAttemptsKey(normalizedPhone, purpose);
        var normalizedCode = NormalizeDigits(code.Trim());

        if (IsMockBypassMatch(smsOptions.Value, normalizedCode))
        {
            await db.KeyDeleteAsync([otpKey, attemptsKey]);
            return OtpVerifyStatus.Valid;
        }

        var stored = await db.StringGetAsync(otpKey);
        if (stored.IsNullOrEmpty)
        {
            return OtpVerifyStatus.InvalidOrExpired;
        }

        if (string.Equals(stored.ToString(), normalizedCode, StringComparison.Ordinal))
        {
            await db.KeyDeleteAsync([otpKey, attemptsKey]);
            return OtpVerifyStatus.Valid;
        }

        var attempts = await db.StringIncrementAsync(attemptsKey);
        if (attempts == 1)
        {
            await db.KeyExpireAsync(attemptsKey, OtpTtl);
        }

        if (attempts >= MaxAttempts)
        {
            await db.KeyDeleteAsync([otpKey, attemptsKey]);
            return OtpVerifyStatus.TooManyAttempts;
        }

        return OtpVerifyStatus.InvalidOrExpired;
    }

    public static bool IsMockBypassMatch(SmsOptions options, string code)
    {
        if (string.Equals(options.Provider, "Melipayamak", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        var bypass = options.MockBypassCode.Trim();
        return !string.IsNullOrEmpty(bypass)
            && string.Equals(NormalizeDigits(code.Trim()), bypass, StringComparison.Ordinal);
    }

    private static string NormalizeDigits(string input)
    {
        return string.Create(input.Length, input, static (span, source) =>
        {
            for (var i = 0; i < source.Length; i++)
            {
                var c = source[i];
                span[i] = c switch
                {
                    >= '\u06F0' and <= '\u06F9' => (char)('0' + (c - '\u06F0')),
                    >= '\u0660' and <= '\u0669' => (char)('0' + (c - '\u0660')),
                    _ => c
                };
            }
        });
    }

    private static string BuildOtpKey(string phone, OtpPurpose purpose) => $"otp:code:{purpose}:{phone}";
    private static string BuildAttemptsKey(string phone, OtpPurpose purpose) => $"otp:attempts:{purpose}:{phone}";
    private static string BuildCooldownKey(string phone, OtpPurpose purpose) => $"otp:cooldown:{purpose}:{phone}";
}
