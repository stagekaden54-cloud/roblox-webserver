using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System;
using Microsoft.Extensions.Configuration;

namespace Api.Controllers
{
    [ApiController]
    [Route("sign-out")]
    public class SignOutController : ControllerBase
    {
        // POST /sign-out/v1
        [HttpPost("v1")]
        public IActionResult SignOutV1([FromServices] IConfiguration config)
        {
            // Expire the session cookie
            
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

            return Ok();
        }
    }
}
