using Chikado.Application.Auth;
using Chikado.Domain.Entities;
using Chikado.Domain.Enums;
using Chikado.Infrastructure.Auth;
using Chikado.Infrastructure.Auth.Options;
using Microsoft.Extensions.Options;
using Xunit;

namespace Chikado.UnitTests;

public sealed class AuthUnitTests
{
    [Theory]
    [InlineData("09123456789", "+989123456789")]
    [InlineData("+989123456789", "+989123456789")]
    [InlineData("00989123456789", "+989123456789")]
    [InlineData("989123456789", "+989123456789")]
    [InlineData("9123456789", "+989123456789")]
    public void PhoneNormalizer_NormalizesValidIranianNumbers(string input, string expected)
    {
        Assert.Equal(expected, PhoneNormalizer.NormalizeIranPhone(input));
    }

    [Theory]
    [InlineData("")]
    [InlineData("12345")]
    [InlineData("+14155552671")]
    public void PhoneNormalizer_RejectsInvalidNumbers(string input)
    {
        Assert.Null(PhoneNormalizer.NormalizeIranPhone(input));
    }

    [Fact]
    public void PasswordHashHelper_HashesAndVerifiesPassword()
    {
        var hash = PasswordHashHelper.Hash("SuperSecret123!");

        Assert.True(PasswordHashHelper.Verify("SuperSecret123!", hash));
        Assert.False(PasswordHashHelper.Verify("WrongPassword", hash));
    }

    [Fact]
    public void JwtTokenService_GeneratesAccessAndRefreshTokens()
    {
        var service = new JwtTokenService(Microsoft.Extensions.Options.Options.Create(new JwtOptions
        {
            Issuer = "Chikado.Api",
            Audience = "Chikado.Web",
            SigningKey = "test_signing_key_with_at_least_32_chars_length",
            AccessTokenMinutes = 15,
            RefreshTokenDays = 14
        }));

        var user = new User
        {
            Username = "sadra",
            PhoneNumber = "+989123456789",
            Name = "Sadra",
            PasswordHash = "hash",
            BirthDate = new DateOnly(1998, 1, 1),
            Role = UserRole.Admin
        };

        var tokens = service.GenerateTokens(user);
        Assert.False(string.IsNullOrWhiteSpace(tokens.AccessToken));
        Assert.False(string.IsNullOrWhiteSpace(tokens.RefreshToken));
        Assert.NotEqual(tokens.RefreshToken, service.HashRefreshToken(tokens.RefreshToken));
    }

    [Theory]
    [InlineData("Mock", "1111", true)]
    [InlineData("Mock", "۱۱۱۱", true)]
    [InlineData("Mock", "2222", false)]
    [InlineData("Melipayamak", "1111", false)]
    public void RedisOtpService_MockBypassRespectsProviderAndCode(string provider, string code, bool expected)
    {
        var options = new SmsOptions { Provider = provider, MockBypassCode = "1111" };
        Assert.Equal(expected, RedisOtpService.IsMockBypassMatch(options, code));
    }

    [Theory]
    [InlineData("Ali.Reza_98", "ali.reza_98")]
    [InlineData("  sara_mohammadi  ", "sara_mohammadi")]
    [InlineData("user123", "user123")]
    public void UsernameValidator_NormalizesValidUsernames(string input, string expected)
    {
        var result = PhoneNormalizer.NormalizeAndValidateUsername(input, out var error);
        Assert.Equal(expected, result);
        Assert.Null(error);
    }

    [Theory]
    [InlineData("+989123456789", "09123456789")]
    [InlineData("00989123456789", "09123456789")]
    [InlineData("09123456789", "09123456789")]
    public void MelipayamakSmsSender_FormatsLocalIranPhone(string input, string expected)
    {
        Assert.Equal(expected, MelipayamakSmsSender.ToLocalIranPhone(input));
    }

    [Theory]
    [InlineData("""{"recId":123456789012345,"status":"ارسال شد"}""", true)]
    [InlineData("""{"recId":"987654321","status":"OK"}""", true)]
    [InlineData("""{"recId":0,"status":"خطای الگو"}""", false)]
    [InlineData("""{"status":"invalid api key"}""", false)]
    [InlineData("", false)]
    public void MelipayamakSmsSender_ParsesConsoleSharedResponse(string body, bool expected)
    {
        Assert.Equal(expected, MelipayamakSmsSender.IsConsoleSharedSuccess(body, out _));
    }

    [Theory]
    [InlineData("""{"Value":"109283475912345","RetStatus":1,"StrRetStatus":"Ok"}""", true)]
    [InlineData("""{"Value":"0","RetStatus":0,"StrRetStatus":"Invalid"}""", false)]
    [InlineData("""{"Value":"-4","RetStatus":1,"StrRetStatus":"Ok"}""", false)]
    [InlineData("""{"Value":"2","RetStatus":1,"StrRetStatus":"LowCredit"}""", false)]
    public void MelipayamakSmsSender_ParsesClassicResponse(string body, bool expected)
    {
        Assert.Equal(expected, MelipayamakSmsSender.IsClassicSuccess(body));
    }

    [Theory]
    [InlineData("")]
    [InlineData("ab")]
    [InlineData("سارا")]
    [InlineData("ali reza")]
    [InlineData("@alireza")]
    [InlineData(".alireza")]
    [InlineData("alireza.")]
    [InlineData("ali..reza")]
    [InlineData("123456")]
    [InlineData("1ali")]
    [InlineData("98_alireza")]
    [InlineData("ali-reza")]
    [InlineData("a_very_long_username_over_30_chars")]
    public void UsernameValidator_RejectsInvalidUsernames(string input)
    {
        var result = PhoneNormalizer.NormalizeAndValidateUsername(input, out var error);
        Assert.Null(result);
        Assert.False(string.IsNullOrWhiteSpace(error));
    }
}
