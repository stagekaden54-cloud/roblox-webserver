using GameTokenService = Games.TokenService;
using Microsoft.AspNetCore.Http;

namespace Api.Services;

public class CurrentUserService
{
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly GameTokenService _tokenService;

    public CurrentUserService(IHttpContextAccessor httpContextAccessor, GameTokenService tokenService)
    {
        _httpContextAccessor = httpContextAccessor;
        _tokenService = tokenService;
    }

    public async Task<long> GetUserIdAsync()
    {
        var httpContext = _httpContextAccessor.HttpContext;
        if (httpContext == null)
            return 0;

        // Session identity must come from a live database-backed cookie.
        // Do not trust a NameIdentifier claim here: this API does not configure
        // an authentication handler that validates such claims against sessions.
        foreach (var cookieName in new[] { ".ROBLOSECURITY", ".PUPPYSECURITY" })
        {
            var cookie = httpContext.Request.Cookies[cookieName];
            if (string.IsNullOrWhiteSpace(cookie))
                continue;

            var userId = await _tokenService.ValidateSessionAsync(cookie);
            if (userId.HasValue && userId.Value > 0)
                return userId.Value;
        }

        return 0;
    }
}
