using System;
using System.Globalization;
using System.Linq;
using Aperture_CRM.Models.AdminClient.StoreAdministration;
using Aperture_CRM.Models.Manager.ReportsAndAnalytics;
using Aperture_CRM.Models.Shared.Auth;
using Aperture_CRM.Models.Shared.MessageStaff;
using Aperture_CRM.Models.Shared.ReportsAndAnalytics;
using Aperture_CRM.Models.SuperAdmin.PlatformAdministration;

namespace Aperture_CRM.Models.Shared.Common
{
    /// <summary>How money and dates read in lists and panels.</summary>
    public static class Formats
    {
        /// <summary>₱184,370 in the summary row (whole pesos), ₱92,990.00 in lists.</summary>
        public static string Peso(decimal amount, bool full = false) =>
            "₱" + amount.ToString(full || amount != Math.Round(amount) ? "#,##0.00" : "#,##0", CultureInfo.InvariantCulture);

        /// <summary>"Today", "Nov 2", or "—".</summary>
        public static string ShortDate(DateTime? date) =>
            date == null ? "—" : date.Value.Date == DateTime.Today ? "Today" : date.Value.ToString(date.Value.Year == DateTime.Today.Year ? "MMM d" : "MMM d, yyyy", CultureInfo.InvariantCulture);

        /// <summary>Ages past this many days show the month and year, in the warning style (redesign U4).</summary>
        public const int OldAgeDays = 60;

        /// <summary>"1 day", "12 days", or past 60 days "Since Oct 2025" (when it started).</summary>
        public static string Age(int days) =>
            days > OldAgeDays ? "Since " + DateTime.Today.AddDays(-days).ToString("MMM yyyy", CultureInfo.InvariantCulture)
            : days == 1 ? "1 day" : $"{days} days";

        public static bool IsOld(int days) => days > OldAgeDays;

        /// <summary>A filter chip's period: "Dec 13, 2025 to Dec 12, 2026".</summary>
        public static string Period(DateTime from, DateTime to) =>
            $"{from.ToString("MMM d, yyyy", CultureInfo.InvariantCulture)} to {to.ToString("MMM d, yyyy", CultureInfo.InvariantCulture)}";

        /// <summary>
        /// A mobile as people read it (FRONTEND-HANDOFF §6.2 item 10): the API stores 09175550142 and this shows 0917 555 0142.
        /// Anything that isn't 11 digits starting 09 (an old unnormalized row) shows as stored.
        /// </summary>
        public static string Mobile(string stored)
        {
            if (string.IsNullOrWhiteSpace(stored) || stored.Any(char.IsLetter)) return stored;   // an email or a note, not a number
            var d = new string(Array.FindAll(stored.ToCharArray(), char.IsDigit));
            if (d.StartsWith("63") && d.Length == 12) d = "0" + d.Substring(2);
            return d.Length == 11 && d.StartsWith("09") ? $"{d.Substring(0, 4)} {d.Substring(4, 3)} {d.Substring(7)}" : stored.Trim();
        }

        /// <summary>The branch a user works at (Lab 3, BranchId): "Main Branch", "Branch 2".</summary>
        public static string BranchName(int branchId) => Services.Session.NameOfBranch(branchId);   // the store's own names once loaded

        /// <summary>A last sign-in (stored in UTC): "Today, 9:14 AM", "Yesterday", "Nov 9", or "Never".</summary>
        public static string SignedIn(DateTime? utc)
        {
            if (utc == null) return "Never";
            var at = DateTime.SpecifyKind(utc.Value, DateTimeKind.Utc).ToLocalTime();
            if (at.Date == DateTime.Today) return "Today, " + at.ToString("h:mm tt", CultureInfo.InvariantCulture);
            if (at.Date == DateTime.Today.AddDays(-1)) return "Yesterday";
            return at.ToString(at.Year == DateTime.Today.Year ? "MMM d" : "MMM d, yyyy", CultureInfo.InvariantCulture);
        }
    }
}
