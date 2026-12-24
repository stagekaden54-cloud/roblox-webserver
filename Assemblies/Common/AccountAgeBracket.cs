using System;

namespace Common
{
    /// <summary>
    /// Matches /my/account/json: 1 for under-13 accounts, 2 otherwise.
    /// </summary>
    public static class AccountAgeBracket
    {
        public static int FromBirthday(DateTime? birthday, DateTime? utcNow = null)
        {
            if (!birthday.HasValue)
                return 2;

            var now = utcNow ?? DateTime.UtcNow;
            return birthday.Value.AddYears(13) > now ? 1 : 2;
        }
    }
}
