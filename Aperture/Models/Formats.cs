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
    }
}
