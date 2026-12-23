using System;
using System.Net;

namespace Common
{
    /// <summary>
    /// Resolves the Domain attribute for .ROBLOSECURITY so a login on www.* is visible to m.* and api.*.
    /// </summary>
    public static class AuthCookieDomain
    {
        public static string? Resolve(string? configuredDomain, string? requestHost)
        {
            if (!string.IsNullOrWhiteSpace(configuredDomain))
            {
                var trimmed = configuredDomain.Trim().TrimStart('.');
                return string.IsNullOrEmpty(trimmed) ? null : "." + trimmed;
            }

            if (string.IsNullOrWhiteSpace(requestHost))
                return null;

            var host = requestHost.Trim();
            var colon = host.IndexOf(':');
            if (colon >= 0)
                host = host.Substring(0, colon);

            if (host.Equals("localhost", StringComparison.OrdinalIgnoreCase))
                return null;

            if (IPAddress.TryParse(host, out _))
                return null;

            var parts = host.Split('.');
            if (parts.Length < 2)
                return null;

            return "." + parts[parts.Length - 2] + "." + parts[parts.Length - 1];
        }
    }
}
