using Aperture.infrastructure.identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Aperture.api.Auth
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

        /// <summary>A suggestion from a full name: "Maria Santos" -> "maria.santos" (letters and digits only).</summary>
        public static string FromFullName(string fullName)
        {
            var parts = (fullName ?? "").ToLowerInvariant()
                .Split(new[] { ' ', '-', '.', '_' }, StringSplitOptions.RemoveEmptyEntries)
                .Select(p => new string(p.Where(char.IsLetterOrDigit).ToArray()))
                .Where(p => p.Length > 0).ToList();
            return parts.Count == 0 ? "user" : parts.Count == 1 ? parts[0] : parts[0] + "." + parts[^1];
        }
    }
}
