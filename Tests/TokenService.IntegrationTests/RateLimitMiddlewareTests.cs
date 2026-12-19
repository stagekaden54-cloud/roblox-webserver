using System.IO;
using System.Net;
using System.Threading.Tasks;
using Api.Middleware;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;
using Xunit;

namespace TokenService.IntegrationTests;

public sealed class RateLimitMiddlewareTests
{
    [Fact]
    public async Task SpoofedForwardedForHeader_CannotBypassPerIpRateLimit()
    {
        var middleware = new RateLimitMiddleware(
            _ => Task.CompletedTask,
            Options.Create(new RateLimitOptions { MaxRequests = 1, WindowSeconds = 60 }));

        var first = CreateContext("198.51.100.10");
        first.Request.Headers["X-Forwarded-For"] = "203.0.113.1";
        await middleware.InvokeAsync(first);
        Assert.Equal(StatusCodes.Status200OK, first.Response.StatusCode);

        var second = CreateContext("198.51.100.10");
        second.Request.Headers["X-Forwarded-For"] = "203.0.113.2";
        await middleware.InvokeAsync(second);
        Assert.Equal(StatusCodes.Status429TooManyRequests, second.Response.StatusCode);
    }

    private static DefaultHttpContext CreateContext(string remoteIp)
    {
        var context = new DefaultHttpContext();
        context.Connection.RemoteIpAddress = IPAddress.Parse(remoteIp);
        context.Response.Body = new MemoryStream();
        return context;
    }
}
