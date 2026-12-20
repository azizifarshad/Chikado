namespace Chikado.Infrastructure.Auth.Options;

public sealed class JwtOptions
{
    public const string SectionName = "Jwt";

    public string Issuer { get; set; } = "Chikado.Api";
    public string Audience { get; set; } = "Chikado.Web";
    public string SigningKey { get; set; } = string.Empty;
    public string? CookieDomain { get; set; }
    public int AccessTokenMinutes { get; set; } = 60;
    public int RefreshTokenDays { get; set; } = 365;
}
