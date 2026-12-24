using System;

namespace Common
{
    public enum PlaceLauncherJobPollKind
    {
        Waiting = 1,
        Ready = 2,
        Terminal = 4
    }

    /// <summary>
    /// Classifies an Arbiter job so PlaceLauncher can keep polling only while a server is still starting.
    /// </summary>
    public static class PlaceLauncherJobPoll
    {
        public static PlaceLauncherJobPollKind Classify(bool found, string? status)
        {
            if (!found)
                return PlaceLauncherJobPollKind.Terminal;

            if (string.Equals(status, "running", StringComparison.OrdinalIgnoreCase))
                return PlaceLauncherJobPollKind.Ready;

            if (string.Equals(status, "starting", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(status, "loading", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(status, "pending", StringComparison.OrdinalIgnoreCase))
            {
                return PlaceLauncherJobPollKind.Waiting;
            }

            return PlaceLauncherJobPollKind.Terminal;
        }
    }
}
