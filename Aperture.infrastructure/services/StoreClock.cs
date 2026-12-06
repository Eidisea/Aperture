using System;

namespace Aperture.infrastructure.services
{
    /// <summary>
    /// The store's date and time (Appendix E2): UTC+08:00 with no daylight saving ("Singapore Standard Time", the same offset as
    /// the Philippines), whatever clock the server runs on. The API uses it for "today", due dates and the time a record is made,
    /// so a sale rung up at 06:30 in the store is not filed under yesterday by a server on UTC+01:00.
    /// </summary>
    public static class StoreClock
    {
        public static readonly TimeZoneInfo Zone = FindZone();

        /// <summary>The store's local time now (DateTimeKind.Unspecified: it is the store's time, not this server's).</summary>
        public static DateTime Now => TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, Zone);

        /// <summary>The store's date today.</summary>
        public static DateTime Today => Now.Date;

        private static TimeZoneInfo FindZone()
        {
            foreach (var id in new[] { "Singapore Standard Time", "Asia/Manila", "Asia/Singapore" })
            {
                try { return TimeZoneInfo.FindSystemTimeZoneById(id); }
                catch (TimeZoneNotFoundException) { }
                catch (InvalidTimeZoneException) { }
            }
            return TimeZoneInfo.CreateCustomTimeZone("UTC+08", TimeSpan.FromHours(8), "UTC+08:00", "UTC+08:00");
        }
    }
}
