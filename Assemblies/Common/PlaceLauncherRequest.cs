using System;

namespace Common
{
    /// <summary>
    /// Normalizes PlaceLauncher query values used by the 2016 desktop, Android, and iOS clients.
    /// </summary>
    public static class PlaceLauncherRequest
    {
        public static bool IsCheckGameJobStatus(string? request)
        {
            return string.Equals(request, "CheckGameJobStatus", StringComparison.OrdinalIgnoreCase);
        }

        public static bool IsFollowUser(string? request)
        {
            return string.Equals(request, "RequestFollowUser", StringComparison.OrdinalIgnoreCase);
        }

        public static string? FirstJobId(params string?[] values)
        {
            if (values == null)
                return null;

            foreach (var value in values)
            {
                if (!string.IsNullOrWhiteSpace(value))
                    return value.Trim();
            }

            return null;
        }
    }
}
