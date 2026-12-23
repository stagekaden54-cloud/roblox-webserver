using System;
using System.Collections.Generic;
using System.Security.Claims;
using System.Threading.Tasks;
using Api.Services;
using GameTokenService = Games.TokenService;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Npgsql;
using Xunit;

namespace TokenService.IntegrationTests;

public sealed class CurrentUserServiceTests : IAsyncLifetime
{
    private readonly string _adminConnectionString =
        Environment.GetEnvironmentVariable("TEST_DATABASE")
        ?? "Host=localhost;Port=5432;Database=postgres;Username=postgres;Password=postgres";

    private readonly string _schema = "current_user_tests_" + Guid.NewGuid().ToString("N");
    private string _testConnectionString = string.Empty;
    private GameTokenService _tokenService = null!;
    private CurrentUserService _currentUserService = null!;
    private DefaultHttpContext _httpContext = null!;
    private IHttpContextAccessor _httpContextAccessor = null!;

    public async Task InitializeAsync()
    {
        await using (var admin = new NpgsqlConnection(_adminConnectionString))
        {
            await admin.OpenAsync();
            await using var createSchema = new NpgsqlCommand($"CREATE SCHEMA \"{_schema}\"", admin);
            await createSchema.ExecuteNonQueryAsync();
        }

        var builder = new NpgsqlConnectionStringBuilder(_adminConnectionString) { SearchPath = _schema };
        _testConnectionString = builder.ConnectionString;

        await using (var conn = new NpgsqlConnection(_testConnectionString))
        {
            await conn.OpenAsync();
            await using var setup = new NpgsqlCommand(@"
                CREATE TABLE sessions (
                    token TEXT PRIMARY KEY,
                    user_id BIGINT NOT NULL,
                    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
                    expires_at TIMESTAMPTZ NOT NULL,
                    last_ip INET NULL
                );", conn);
            await setup.ExecuteNonQueryAsync();
        }

        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:Default"] = _testConnectionString
            })
            .Build();

        _tokenService = new GameTokenService(configuration);
        await _tokenService.InitializeAsync();
        _httpContextAccessor = new HttpContextAccessor();
        _httpContext = new DefaultHttpContext();
        _httpContextAccessor.HttpContext = _httpContext;
        _currentUserService = new CurrentUserService(_httpContextAccessor, _tokenService);
    }

    public async Task DisposeAsync()
    {
        await using var admin = new NpgsqlConnection(_adminConnectionString);
        await admin.OpenAsync();
        await using var dropSchema = new NpgsqlCommand($"DROP SCHEMA IF EXISTS \"{_schema}\" CASCADE", admin);
        await dropSchema.ExecuteNonQueryAsync();
    }

    private void AttachHttpContext()
    {
        // HttpContextAccessor uses AsyncLocal; assign the context inside each
        // test's execution context rather than relying on async fixture setup.
        _httpContextAccessor.HttpContext = _httpContext;
        Assert.Same(_httpContext, _httpContextAccessor.HttpContext);
    }

    [Fact]
    public async Task NameIdentifierClaimWithoutSessionCookie_IsNotAuthenticated()
    {
        AttachHttpContext();
        _httpContext.User = new ClaimsPrincipal(new ClaimsIdentity(
            new[] { new Claim(ClaimTypes.NameIdentifier, "42") }, "unvalidated-test"));

        Assert.Equal(0L, await _currentUserService.GetUserIdAsync());
    }

    [Fact]
    public async Task ValidRoblosecurityCookie_ResolvesDatabaseSession()
    {
        AttachHttpContext();
        var token = await _tokenService.CreateSessionAsync(42);
        Assert.Equal(42L, await _tokenService.ValidateSessionAsync(token));
        _httpContext.Request.Headers["Cookie"] = $".ROBLOSECURITY={token}";
        Assert.True(_httpContext.Request.Cookies.TryGetValue(".ROBLOSECURITY", out var parsedCookie));
        Assert.Equal(token, parsedCookie);

        Assert.Equal(42L, await _currentUserService.GetUserIdAsync());
    }

    [Fact]
    public async Task ValidPuppysecurityCookie_ResolvesDatabaseSession()
    {
        AttachHttpContext();
        var token = await _tokenService.CreateSessionAsync(43);
        Assert.Equal(43L, await _tokenService.ValidateSessionAsync(token));
        _httpContext.Request.Headers["Cookie"] = $".PUPPYSECURITY={token}";
        Assert.True(_httpContext.Request.Cookies.TryGetValue(".PUPPYSECURITY", out var parsedCookie));
        Assert.Equal(token, parsedCookie);

        Assert.Equal(43L, await _currentUserService.GetUserIdAsync());
    }

    [Fact]
    public async Task RevokedCookie_IsNotAuthenticated()
    {
        AttachHttpContext();
        var token = await _tokenService.CreateSessionAsync(44);
        await _tokenService.RevokeSessionAsync(token);
        _httpContext.Request.Headers.Cookie = $".ROBLOSECURITY={token}";

        Assert.Equal(0L, await _currentUserService.GetUserIdAsync());
    }
}
