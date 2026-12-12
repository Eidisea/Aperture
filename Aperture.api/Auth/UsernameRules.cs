using System.Globalization;
using System.Text;
using Aperture.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Aperture.Api.Auth
{
    /// <summary>Usernames are unique across every Aperture store (plan 5.1, 5.11).</summary>
    public static class UsernameRules
    {
        /// <summary>"maria.santos" if no store uses it, otherwise "maria.santos2", "maria.santos3"...</summary>
        public static async Task<string> FirstFreeAsync(UserManager<ApplicationUser> users, string wanted)
        {
            var name = ApplicationUser.ToUserName(wanted);
            if (await users.FindByNameAsync(name) == null) return name;
            for (var n = 2; ; n++)
                if (await users.FindByNameAsync(name + n) == null) return name + n;
        }

        /// <summary>Allowed Identity username characters (ASCII letters, digits, dot, dash, underscore; revision task 6.4).</summary>
        public static bool IsAllowedUsername(string? value)
        {
            var s = (value ?? "").Trim();
            return s.Length > 0 && s.Length <= 40 && s.All(IsAllowedChar);
        }

        private static bool IsAllowedChar(char ch) =>
            (ch is >= 'a' and <= 'z') || (ch is >= 'A' and <= 'Z') || (ch is >= '0' and <= '9') || ch is '.' or '-' or '_';

        /// <summary>A suggestion from a full name with accents folded: "Niña Peña" -> "nina.pena".</summary>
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
