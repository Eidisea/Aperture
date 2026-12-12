using Aperture.Domain.Entities;
using Aperture.Domain.Interfaces;
using Aperture.Domain.Models.Common;
using Aperture.Domain.Models.Users;
using Aperture.Domain.Rules;
using Aperture.Infrastructure.Data;
using Aperture.Infrastructure.Identity;
using Aperture.Infrastructure.Tenancy;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using static Aperture.Infrastructure.Repositories.RepoHelpers;

namespace Aperture.Infrastructure.Repositories
{
    public sealed class UserRepository : IUserRepository
    {
        private readonly MasterCrmDbContext _master;
        private readonly UserManager<ApplicationUser> _um;
        private readonly ITenantDbContextFactory _factory;

        public UserRepository(MasterCrmDbContext master, UserManager<ApplicationUser> um, ITenantDbContextFactory factory)
        {
            _master = master;
            _um = um;
            _factory = factory;
        }

        public async Task<RepoResult<Paged<UserView>>> ListAsync(int companyId, string? q, string? role, int? branchId,
            int? page, int? size, SortRequest sort, CancellationToken ct = default)
        {
            var query = _master.Users.AsNoTracking().Where(x => x.CompanyId == companyId);
            if (branchId != null) query = query.Where(x => x.BranchId == branchId.Value);
            if (Clean(q) is string term) query = query.Where(x => x.FullName.Contains(term) || x.UserName!.Contains(term));

            await using var db = await _factory.CreateAsync(companyId);
            var listTask = WithRole(_master, query.OrderBy(x => x.FullName)).ToListAsync(ct);
            var branchesTask = db.Branches.AsNoTracking().ToDictionaryAsync(b => b.BranchId, b => b.BranchName, ct);
            await Task.WhenAll(listTask, branchesTask);

            var branchMap = await branchesTask;
            if (branchId != null && !branchMap.ContainsKey(branchId.Value))
                return RepoResult<Paged<UserView>>.Fail(RepoErrors.Field("branchId", "The selected branch was not found."));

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
            return RepoResult<Paged<UserView>>.Ok(views.ToPaged(page, size));
        }

        public async Task<RepoResult<UserCreated>> CreateAsync(int companyId, UserCreate body, string temporaryPassword, CancellationToken ct = default)
        {
            var targetBranchId = body.BranchId ?? Branch.MainBranchId;
            await using var db = await _factory.CreateAsync(companyId);
            var branch = await db.Branches.AsNoTracking().FirstOrDefaultAsync(b => b.BranchId == targetBranchId && b.IsActive, ct);
            if (branch == null) return RepoResult<UserCreated>.Fail(RepoErrors.Field("branchId", "Pick an active branch."));

            var userName = ApplicationUser.ToUserName(body.Username!);
            if (await _um.FindByNameAsync(userName) != null)   // unique across ALL stores
            {
                var free = await FirstFreeUsernameAsync(_um, userName);
                return RepoResult<UserCreated>.Fail(RepoErrors.Field("username", $"{userName} is taken. Use {free}.", 409,
                    new Dictionary<string, object?> { ["suggestion"] = free }));
            }

            var user = new ApplicationUser
            {
                UserName = userName,
                FullName = body.FullName!.Trim(),
                CompanyId = companyId,
                BranchId = branch.BranchId,
                EmailConfirmed = true,
                LockoutEnabled = true,
                MustChangePassword = true
            };
            var result = await _um.CreateAsync(user, temporaryPassword);
            if (!result.Succeeded)
                return RepoResult<UserCreated>.Fail(RepoErrors.BadRequest(string.Join(" ", result.Errors.Select(e => e.Description))));
            await _um.AddToRoleAsync(user, body.Role!);
            await UpsertTenantUserAsync(db, user, body.Role!, ct);
            return RepoResult<UserCreated>.Ok(new UserCreated(
                new UserView(user.Id, user.ShortName, user.FullName, body.Role!, true, user.BranchId, null, branch.BranchName), temporaryPassword));
        }

        public async Task<RepoResult<UserView>> UpdateAsync(int companyId, string callerUserId, string id, UserUpdate body, CancellationToken ct = default)
        {
            var user = await _um.FindByIdAsync(id);
            if (user == null || user.CompanyId != companyId)
                return RepoResult<UserView>.Fail(RepoErrors.NotFound("The user"));

            var fullName = Clean(body.FullName);
            if (fullName == null) return RepoResult<UserView>.Fail(RepoErrors.Field("fullName", "Enter the full name."));
            if (fullName.Length > 100) return RepoResult<UserView>.Fail(RepoErrors.Field("fullName", "Keep the name under 100 characters."));

            var currentRoles = await _um.GetRolesAsync(user);
            var currentRole = currentRoles.FirstOrDefault() ?? "";
            var targetRole = Clean(body.Role) ?? currentRole;
            if (user.Id == callerUserId)
            {
                if (targetRole != currentRole)
                    return RepoResult<UserView>.Fail(RepoErrors.Field("role", "You cannot change your own role."));
            }
            else if (targetRole is not (AppRoles.Staff or AppRoles.Manager))
            {
                return RepoResult<UserView>.Fail(RepoErrors.Field("role", "Pick Staff or Manager."));
            }

            var targetBranchId = body.BranchId ?? user.BranchId;
            await using var db = await _factory.CreateAsync(companyId);
            var branch = await db.Branches.AsNoTracking().FirstOrDefaultAsync(b => b.BranchId == targetBranchId && b.IsActive, ct);
            if (branch == null) return RepoResult<UserView>.Fail(RepoErrors.Field("branchId", "Pick an active branch."));

            var branchChanged = user.BranchId != branch.BranchId;
            var roleChanged = targetRole != currentRole;
            user.FullName = fullName;
            user.BranchId = branch.BranchId;

            var upd = await _um.UpdateAsync(user);
            if (!upd.Succeeded)
                return RepoResult<UserView>.Fail(RepoErrors.BadRequest(string.Join(" ", upd.Errors.Select(e => e.Description))));

            if (roleChanged)
            {
                if (currentRoles.Count > 0) await _um.RemoveFromRolesAsync(user, currentRoles);
                await _um.AddToRoleAsync(user, targetRole);
            }
            if (branchChanged || roleChanged)
                await _um.UpdateSecurityStampAsync(user);

            await UpsertTenantUserAsync(db, user, targetRole, ct);

            return RepoResult<UserView>.Ok(new UserView(user.Id, user.ShortName, user.FullName, targetRole, user.IsActive,
                user.BranchId, user.LastSignInAt, branch.BranchName));
        }

        public Task<string> SuggestUsernameAsync(string fullName) =>
            FirstFreeUsernameAsync(_um, UsernameRules.FromFullName(fullName));

        public async Task<RepoError?> SetActiveAsync(int companyId, string callerUserId, string id, bool active)
        {
            var user = await _um.FindByIdAsync(id);
            if (user == null || user.CompanyId != companyId) return RepoErrors.NotFound("The user");
            if (!active && user.Id == callerUserId) return RepoErrors.Conflict("You cannot disable your own account.");
            user.IsActive = active;
            await _um.UpdateAsync(user);
            if (!active) await _um.UpdateSecurityStampAsync(user);
            var role = (await _um.GetRolesAsync(user)).FirstOrDefault() ?? AppRoles.Staff;
            await using var db = await _factory.CreateAsync(companyId);
            await UpsertTenantUserAsync(db, user, role);
            return null;
        }
    }
}
