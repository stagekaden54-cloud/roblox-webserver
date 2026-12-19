using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using GameTokenService = Games.TokenService;
using Microsoft.Extensions.Configuration;
using Npgsql;
using Xunit;

namespace TokenService.IntegrationTests;

public sealed class SessionRevocationTests : IAsyncLifetime
{
    private readonly string _adminConnectionString =
        Environment.GetEnvironmentVariable("TEST_DATABASE")
        ?? "Host=localhost;Port=5432;Database=postgres;Username=postgres;Password=postgres";

    private readonly string _schema = "session_tests_" + Guid.NewGuid().ToString("N");
    private string _testConnectionString = string.Empty;
    private GameTokenService _service = null!;

    public async Task InitializeAsync()
    {
        await using (var admin = new NpgsqlConnection(_adminConnectionString))
        {
            await admin.OpenAsync();
            await using var createSchema = new NpgsqlCommand($"CREATE SCHEMA \"{_schema}\"", admin);
            await createSchema.ExecuteNonQueryAsync();
        }

        var builder = new NpgsqlConnectionStringBuilder(_adminConnectionString)
        {
            SearchPath = _schema
        };
        _testConnectionString = builder.ConnectionString;

        await using (var conn = new NpgsqlConnection(_testConnectionString))
        {
            await conn.OpenAsync();
            const string schemaSql = @"
                CREATE TABLE sessions (
                    token TEXT PRIMARY KEY,
                    user_id BIGINT NOT NULL,
                    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
                    expires_at TIMESTAMPTZ NOT NULL,
                    last_ip INET NULL
                );";
            await using var setup = new NpgsqlCommand(schemaSql, conn);
            await setup.ExecuteNonQueryAsync();
        }

        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:Default"] = _testConnectionString
            })
            .Build();

        _service = new GameTokenService(configuration);
    }

    public async Task DisposeAsync()
    {
        await using var admin = new NpgsqlConnection(_adminConnectionString);
        await admin.OpenAsync();
        await using var dropSchema = new NpgsqlCommand($"DROP SCHEMA IF EXISTS \"{_schema}\" CASCADE", admin);
        await dropSchema.ExecuteNonQueryAsync();
    }

    [Fact]
    public async Task RevokedSession_IsRejectedBySubsequentValidation()
    {
        var token = await _service.CreateSessionAsync(42);

        Assert.NotNull(token);
        Assert.Equal(42L, await _service.ValidateSessionAsync(token));

        await _service.RevokeSessionAsync(token);

        Assert.Null(await _service.ValidateSessionAsync(token));
    }

    [Fact]
    public async Task RevokingOneSession_DoesNotRevokeAnotherSessionForSameUser()
    {
        var firstToken = await _service.CreateSessionAsync(42);
        var secondToken = await _service.CreateSessionAsync(42);

        await _service.RevokeSessionAsync(firstToken);

        Assert.Null(await _service.ValidateSessionAsync(firstToken));
        Assert.Equal(42L, await _service.ValidateSessionAsync(secondToken));
    }

    [Fact]
    public async Task RevokingUnknownSession_IsSafe()
    {
        await _service.RevokeSessionAsync("session-token-that-does-not-exist");
    }
}
