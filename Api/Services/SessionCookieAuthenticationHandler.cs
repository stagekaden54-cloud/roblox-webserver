using System.Globalization;
using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;
using GameTokenService = Games.TokenService;

namespace Api.Services;

/// <summary>
/// Authenticates only database-backed session cookies. Client-supplied identity
/// claims and Xbox XUID headers are never accepted as authentication evidence.
/// </summary>
public sealed class SessionCookieAuthenticationHandler : AuthenticationHandler<AuthenticationSchemeOptions>
{
    private readonly GameTokenService _tokenService;

    public SessionCookieAuthenticationHandler(
        IOptionsMonitor<AuthenticationSchemeOptions> options,
        ILoggerFactory logger,
        UrlEncoder encoder,
        GameTokenService tokenService)
        : base(options, logger, encoder)
    {
        _tokenService = tokenService;
    }

    protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        var foundCookie = false;
        foreach (var cookieName in new[] { ".ROBLOSECURITY", ".PUPPYSECURITY" })
        {
            var token = Request.Cookies[cookieName];
            if (string.IsNullOrWhiteSpace(token))
                continue;

            foundCookie = true;
            try
            {
                var userId = await _tokenService.ValidateSessionAsync(token);
                if (!userId.HasValue || userId.Value <= 0)
                    continue;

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
                // Try the other supported cookie; no claim is trusted without DB validation.
            }
        }

        return foundCookie
            ? AuthenticateResult.Fail("No valid database-backed session cookie was supplied.")
            : AuthenticateResult.NoResult();
    }
}
