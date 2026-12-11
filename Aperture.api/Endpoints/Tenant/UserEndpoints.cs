using System.Security.Claims;
using Aperture.api.Auth;
using Aperture.infrastructure.data;
using Aperture.infrastructure.identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using static Aperture.api.Endpoints.Tenant.TenantApi;

namespace Aperture.api.Endpoints.Tenant
{
    /// <summary>Add user (plan 5.11): full name, username (suggested), role. The temporary password is made here.</summary>
    public sealed record UserCreate(string? Username, string? FullName, string? Role);

    /// <summary>The new user and their temporary password: returned once, never stored in plain text.</summary>
    public sealed record UserCreated(UserView User, string TemporaryPassword);

    public sealed record UserView(string UserId, string Username, string FullName, string Role, bool IsActive, int BranchId,
        DateTime? LastSignInAt = null);

    /// <summary>UC-01: the Admin Client manages the users of THEIR OWN company only.</summary>
    public static class UserEndpoints
    {
        /// <summary>A user with their role (the first one, as GetRolesAsync gave it; users have one).</summary>
        public sealed class UserWithRole
        {
            public ApplicationUser User { get; init; } = null!;
            public string? Role { get; init; }
        }

        /// <summary>The users with their roles in the same statement (PERF-10; was one GetRolesAsync per user).</summary>
        public static IQueryable<UserWithRole> WithRole(MasterCrmDbContext master, IQueryable<ApplicationUser> users) =>
            users.Select(x => new UserWithRole
            {
                User = x,
                Role = (from ur in master.UserRoles
                        join r in master.Roles on ur.RoleId equals r.Id
                        where ur.UserId == x.Id
                        select r.Name).FirstOrDefault()
            });

        private static readonly string[] UserSortKeys = { "fullName", "username", "role", "branchId", "lastSignInAt", "isActive" };

