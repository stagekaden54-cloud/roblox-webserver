using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System;
using Microsoft.Extensions.Configuration;
using Games;
using System.Threading.Tasks;

namespace Api.Controllers
{
    [ApiController]
    [Route("sign-out")]
    public class SignOutController : ControllerBase
    {
        // POST /sign-out/v1
        [HttpPost("v1")]
        public async Task<IActionResult> SignOutV1([FromServices] IConfiguration config, [FromServices] TokenService tokenService)
        {
            // Revoke the server-side session before reporting a successful logout.
            var sessionToken = Request.Cookies[".ROBLOSECURITY"];
            if (!string.IsNullOrWhiteSpace(sessionToken))
            {
                try
                {
                    await tokenService.RevokeSessionAsync(sessionToken);
                }
                catch
                {
                    // Do not report a successful logout if the server-side session
                    // could not be invalidated. The browser cookie is still cleared below.
                    ExpireSessionCookie(config);
                    return StatusCode(503, new { errors = new[] { new { code = 9, message = "Unable to complete logout. Please try again." } } });
                }
            }

            ExpireSessionCookie(config);
            return Ok();
        }

        private void ExpireSessionCookie(IConfiguration config)
        {
            
            var rawCookieDomain = config["Auth:CookieDomain"];
            var normalizedCookieDomain = string.IsNullOrWhiteSpace(rawCookieDomain)
                ? null
                : "." + rawCookieDomain.Trim().TrimStart('.');
            Response.Cookies.Append(
                ".ROBLOSECURITY",
                string.Empty,
                new CookieOptions
                {
                    HttpOnly = true,
                    Secure = true,
                    SameSite = SameSiteMode.Lax,
                    Expires = DateTimeOffset.UnixEpoch,
                    MaxAge = TimeSpan.Zero,
                    Path = "/",
                    Domain = normalizedCookieDomain
                }
            );

        }
    }
}
