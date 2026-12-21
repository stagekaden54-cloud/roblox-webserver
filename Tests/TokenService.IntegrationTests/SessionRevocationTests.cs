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
        await _service.InitializeAsync();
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

    [Fact]
    public async Task ExpiredSession_IsRejected()
    {
        var token = await _service.CreateSessionAsync(42);

        await using (var conn = new NpgsqlConnection(_testConnectionString))
        {
            await conn.OpenAsync();
            await using var expire = new NpgsqlCommand(
                "UPDATE sessions SET expires_at = NOW() - INTERVAL '1 second' WHERE token_hash = @token_hash", conn);
            expire.Parameters.AddWithValue("token_hash", ComputeTokenHash(token));
            await expire.ExecuteNonQueryAsync();
        }

        Assert.Null(await _service.ValidateSessionAsync(token));
    }

    [Fact]
    public async Task ValidSession_ExtendsExpirationAfterValidation()
    {
        var token = await _service.CreateSessionAsync(42);

        await using (var conn = new NpgsqlConnection(_testConnectionString))
        {
            await conn.OpenAsync();
            await using var shorten = new NpgsqlCommand(
                "UPDATE sessions SET expires_at = NOW() + INTERVAL '5 minutes' WHERE token_hash = @token_hash", conn);
            shorten.Parameters.AddWithValue("token_hash", ComputeTokenHash(token));
            await shorten.ExecuteNonQueryAsync();
        }

        Assert.Equal(42L, await _service.ValidateSessionAsync(token));

        await using (var conn = new NpgsqlConnection(_testConnectionString))
        {
            await conn.OpenAsync();
            await using var readExpiration = new NpgsqlCommand(
                "SELECT expires_at > NOW() + INTERVAL '300 days' FROM sessions WHERE token_hash = @token_hash", conn);
            readExpiration.Parameters.AddWithValue("token_hash", ComputeTokenHash(token));
            Assert.True((bool)(await readExpiration.ExecuteScalarAsync())!);
        }
    }

    [Fact]
    public async Task NewSession_StoresOnlyTokenHash()
    {
        var token = await _service.CreateSessionAsync(42);
        await using var conn = new NpgsqlConnection(_testConnectionString);
        await conn.OpenAsync();
        await using var check = new NpgsqlCommand(@"
            SELECT token <> @raw_token AND token_hash = @token_hash
            FROM sessions WHERE token_hash = @token_hash", conn);
        check.Parameters.AddWithValue("raw_token", token);
        check.Parameters.AddWithValue("token_hash", ComputeTokenHash(token));
        Assert.True((bool)(await check.ExecuteScalarAsync())!);
    }

    [Fact]
    public async Task InitializeAsync_MigratesLegacyPlaintextSessionWithoutLoggingUserOut()
    {
        const string legacyToken = "sess_legacy-token-for-migration-test";
        await using (var conn = new NpgsqlConnection(_testConnectionString))
        {
            await conn.OpenAsync();
            await using var allowLegacy = new NpgsqlCommand(
                "ALTER TABLE sessions ALTER COLUMN token_hash DROP NOT NULL", conn);
            await allowLegacy.ExecuteNonQueryAsync();
            await using var insert = new NpgsqlCommand(@"
                INSERT INTO sessions (token, token_hash, user_id, expires_at)
                VALUES (@token, NULL, 84, NOW() + INTERVAL '1 day')", conn);
            insert.Parameters.AddWithValue("token", legacyToken);
            await insert.ExecuteNonQueryAsync();
        }

        await _service.InitializeAsync();
        Assert.Equal(84L, await _service.ValidateSessionAsync(legacyToken));

        await using (var conn = new NpgsqlConnection(_testConnectionString))
        {
            await conn.OpenAsync();
            await using var check = new NpgsqlCommand(@"
                SELECT count(*) = 0 FROM sessions
                WHERE token = @legacy_token OR token_hash IS NULL", conn);
            check.Parameters.AddWithValue("legacy_token", legacyToken);
            Assert.True((bool)(await check.ExecuteScalarAsync())!);
        }
    }

    private static string ComputeTokenHash(string token)
    {
        using var sha256 = System.Security.Cryptography.SHA256.Create();
        var bytes = sha256.ComputeHash(System.Text.Encoding.UTF8.GetBytes(token));
        return BitConverter.ToString(bytes).Replace("-", "").ToLowerInvariant();
    }

    [Fact]
    public async Task InitializeAsync_CreatesMissingSessionsTableAndIsIdempotent()
    {
        await using (var conn = new NpgsqlConnection(_testConnectionString))
        {
            await conn.OpenAsync();
            await using var drop = new NpgsqlCommand("DROP TABLE sessions", conn);
            await drop.ExecuteNonQueryAsync();
        }

        await _service.InitializeAsync();
        await _service.InitializeAsync();

        await using (var conn = new NpgsqlConnection(_testConnectionString))
        {
            await conn.OpenAsync();
            await using var check = new NpgsqlCommand(
                "SELECT to_regclass('sessions') IS NOT NULL", conn);
            Assert.True((bool)(await check.ExecuteScalarAsync())!);
        }
    }
}
