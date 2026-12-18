using System;
using System.Globalization;

namespace BoomSmash
{
    /// Dates and names the leaderboard shows. Its numbers come from BSBackend.
    public static class BSRankData
    {
        public const int BoardSize = 50;

        /// A week ends on Monday 00:00 and a month on the 1st 00:00, both UTC, the same moment for everyone.
        public static TimeSpan WeekLeft
        {
            get
            {
                var now = DateTime.UtcNow;
                return now.Date.AddDays(7 - ((int)now.DayOfWeek + 6) % 7) - now;
            }
        }

        public static TimeSpan MonthLeft
        {
            get
            {
                var now = DateTime.UtcNow;
                return new DateTime(now.Year, now.Month, 1, 0, 0, 0, DateTimeKind.Utc).AddMonths(1) - now;
            }
        }

        public static string Short(TimeSpan left) => left.Days > 0 ? $"{left.Days}d {left.Hours}h" : $"{left.Hours}h {left.Minutes}m";

        /// "2026-11" → "November 2026".
        public static string MonthName(string month) =>
            DateTime.TryParseExact(month, "yyyy-MM", CultureInfo.InvariantCulture, DateTimeStyles.None, out var d) ? d.ToString("MMMM yyyy", CultureInfo.InvariantCulture) : month;

        public static string CountryName(string code)
        {
            if (code == "TR") return "Turkey";
            try { return new RegionInfo(code).EnglishName; }
            catch (ArgumentException) { return code; }
        }
    }
}
