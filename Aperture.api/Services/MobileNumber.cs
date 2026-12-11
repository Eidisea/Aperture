namespace Aperture.api.Services
{
    /// <summary>
    /// Revision task 6.1 (DATA-02 / DATA-03): Philippine mobile number normalization and digit search.
    /// Accepts 09XXXXXXXXX, +639XXXXXXXXX, 639XXXXXXXXX, or 9XXXXXXXXX (with spaces/dashes/parens/dots)
    /// and normalizes to the canonical 11-digit "09XXXXXXXXX" format.
    /// </summary>
    public static class MobileNumber
    {
        public static string DigitsOnly(string? raw) =>
            string.IsNullOrEmpty(raw) ? "" : new string(raw.Where(char.IsDigit).ToArray());

        /// <summary>Normalizes a PH mobile number to 09XXXXXXXXX (11 digits), or null if not a valid PH mobile.</summary>
        public static string? Normalize(string? raw)
        {
            var digits = DigitsOnly(raw);
            if (digits.Length == 11 && digits.StartsWith("09", StringComparison.Ordinal))
                return digits;
            if (digits.Length == 12 && digits.StartsWith("639", StringComparison.Ordinal))
                return "0" + digits[2..];
            if (digits.Length == 10 && digits.StartsWith("9", StringComparison.Ordinal))
                return "0" + digits;
            return null;
        }

        /// <summary>Last 10 digits (9XXXXXXXXX) for duplicate matching, or null when under 7 digits.</summary>
        public static string? DuplicateKey(string? raw)
        {
            var digits = DigitsOnly(raw);
            if (digits.Length < 7) return null;
            return digits.Length > 10 ? digits[^10..] : digits;
        }

        /// <summary>
        /// Converts a user search term into a normalized digit needle when it looks like a phone fragment
        /// (at least 4 digits, no letters). Maps leading +639 / 639 to 09 so "+63 917 555 0142", "0917 555 0142",
        /// and "09175550142" all produce the same search digits "09175550142". Returns null for text searches.
        /// </summary>
        public static string? SearchDigits(string? raw)
        {
            if (string.IsNullOrWhiteSpace(raw) || raw.Any(char.IsLetter)) return null;
            var digits = DigitsOnly(raw);
            if (digits.Length < 4) return null;
            if (digits.StartsWith("639", StringComparison.Ordinal) && digits.Length <= 12)
                return "0" + digits[2..];
            return digits;
        }
    }
}
