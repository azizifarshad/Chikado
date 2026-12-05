using Chikado.Infrastructure.Users;
using Xunit;

namespace Chikado.UnitTests;

public sealed class UserSearchNormalizationTests
{
    [Theory]
    [InlineData("farshad", "farshad")]
    [InlineData("  @Farshad  ", "farshad")]
    [InlineData("@farshad", "farshad")]
    [InlineData("   ", "")]
    public void NormalizeExactUsernameQuery_NormalizesWithoutWildcards(string input, string expected)
    {
        Assert.Equal(expected, UserProfileService.NormalizeExactUsernameQuery(input));
    }
}
