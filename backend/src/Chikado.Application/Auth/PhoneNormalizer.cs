using System.Text.RegularExpressions;

namespace Chikado.Application.Auth;

public static partial class PhoneNormalizer
{
    [GeneratedRegex(@"^\+989\d{9}$", RegexOptions.Compiled)]
    private static partial Regex IranE164Regex();

    public static string? NormalizeIranPhone(string? input)
    {
        if (string.IsNullOrWhiteSpace(input))
        {
            return null;
        }

        var cleaned = input.Trim()
            .Replace(" ", string.Empty)
            .Replace("-", string.Empty);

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

    public static string NormalizeUsername(string input) => input.Trim().ToLowerInvariant();
}
