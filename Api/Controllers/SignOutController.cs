using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System;
using Microsoft.Extensions.Configuration;
using Common;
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
            // CurrentUserService accepts both cookie names, so logout must revoke
            // every session cookie the API recognizes before reporting success.
            var sessionCookies = new[] { ".ROBLOSECURITY", ".PUPPYSECURITY" };

            try
            {
                foreach (var cookieName in sessionCookies)
                {
                    var sessionToken = Request.Cookies[cookieName];
                    if (!string.IsNullOrWhiteSpace(sessionToken))
                        await tokenService.RevokeSessionAsync(sessionToken);
                }
            }
            catch
            {
                // Do not report success if any presented session could not be revoked.
                foreach (var cookieName in sessionCookies)
                    ExpireSessionCookie(config, cookieName);

                return StatusCode(503, new { errors = new[] { new { code = 9, message = "Unable to complete logout. Please try again." } } });
            }

            foreach (var cookieName in sessionCookies)
                ExpireSessionCookie(config, cookieName);

            return Ok();
        }

        private void ExpireSessionCookie(IConfiguration config, string cookieName)
        {
            var normalizedCookieDomain = AuthCookieDomain.Resolve(config["Auth:CookieDomain"], Request.Host.Host);
            Response.Cookies.Append(
                cookieName,
                string.Empty,
                new CookieOptions
                {
                    HttpOnly = true,
                    Secure = Request.IsHttps,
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
