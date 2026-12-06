using System;
using System.Globalization;

namespace Aperture_CRM.Models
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

        /// <summary>The branch a user works at (Lab 3, BranchId): "Main Branch", "Branch 2".</summary>
        public static string BranchName(int branchId) => branchId == 1 ? "Main Branch" : $"Branch {branchId}";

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
