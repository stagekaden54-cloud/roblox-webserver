using Common;
using Xunit;

namespace TokenService.IntegrationTests;

public sealed class AuthCookieDomainTests
{
    [Fact]
    public void ConfiguredDomain_IsNormalizedWithLeadingDot()
    {
        Assert.Equal(".freblx.com", AuthCookieDomain.Resolve("freblx.com", "www.freblx.com"));
        Assert.Equal(".freblx.com", AuthCookieDomain.Resolve(".freblx.com", "m.freblx.com"));
    }

    [Fact]
    public void EmptyConfig_DerivesParentDomainFromMobileHost()
    {
        Assert.Equal(".freblx.com", AuthCookieDomain.Resolve("", "www.freblx.com"));
        Assert.Equal(".freblx.com", AuthCookieDomain.Resolve(null, "m.freblx.com:5077"));
    }

    [Fact]
    public void LocalAndIpHosts_StayHostOnly()
    {
        Assert.Null(AuthCookieDomain.Resolve("", "localhost"));
        Assert.Null(AuthCookieDomain.Resolve("", "127.0.0.1"));
        Assert.Null(AuthCookieDomain.Resolve("", "192.168.1.20:5077"));
    }

    [Fact]
    public void ConfiguredPublicDomain_IsIgnoredForLocalAndIpHosts()
    {
        Assert.Null(AuthCookieDomain.Resolve(".freblx.com", "localhost"));
        Assert.Null(AuthCookieDomain.Resolve(".freblx.com", "127.0.0.1"));
        Assert.Null(AuthCookieDomain.Resolve("freblx.com", "192.168.1.20:5077"));
    }

    [Fact]
    public void ConfiguredDomain_IsIgnoredWhenItDoesNotSuffixTheRequestHost()
    {
        Assert.Null(AuthCookieDomain.Resolve(".freblx.com", "www.example.com"));
    }
}
