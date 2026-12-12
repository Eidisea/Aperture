using Aperture.Domain.Entities;
using Aperture.Domain.Rules;
using Aperture.Infrastructure.Data;
using Aperture.Infrastructure.Repositories;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Aperture.Infrastructure.Identity
{
    public sealed class SeedUser
    {
        public string? CompanyCode { get; set; }
        public string Username { get; set; } = "";
        public string FullName { get; set; } = "";
        public string Role { get; set; } = "";
        public string Password { get; set; } = "";
        public int BranchId { get; set; } = 1;
    }

    /// <summary>Creates the four roles and the demo users listed in "SeedUsers" (Development settings only).</summary>
    public static class IdentitySeeder
    {
        /// <summary>
        /// Usernames are unique across all stores (plan 5.1). Accounts created before that were stored as
        /// "name@companycode"; each becomes plain "name", or "name2", "name3"... when another store's
        /// account already has it. Runs at startup and does nothing once every username is plain.
        /// </summary>
        public static async Task MakeUsernamesGlobalAsync(UserManager<ApplicationUser> users, ILogger logger)
        {
            var legacy = await users.Users.Where(u => u.UserName!.Contains("@")).OrderBy(u => u.CreatedAt).ToListAsync();
            foreach (var user in legacy)
            {
                var old = user.UserName!;
                var plain = old[..old.IndexOf('@')];
                var candidate = await RepoHelpers.FirstFreeUsernameAsync(users, plain);
                var result = await users.SetUserNameAsync(user, candidate);
                if (result.Succeeded) logger.LogInformation("Username {Old} is now {New}", old, candidate);
                else logger.LogWarning("Could not rename {Old}: {Errors}", old, string.Join("; ", result.Errors.Select(e => e.Description)));
            }
        }

        public static async Task SeedAsync(IServiceProvider services, IReadOnlyList<SeedUser> seedUsers, ILogger logger)
        {
            using var scope = services.CreateScope();
            var roles = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
            var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            var master = scope.ServiceProvider.GetRequiredService<MasterCrmDbContext>();

            // PERF-18: one statement says whether there is anything to do (every role there, no "name@code" username left, every
            // seed user there), so a normal start skips the 20 or so statements below. Program.cs runs this after the API listens.
            var roleNames = AppRoles.All.Select(r => roles.NormalizeKey(r)!).ToList();
            var seedNames = seedUsers.Select(s => users.NormalizeName(ApplicationUser.ToUserName(s.Username))!).Distinct().ToList();
            var firstRole = roleNames[0];
            var state = await master.Roles.Where(r => r.NormalizedName == firstRole)
                .Select(r => new
                {
                    Roles = master.Roles.Count(x => roleNames.Contains(x.NormalizedName!)),
                    Legacy = master.Users.Any(u => u.UserName!.Contains("@")),
                    Seeded = master.Users.Count(u => seedNames.Contains(u.NormalizedUserName!))
                })
                .FirstOrDefaultAsync();
            if (state != null && state.Roles == roleNames.Count && !state.Legacy && state.Seeded == seedNames.Count)
                return;

            foreach (var role in AppRoles.All)
                if (!await roles.RoleExistsAsync(role))
                    await roles.CreateAsync(new IdentityRole(role));

            await MakeUsernamesGlobalAsync(users, logger);

            foreach (var s in seedUsers)
            {
                int? companyId = null;
                if (!string.IsNullOrWhiteSpace(s.CompanyCode))
                {
                    companyId = await master.Companies.Where(c => c.CompanyCode == s.CompanyCode)
                        .Select(c => (int?)c.CompanyId).FirstOrDefaultAsync();
                    if (companyId == null)
                    {
                        logger.LogWarning("Seed: company {Code} not found", s.CompanyCode);
                        continue;
                    }
                }

                var userName = ApplicationUser.ToUserName(s.Username);
                if (await users.FindByNameAsync(userName) != null) continue;

                var user = new ApplicationUser
                {
                    UserName = userName,
                    FullName = s.FullName,
                    CompanyId = companyId,
                    BranchId = s.BranchId > 0 ? s.BranchId : 1,
                    EmailConfirmed = true,
                    LockoutEnabled = true
                };
                var result = await users.CreateAsync(user, s.Password);
                if (!result.Succeeded)
                {
                    logger.LogWarning("Seed user {User} failed: {Errors}", userName,
                        string.Join("; ", result.Errors.Select(e => e.Description)));
                    continue;
                }
                await users.AddToRoleAsync(user, s.Role);
                logger.LogInformation("Seeded user {User} ({Role})", userName, s.Role);
            }
        }
    }
}
