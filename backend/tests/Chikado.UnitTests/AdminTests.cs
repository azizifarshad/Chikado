using Chikado.Application.Admin;
using Xunit;

namespace Chikado.UnitTests;

public sealed class AdminTests
{
    [Theory]
    [InlineData("fishiaz", "+989120000000", true)]
    [InlineData("Fishiaz", "+989120000000", true)]
    [InlineData("other_user", "+989199857900", true)]
    [InlineData("fishiaz", "+989199857900", true)]
    [InlineData("mahtab", "+989120000000", true)]
    [InlineData("Mahtab", "+989120000000", true)]
    [InlineData("other_user", "+989129384246", true)]
    [InlineData("mahtab", "+989129384246", true)]
    [InlineData("sadra", "+989120000000", false)]
    [InlineData("", "", false)]
    [InlineData(null, null, false)]
    public void AdminIdentity_MatchesDesignatedAdminAccount(string? username, string? phoneNumber, bool expected)
    {
        Assert.Equal(expected, AdminIdentity.IsDesignatedAdmin(username, phoneNumber));
    }
}
