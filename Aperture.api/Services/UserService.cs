using System.Security.Claims;
using Aperture.Api.Auth;
using Aperture.Domain.Entities;
using Aperture.Infrastructure.Data;
using Aperture.Infrastructure.Identity;
using Aperture.Infrastructure.Tenancy;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using static Aperture.Api.Services.TenantApi;

namespace Aperture.Api.Services
{
    /// <summary>UC-01: the Admin Client manages the users of THEIR OWN company only.</summary>
    public sealed class UserService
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

        private readonly MasterCrmDbContext _master;
        private readonly UserManager<ApplicationUser> _um;
        private readonly ITenantDbContextFactory _factory;

        public UserService(MasterCrmDbContext master, UserManager<ApplicationUser> um, ITenantDbContextFactory factory)
        {
            _master = master;
            _um = um;
            _factory = factory;
        }

        public async Task<IResult> ListAsync(string? q, string? role, int? branchId, int? page, int? size,
            string? sortBy, string? sortDir, ClaimsPrincipal u, CancellationToken ct)
        {
            if (!TryParseSort(sortBy, sortDir, UserSortKeys, false, out var sort, out var sortErr)) return sortErr!;
            var companyId = u.RequireCompanyId();
            var query = _master.Users.AsNoTracking().Where(x => x.CompanyId == companyId);
            if (branchId != null) query = query.Where(x => x.BranchId == branchId.Value);
            if (Clean(q) is string term) query = query.Where(x => x.FullName.Contains(term) || x.UserName!.Contains(term));

            await using var db = await _factory.OpenAsync(u);
            var listTask = WithRole(_master, query.OrderBy(x => x.FullName)).ToListAsync(ct);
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
        }

        public async Task<IResult> CreateAsync(UserCreate body, ClaimsPrincipal u, CancellationToken ct)
        {
            if (string.IsNullOrWhiteSpace(body.FullName)) return Field("Enter the full name.", "fullName");
            if (body.FullName.Trim().Length > 100) return Field("Keep the name under 100 characters.", "fullName");
            if (string.IsNullOrWhiteSpace(body.Username)) return Field("Enter a username.", "username");
            if (!UsernameRules.IsAllowedUsername(body.Username))
                return Field("Use plain letters (a-z), numbers, dots, dashes or underscores, 40 at most.", "username");
            if (body.Role is not (AppRoles.Staff or AppRoles.Manager)) return Field("Pick Staff or Manager.", "role");

            var targetBranchId = body.BranchId ?? Branch.MainBranchId;
            await using var db = await _factory.OpenAsync(u);
            var branch = await db.Branches.AsNoTracking().FirstOrDefaultAsync(b => b.BranchId == targetBranchId && b.IsActive, ct);
            if (branch == null) return Field("Pick an active branch.", "branchId");

            var userName = ApplicationUser.ToUserName(body.Username);
            if (await _um.FindByNameAsync(userName) != null)   // unique across ALL stores
            {
                var free = await UsernameLookup.FirstFreeAsync(_um, userName);
                return FieldError("username", $"{userName} is taken. Use {free}.", 409,
                    new Dictionary<string, object?> { ["suggestion"] = free });
            }
            var password = PasswordGenerator.TemporaryPassword();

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
            var result = await _um.CreateAsync(user, password);
            if (!result.Succeeded)
                return BadRequest(string.Join(" ", result.Errors.Select(e => e.Description)));
            await _um.AddToRoleAsync(user, body.Role);
            return Results.Created($"/tenant/users/{user.Id}", new UserCreated(
                new UserView(user.Id, user.ShortName, user.FullName, body.Role, true, user.BranchId, null, branch.BranchName), password));
        }

        public async Task<IResult> UpdateAsync(string id, UserUpdate body, ClaimsPrincipal u, CancellationToken ct)
        {
            var user = await _um.FindByIdAsync(id);
            if (user == null || user.CompanyId != u.RequireCompanyId()) return NotFound("The user");

            var fullName = Clean(body.FullName);
            if (fullName == null) return Field("Enter the full name.", "fullName");
            if (fullName.Length > 100) return Field("Keep the name under 100 characters.", "fullName");

            var currentRoles = await _um.GetRolesAsync(user);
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
            await using var db = await _factory.OpenAsync(u);
            var branch = await db.Branches.AsNoTracking().FirstOrDefaultAsync(b => b.BranchId == targetBranchId && b.IsActive, ct);
            if (branch == null) return Field("Pick an active branch.", "branchId");

            var branchChanged = user.BranchId != branch.BranchId;
            var roleChanged = targetRole != currentRole;
            user.FullName = fullName;
            user.BranchId = branch.BranchId;

            var upd = await _um.UpdateAsync(user);
            if (!upd.Succeeded)
                return BadRequest(string.Join(" ", upd.Errors.Select(e => e.Description)));

            if (roleChanged)
            {
                if (currentRoles.Count > 0) await _um.RemoveFromRolesAsync(user, currentRoles);
                await _um.AddToRoleAsync(user, targetRole);
            }
            if (branchChanged || roleChanged)
                await _um.UpdateSecurityStampAsync(user);

            return Results.Ok(new UserView(user.Id, user.ShortName, user.FullName, targetRole, user.IsActive,
                user.BranchId, user.LastSignInAt, branch.BranchName));
        }

        public Task<string> SuggestUsernameAsync(string fullName) =>
            UsernameLookup.FirstFreeAsync(_um, UsernameRules.FromFullName(fullName));

        public async Task<IResult> SetActiveAsync(string id, bool active, ClaimsPrincipal u)
        {
            var user = await _um.FindByIdAsync(id);
            if (user == null || user.CompanyId != u.RequireCompanyId()) return NotFound("The user");   // other companies are invisible
            if (!active && user.Id == u.GetUserId()) return Conflict("You cannot disable your own account.");
            user.IsActive = active;
            await _um.UpdateAsync(user);
            if (!active) await _um.UpdateSecurityStampAsync(user);
            return Results.NoContent();
        }

        private static IResult Field(string message, string field) => FieldError(field, message);
    }
}
