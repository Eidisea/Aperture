using System.Security.Claims;
using Aperture.api.Auth;
using Aperture.domain.entities;
using Aperture.infrastructure.data;
using Aperture.infrastructure.identity;
using Aperture.infrastructure.services;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using static Aperture.api.Endpoints.Tenant.TenantApi;

namespace Aperture.api.Endpoints.Tenant
{
    /// <summary>Add user (plan 5.11, LF-R1): full name, username (suggested), role, optional branchId (defaults to 1).</summary>
    public sealed record UserCreate(string? Username, string? FullName, string? Role, int? BranchId = null);

    /// <summary>Edit user (LF-R1): full name, role, and branch assignment.</summary>
    public sealed record UserUpdate(string? FullName, string? Role, int? BranchId = null);

    /// <summary>The new user and their temporary password: returned once, never stored in plain text.</summary>
    public sealed record UserCreated(UserView User, string TemporaryPassword);

    public sealed record UserView(string UserId, string Username, string FullName, string Role, bool IsActive, int BranchId,
        DateTime? LastSignInAt = null, string? BranchName = null);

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

            // q: name or username. role: Staff, Manager or AdminClient. branchId: optional branch filter.
            users.MapGet("", async (string? q, string? role, int? branchId, int? page, int? size,
                string? sortBy, string? sortDir, MasterCrmDbContext master, ITenantDbContextFactory f, ClaimsPrincipal u, CancellationToken ct) =>
            {
                if (!TryParseSort(sortBy, sortDir, UserSortKeys, false, out var sort, out var sortErr)) return sortErr!;
                var companyId = u.RequireCompanyId();
                var query = master.Users.AsNoTracking().Where(x => x.CompanyId == companyId);
                if (branchId != null) query = query.Where(x => x.BranchId == branchId.Value);
                if (Clean(q) is string term) query = query.Where(x => x.FullName.Contains(term) || x.UserName!.Contains(term));

                await using var db = await f.OpenAsync(u);
                var listTask = WithRole(master, query.OrderBy(x => x.FullName)).ToListAsync(ct);
                var branchesTask = db.Branches.AsNoTracking().ToDictionaryAsync(b => b.BranchId, b => b.BranchName, ct);
                await Task.WhenAll(listTask, branchesTask);

                var branchMap = await branchesTask;
                if (branchId != null && !branchMap.ContainsKey(branchId.Value))
                    return FieldError("branchId", "The selected branch was not found.");

                IEnumerable<UserView> views = (await listTask).Select(x => new UserView(
                    x.User.Id, x.User.ShortName, x.User.FullName, x.Role ?? "",
                    x.User.IsActive, x.User.BranchId, x.User.LastSignInAt,
                    branchMap.TryGetValue(x.User.BranchId, out var bn) ? bn : null));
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

            users.MapPost("", async (UserCreate body, UserManager<ApplicationUser> um, ITenantDbContextFactory f, ClaimsPrincipal u, CancellationToken ct) =>
            {
                if (string.IsNullOrWhiteSpace(body.FullName)) return Field("Enter the full name.", "fullName");
                if (body.FullName.Trim().Length > 100) return Field("Keep the name under 100 characters.", "fullName");
                if (string.IsNullOrWhiteSpace(body.Username)) return Field("Enter a username.", "username");
                if (body.Username.Trim().Length > 40 || !body.Username.Trim().All(ch => char.IsLetterOrDigit(ch) || ch is '.' or '-' or '_'))
                    return Field("Use letters, numbers, dots, dashes or underscores, 40 at most.", "username");
                if (body.Role is not (AppRoles.Staff or AppRoles.Manager)) return Field("Pick Staff or Manager.", "role");

                var targetBranchId = body.BranchId ?? Branch.MainBranchId;
                await using var db = await f.OpenAsync(u);
                var branch = await db.Branches.AsNoTracking().FirstOrDefaultAsync(b => b.BranchId == targetBranchId && b.IsActive, ct);
                if (branch == null) return Field("Pick an active branch.", "branchId");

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
                    BranchId = branch.BranchId,
                    EmailConfirmed = true,
                    LockoutEnabled = true,
                    MustChangePassword = true
                };
                var result = await um.CreateAsync(user, password);
                if (!result.Succeeded)
                    return BadRequest(string.Join(" ", result.Errors.Select(e => e.Description)));
                await um.AddToRoleAsync(user, body.Role);
                return Results.Created($"/tenant/users/{user.Id}", new UserCreated(
                    new UserView(user.Id, user.ShortName, user.FullName, body.Role, true, user.BranchId, null, branch.BranchName), password));
            });

            // Edit user (LF-R1): full name, role, and active branch assignment.
            users.MapPut("/{id}", async (string id, UserUpdate body, UserManager<ApplicationUser> um, ITenantDbContextFactory f, ClaimsPrincipal u, CancellationToken ct) =>
            {
                var user = await um.FindByIdAsync(id);
                if (user == null || user.CompanyId != u.RequireCompanyId()) return NotFound("The user");

                var fullName = Clean(body.FullName);
                if (fullName == null) return Field("Enter the full name.", "fullName");
                if (fullName.Length > 100) return Field("Keep the name under 100 characters.", "fullName");

                var currentRoles = await um.GetRolesAsync(user);
                var currentRole = currentRoles.FirstOrDefault() ?? "";
                var targetRole = Clean(body.Role) ?? currentRole;
                if (user.Id == u.GetUserId())
                {
                    if (targetRole != currentRole)
                        return Field("You cannot change your own role.", "role");
                }
                else if (targetRole is not (AppRoles.Staff or AppRoles.Manager))
                {
                    return Field("Pick Staff or Manager.", "role");
                }

                var targetBranchId = body.BranchId ?? user.BranchId;
                await using var db = await f.OpenAsync(u);
                var branch = await db.Branches.AsNoTracking().FirstOrDefaultAsync(b => b.BranchId == targetBranchId && b.IsActive, ct);
                if (branch == null) return Field("Pick an active branch.", "branchId");

                var branchChanged = user.BranchId != branch.BranchId;
                var roleChanged = targetRole != currentRole;
                user.FullName = fullName;
                user.BranchId = branch.BranchId;

                var upd = await um.UpdateAsync(user);
                if (!upd.Succeeded)
                    return BadRequest(string.Join(" ", upd.Errors.Select(e => e.Description)));

                if (roleChanged)
                {
                    if (currentRoles.Count > 0) await um.RemoveFromRolesAsync(user, currentRoles);
                    await um.AddToRoleAsync(user, targetRole);
                }
                if (branchChanged || roleChanged)
                    await um.UpdateSecurityStampAsync(user);

                return Results.Ok(new UserView(user.Id, user.ShortName, user.FullName, targetRole, user.IsActive,
                    user.BranchId, user.LastSignInAt, branch.BranchName));
            });

            // The suggested username for a new user: from the full name, with a number added if any store has it.
            users.MapGet("/suggest-username", async (string fullName, UserManager<ApplicationUser> um) =>
                Results.Ok(new { username = await UsernameRules.FirstFreeAsync(um, UsernameRules.FromFullName(fullName)) }));

            users.MapPost("/{id}/disable", (string id, UserManager<ApplicationUser> um, ClaimsPrincipal u) =>
                SetActiveAsync(id, false, um, u));

            users.MapPost("/{id}/enable", (string id, UserManager<ApplicationUser> um, ClaimsPrincipal u) =>
                SetActiveAsync(id, true, um, u));
        }

        private static IResult Field(string message, string field) => FieldError(field, message);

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
