using Aperture.Domain.Rules;
using Aperture.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;

namespace Aperture.Api.Auth
{
    /// <summary>Async username uniqueness probe against Master Identity (moves to UserRepository in R5).</summary>
    public static class UsernameLookup
    {
        /// <summary>"maria.santos" if no store uses it, otherwise "maria.santos2", "maria.santos3"...</summary>
        public static async Task<string> FirstFreeAsync(UserManager<ApplicationUser> users, string wanted)
        {
            var name = UsernameRules.Normalize(wanted);
            if (await users.FindByNameAsync(name) == null) return name;
            for (var n = 2; ; n++)
                if (await users.FindByNameAsync(name + n) == null) return name + n;
        }
    }
}
