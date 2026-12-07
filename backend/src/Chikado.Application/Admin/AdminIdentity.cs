namespace Chikado.Application.Admin;

public static class AdminIdentity
{
    public const string AdminUsername = "fishiaz";
    public const string AdminPhoneNumber = "+989199857900";

    public static bool IsDesignatedAdmin(string? username, string? phoneNumber) =>
        string.Equals(username?.Trim(), AdminUsername, StringComparison.OrdinalIgnoreCase)
        || string.Equals(phoneNumber?.Trim(), AdminPhoneNumber, StringComparison.Ordinal);
}
