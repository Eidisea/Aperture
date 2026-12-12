using System.Globalization;
using System.Text;

namespace Aperture.Domain.Rules
{
    /// <summary>Pure username normalization, validation, and full-name suggestion rules (no I/O).</summary>
    public static class UsernameRules
    {
        /// <summary>Canonical stored username form: trimmed, lowercase.</summary>
        public static string Normalize(string username) => (username ?? "").Trim().ToLowerInvariant();

        /// <summary>Allowed Identity username characters (ASCII letters, digits, dot, dash, underscore; revision task 6.4).</summary>
        public static bool IsAllowedUsername(string? value)
        {
            var s = (value ?? "").Trim();
            return s.Length > 0 && s.Length <= 40 && s.All(IsAllowedChar);
        }

        private static bool IsAllowedChar(char ch) =>
            (ch is >= 'a' and <= 'z') || (ch is >= 'A' and <= 'Z') || (ch is >= '0' and <= '9') || ch is '.' or '-' or '_';

        /// <summary>A suggestion from a full name with accents folded: "Niña Peña" -&gt; "nina.pena".</summary>
        public static string FromFullName(string fullName)
        {
            var folded = FoldAccents(fullName ?? "").ToLowerInvariant();
            var parts = folded
                .Split(new[] { ' ', '-', '.', '_' }, StringSplitOptions.RemoveEmptyEntries)
                .Select(p => new string(p.Where(ch => (ch is >= 'a' and <= 'z') || (ch is >= '0' and <= '9')).ToArray()))
                .Where(p => p.Length > 0).ToList();
            return parts.Count == 0 ? "user" : parts.Count == 1 ? parts[0] : parts[0] + "." + parts[^1];
        }

        private static string FoldAccents(string text)
        {
            var decomposed = text.Normalize(NormalizationForm.FormD);
            var sb = new StringBuilder(decomposed.Length);
            foreach (var ch in decomposed)
            {
                if (CharUnicodeInfo.GetUnicodeCategory(ch) != UnicodeCategory.NonSpacingMark)
                    sb.Append(ch);
            }
            return sb.ToString().Normalize(NormalizationForm.FormC);
        }
    }
}