        public static void MapUserEndpoints(this RouteGroupBuilder tenant)
        {
            var users = tenant.MapGroup("/users").RequireAuthorization(Policies.AdminClient);

            // q: name or username. role: Staff, Manager or AdminClient. A store has few users, so the
            // page is cut in memory after the roles are read (one statement with the users, PERF-10).
            users.MapGet("", async (string? q, string? role, int? page, int? size,
                string? sortBy, string? sortDir, MasterCrmDbContext master, ClaimsPrincipal u) =>
            {
                if (!TryParseSort(sortBy, sortDir, UserSortKeys, false, out var sort, out var sortErr)) return sortErr!;
                var companyId = u.RequireCompanyId();
                var query = master.Users.AsNoTracking().Where(x => x.CompanyId == companyId);
                if (Clean(q) is string term) query = query.Where(x => x.FullName.Contains(term) || x.UserName!.Contains(term));
                var list = await WithRole(master, query.OrderBy(x => x.FullName)).ToListAsync();
                IEnumerable<UserView> views = list.Select(x => new UserView(x.User.Id, x.User.ShortName, x.User.FullName, x.Role ?? "",
                    x.User.IsActive, x.User.BranchId, x.User.LastSignInAt));
                if (Clean(role) is string r) views = views.Where(v => v.Role == r);
                views = sort.Key switch
                {
                    "username" => sort.Descending ? views.OrderByDescending(v => v.Username, StringComparer.OrdinalIgnoreCase) : views.OrderBy(v => v.Username, StringComparer.OrdinalIgnoreCase),
                    "role" => sort.Descending ? views.OrderByDescending(v => v.Role, StringComparer.OrdinalIgnoreCase).ThenBy(v => v.FullName, StringComparer.OrdinalIgnoreCase) : views.OrderBy(v => v.Role, StringComparer.OrdinalIgnoreCase).ThenBy(v => v.FullName, StringComparer.OrdinalIgnoreCase),
                    "branchId" => sort.Descending ? views.OrderByDescending(v => v.BranchId).ThenBy(v => v.FullName, StringComparer.OrdinalIgnoreCase) : views.OrderBy(v => v.BranchId).ThenBy(v => v.FullName, StringComparer.OrdinalIgnoreCase),
                    "lastSignInAt" => sort.Descending ? views.OrderByDescending(v => v.LastSignInAt).ThenBy(v => v.FullName, StringComparer.OrdinalIgnoreCase) : views.OrderBy(v => v.LastSignInAt).ThenBy(v => v.FullName, StringComparer.OrdinalIgnoreCase),
                    "isActive" => sort.Descending ? views.OrderByDescending(v => v.IsActive).ThenBy(v => v.FullName, StringComparer.OrdinalIgnoreCase) : views.OrderBy(v => v.IsActive).ThenBy(v => v.FullName, StringComparer.OrdinalIgnoreCase),
                    "fullName" => sort.Descending ? views.OrderByDescending(v => v.FullName, StringComparer.OrdinalIgnoreCase) : views.OrderBy(v => v.FullName, StringComparer.OrdinalIgnoreCase),
                    _ => sort.Descending ? views.OrderByDescending(v => v.FullName, StringComparer.OrdinalIgnoreCase) : views.OrderBy(v => v.FullName, StringComparer.OrdinalIgnoreCase)
                };
                return Results.Ok(views.ToPaged(page, size));
            });

            users.MapPost("", async (UserCreate body, UserManager<ApplicationUser> um, ClaimsPrincipal u) =>
            {
                if (string.IsNullOrWhiteSpace(body.FullName)) return Field("Enter the full name.", "fullName");
                if (body.FullName.Trim().Length > 100) return Field("Keep the name under 100 characters.", "fullName");
                if (string.IsNullOrWhiteSpace(body.Username)) return Field("Enter a username.", "username");
                if (body.Username.Trim().Length > 40 || !body.Username.Trim().All(ch => char.IsLetterOrDigit(ch) || ch is '.' or '-' or '_'))
                    return Field("Use letters, numbers, dots, dashes or underscores, 40 at most.", "username");
                if (body.Role is not (AppRoles.Staff or AppRoles.Manager)) return Field("Pick Staff or Manager.", "role");

                var userName = ApplicationUser.ToUserName(body.Username);
                if (await um.FindByNameAsync(userName) != null)   // unique across ALL stores
                {
                    var free = await UsernameRules.FirstFreeAsync(um, userName);
                    return Results.Problem($"{userName} is taken. Use {free}.", statusCode: 409,
                        extensions: new Dictionary<string, object?> { ["field"] = "username", ["suggestion"] = free });
                }
                var password = TemporaryPassword();

                var user = new ApplicationUser
                {
                    UserName = userName,
                    FullName = body.FullName.Trim(),
                    CompanyId = u.RequireCompanyId(),
                    BranchId = u.GetBranchId(),
                    EmailConfirmed = true,
                    LockoutEnabled = true,
                    MustChangePassword = true
                };
                var result = await um.CreateAsync(user, password);
                if (!result.Succeeded)
                    return BadRequest(string.Join(" ", result.Errors.Select(e => e.Description)));
                await um.AddToRoleAsync(user, body.Role);
                return Results.Created($"/tenant/users/{user.Id}", new UserCreated(
                    new UserView(user.Id, user.ShortName, user.FullName, body.Role, true, user.BranchId), password));
            });

            // The suggested username for a new user: from the full name, with a number added if any store has it.
            users.MapGet("/suggest-username", async (string fullName, UserManager<ApplicationUser> um) =>
                Results.Ok(new { username = await UsernameRules.FirstFreeAsync(um, UsernameRules.FromFullName(fullName)) }));

            users.MapPost("/{id}/disable", (string id, UserManager<ApplicationUser> um, ClaimsPrincipal u) =>
                SetActiveAsync(id, false, um, u));

            users.MapPost("/{id}/enable", (string id, UserManager<ApplicationUser> um, ClaimsPrincipal u) =>
                SetActiveAsync(id, true, um, u));
        }

        private static IResult Field(string message, string field) =>
            Results.Problem(message, statusCode: 400, extensions: new Dictionary<string, object?> { ["field"] = field });

        /// <summary>Easy to read out and type: "Lens-4827-Kite" (no 0/O or 1/l look-alikes in the words).</summary>
        private static string TemporaryPassword()
        {
            string[] words = { "Lens", "Kite", "Film", "Iris", "Zoom", "Flash", "Prism", "Frame", "Glow", "Tripod", "Shutter", "Focus" };
            int rng(int a, int b = -1) => b < 0 ? System.Security.Cryptography.RandomNumberGenerator.GetInt32(a) : System.Security.Cryptography.RandomNumberGenerator.GetInt32(a, b);
            return $"{words[rng(words.Length)]}-{rng(1000, 10000)}-{words[rng(words.Length)]}";
        }

        private static async Task<IResult> SetActiveAsync(string id, bool active, UserManager<ApplicationUser> um, ClaimsPrincipal u)
        {
            var user = await um.FindByIdAsync(id);
            if (user == null || user.CompanyId != u.RequireCompanyId()) return NotFound("The user");   // other companies are invisible
            if (!active && user.Id == u.GetUserId()) return Conflict("You cannot disable your own account.");
            user.IsActive = active;
            await um.UpdateAsync(user);
            if (!active) await um.UpdateSecurityStampAsync(user);
            return Results.NoContent();
        }
    }
}
