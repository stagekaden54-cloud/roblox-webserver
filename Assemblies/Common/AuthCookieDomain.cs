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
            var host = NormalizeHost(requestHost);
            if (IsHostOnly(host))
                return null;

            if (!string.IsNullOrWhiteSpace(configuredDomain))
            {
                var trimmed = configuredDomain.Trim().TrimStart('.');
                if (string.IsNullOrEmpty(trimmed))
                    return null;

                if (!string.IsNullOrEmpty(host) && HostMatchesDomain(host, trimmed))
                    return "." + trimmed;

                return null;
            }

            if (string.IsNullOrEmpty(host))
                return null;

            var parts = host.Split('.');
            if (parts.Length < 2)
                return null;

            return "." + parts[parts.Length - 2] + "." + parts[parts.Length - 1];
        }

        private static string? NormalizeHost(string? requestHost)
        {
            if (string.IsNullOrWhiteSpace(requestHost))
                return null;

            var host = requestHost.Trim();
            var colon = host.IndexOf(':');
            if (colon >= 0)
                host = host.Substring(0, colon);

            return host;
        }

        private static bool IsHostOnly(string? host)
        {
            if (string.IsNullOrEmpty(host))
                return false;

            if (host.Equals("localhost", StringComparison.OrdinalIgnoreCase))
                return true;

            return IPAddress.TryParse(host, out _);
        }

        private static bool HostMatchesDomain(string host, string domain)
        {
            return host.Equals(domain, StringComparison.OrdinalIgnoreCase)
                || host.EndsWith("." + domain, StringComparison.OrdinalIgnoreCase);
        }
    }
}
