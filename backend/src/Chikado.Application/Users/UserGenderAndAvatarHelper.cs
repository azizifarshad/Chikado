using Chikado.Domain.Enums;

namespace Chikado.Application.Users;

public static class DefaultAvatars
{
    public const string Male = "/images/MALE.webp";
    public const string Female = "/images/FEMALE.webp";
    public const string PreferNotToSay = "/images/NOT-TO-SAY.webp";

    public static string ForGender(UserGender gender) => gender switch
    {
        UserGender.Male => Male,
        UserGender.Female => Female,
        _ => PreferNotToSay
    };

    public static string Resolve(string? avatarUrl, UserGender gender) =>
        string.IsNullOrWhiteSpace(avatarUrl) ? ForGender(gender) : avatarUrl;
}

public static class UserGenderMapper
{
    public static string ToApiString(UserGender gender) => gender switch
    {
        UserGender.Male => "male",
        UserGender.Female => "female",
        _ => "prefer_not_to_say"
    };

    public static bool TryParseApiString(string? value, out UserGender gender)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            gender = UserGender.PreferNotToSay;
            return true;
        }

        switch (value.Trim().ToLowerInvariant())
        {
            case "male":
                gender = UserGender.Male;
                return true;
            case "female":
                gender = UserGender.Female;
                return true;
            case "prefer_not_to_say":
            case "prefernotsay":
            case "prefer-not-to-say":
            case "not_to_say":
            case "not-to-say":
                gender = UserGender.PreferNotToSay;
                return true;
            default:
                gender = UserGender.PreferNotToSay;
                return false;
        }
    }
}
