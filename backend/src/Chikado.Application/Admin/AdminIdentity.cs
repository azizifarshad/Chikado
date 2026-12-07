namespace Chikado.Application.Admin;

public static class AdminIdentity
{
    public static IReadOnlyList<string> AdminUsernames { get; } = ["fishiaz", "mahtab"];
    public static IReadOnlyList<string> AdminPhoneNumbers { get; } = ["+989199857900", "+989129384246"];

    public static bool IsDesignatedAdmin(string? username, string? phoneNumber)
    {
        var normalizedUsername = username?.Trim();
        var normalizedPhone = phoneNumber?.Trim();

        return (!string.IsNullOrEmpty(normalizedUsername)
                && AdminUsernames.Any(u => string.Equals(u, normalizedUsername, StringComparison.OrdinalIgnoreCase)))
            || (!string.IsNullOrEmpty(normalizedPhone)
                && AdminPhoneNumbers.Any(p => string.Equals(p, normalizedPhone, StringComparison.Ordinal)));
    }
}
