namespace Chikado.Infrastructure.Auth.Options;

public sealed class SmsOptions
{
    public const string SectionName = "Sms";

    public string Provider { get; set; } = "Mock";
    public string MockBypassCode { get; set; } = "1111";
    public string MelipayamakApiKey { get; set; } = string.Empty;
    public int MelipayamakBodyId { get; set; }
    public string MelipayamakUsername { get; set; } = string.Empty;
    public string MelipayamakPassword { get; set; } = string.Empty;
    public string MelipayamakFrom { get; set; } = string.Empty;
    public string MelipayamakEndpoint { get; set; } = string.Empty;
}
