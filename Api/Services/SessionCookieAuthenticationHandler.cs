using System.Globalization;
using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;
using Games;

namespace Api.Services;

/// <summary>
/// Authenticates only database-backed session cookies. Client-supplied identity
/// claims and Xbox XUID headers are never accepted as authentication evidence.
/// </summary>
public sealed class SessionCookieAuthenticationHandler : AuthenticationHandler<AuthenticationSchemeOptions>
{
    private readonly TokenService _tokenService;

    public SessionCookieAuthenticationHandler(
        IOptionsMonitor<AuthenticationSchemeOptions> options,
        ILoggerFactory logger,
        UrlEncoder encoder,
        TokenService tokenService)
        : base(options, logger, encoder)
    {
        _tokenService = tokenService;
    }

    protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        string? token = null;
        foreach (var cookieName in new[] { ".ROBLOSECURITY", ".PUPPYSECURITY" })
        {
            var candidate = Request.Cookies[cookieName];
            if (!string.IsNullOrWhiteSpace(candidate))
            {
                token = candidate;
                break;
            }
        }

        if (string.IsNullOrWhiteSpace(token))
            return AuthenticateResult.NoResult();

        try
        {
            var userId = await _tokenService.ValidateSessionAsync(token);
            if (!userId.HasValue || userId.Value <= 0)
                return AuthenticateResult.Fail("Invalid or revoked session cookie.");

            var claims = new[]
            {
                new Claim(ClaimTypes.NameIdentifier, userId.Value.ToString(CultureInfo.InvariantCulture))
            };
            var identity = new ClaimsIdentity(claims, Scheme.Name);
            var principal = new ClaimsPrincipal(identity);
            var ticket = new AuthenticationTicket(principal, Scheme.Name);
            return AuthenticateResult.Success(ticket);
        }
        catch
        {
            return AuthenticateResult.Fail("Session validation failed.");
        }
    }
}
