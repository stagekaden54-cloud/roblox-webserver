using System;
using Common;
using Xunit;

namespace TokenService.IntegrationTests;

public sealed class AccountAgeBracketTests
{
    private static readonly DateTime Now = new(2026, 12, 23, 0, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Under13Birthday_ReturnsOne()
    {
        Assert.Equal(1, AccountAgeBracket.FromBirthday(new DateTime(2016, 12, 24), Now));
    }

    [Fact]
    public void ThirteenOrOlderBirthday_ReturnsTwo()
    {
        Assert.Equal(2, AccountAgeBracket.FromBirthday(new DateTime(2013, 12, 23), Now));
    }

    [Fact]
    public void MissingBirthday_MatchesAccountJsonDefault()
    {
        Assert.Equal(2, AccountAgeBracket.FromBirthday(null, Now));
    }
}
