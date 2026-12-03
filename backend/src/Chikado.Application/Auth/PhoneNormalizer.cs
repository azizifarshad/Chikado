using System.Text.RegularExpressions;

namespace Chikado.Application.Auth;

public static partial class PhoneNormalizer
{
    [GeneratedRegex(@"^\+989\d{9}$", RegexOptions.Compiled)]
    private static partial Regex IranE164Regex();

    [GeneratedRegex(@"^[a-z0-9._]+$", RegexOptions.Compiled)]
    private static partial Regex UsernameAllowedCharsRegex();

    [GeneratedRegex(@"[a-z]", RegexOptions.Compiled)]
    private static partial Regex HasAsciiLetterRegex();

    public static string? NormalizeIranPhone(string? input)
    {
        if (string.IsNullOrWhiteSpace(input))
        {
            return null;
        }

        var cleaned = ConvertPersianAndArabicDigits(input.Trim())
            .Replace(" ", string.Empty)
            .Replace("-", string.Empty)
            .Replace("(", string.Empty)
            .Replace(")", string.Empty)
            .Replace("\u200c", string.Empty)
            .Replace("\u200e", string.Empty)
            .Replace("\u200f", string.Empty);

        if (cleaned.StartsWith("0098", StringComparison.Ordinal))
        {
            cleaned = $"+98{cleaned[4..]}";
        }
        else if (cleaned.StartsWith("09", StringComparison.Ordinal))
        {
            cleaned = $"+98{cleaned[1..]}";
        }
        else if (cleaned.StartsWith("989", StringComparison.Ordinal))
        {
            cleaned = $"+{cleaned}";
        }
        else if (cleaned.StartsWith("9", StringComparison.Ordinal) && cleaned.Length == 10)
        {
            cleaned = $"+98{cleaned}";
        }

        return IranE164Regex().IsMatch(cleaned) ? cleaned : null;
    }

    private static string ConvertPersianAndArabicDigits(string value)
    {
        Span<char> buffer = value.Length <= 64 ? stackalloc char[value.Length] : new char[value.Length];
        for (var i = 0; i < value.Length; i++)
        {
            var ch = value[i];
            buffer[i] = ch switch
            {
                >= '۰' and <= '۹' => (char)('0' + (ch - '۰')),
                >= '٠' and <= '٩' => (char)('0' + (ch - '٠')),
                _ => ch
            };
        }
        return new string(buffer);
    }

    public static string NormalizeUsername(string input) => input.Trim().ToLowerInvariant();

    public static string? NormalizeAndValidateUsername(string? input, out string? error)
    {
        if (string.IsNullOrWhiteSpace(input))
        {
            error = "نام کاربری الزامی است.";
            return null;
        }

        var normalized = input.Trim().ToLowerInvariant();

        if (normalized.Length is < 3 or > 30)
        {
            error = "نام کاربری باید بین ۳ تا ۳۰ کاراکتر باشد.";
            return null;
        }

        if (!UsernameAllowedCharsRegex().IsMatch(normalized))
        {
            error = "نام کاربری فقط می‌تواند شامل حروف انگلیسی، اعداد، نقطه (.) و آندرلاین (_) باشد.";
            return null;
        }

        if (normalized.StartsWith('.') || normalized.EndsWith('.'))
        {
            error = "نام کاربری نمی‌تواند با نقطه شروع یا تمام شود.";
            return null;
        }

        if (char.IsAsciiDigit(normalized[0]))
        {
            error = "نام کاربری نمی‌تواند با عدد شروع شود.";
            return null;
        }

        if (normalized.Contains("..", StringComparison.Ordinal))
        {
            error = "نام کاربری نمی‌تواند شامل دو نقطه پشت سر هم باشد.";
            return null;
        }

        if (!HasAsciiLetterRegex().IsMatch(normalized))
        {
            error = "نام کاربری باید حداقل شامل یک حرف انگلیسی باشد.";
            return null;
        }

        error = null;
        return normalized;
    }
}
