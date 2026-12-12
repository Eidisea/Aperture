using Aperture.Domain.Entities;
using Aperture.Domain.Interfaces;
using Aperture.Domain.Models.Auth;
using Aperture.Domain.Models.Common;
using Aperture.Domain.Rules;
using Aperture.Infrastructure.Data;
using Aperture.Infrastructure.Identity;
using Aperture.Infrastructure.Time;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Aperture.Infrastructure.Repositories
{
    public sealed class AuthRepository : IAuthRepository
    {
        private const string BadLogin = "Wrong username or password.";
        private const string SubscriptionEnded = "This store's subscription has ended. Ask your administrator.";

        private readonly UserManager<ApplicationUser> _users;
        private readonly MasterCrmDbContext _master;

        public AuthRepository(UserManager<ApplicationUser> users, MasterCrmDbContext master)
        {
            _users = users;
            _master = master;
        }

        public async Task<RepoResult<AuthenticatedUser>> AuthenticateAsync(string username, string password)
        {
            // PERF-21: the user, the store and the role in one statement.
            var userName = _users.NormalizeName(ApplicationUser.ToUserName(username));
            var found = await _master.Users
                .Where(u => u.NormalizedUserName == userName)
                .Select(u => new
                {
                    User = u,
                    Company = _master.Companies.FirstOrDefault(c => c.CompanyId == u.CompanyId),
                    Role = (from ur in _master.UserRoles
                            join r in _master.Roles on ur.RoleId equals r.Id
                            where ur.UserId == u.Id
                            select r.Name).FirstOrDefault()
                })
                .FirstOrDefaultAsync();
            var user = found?.User;
            if (user == null || !user.IsActive)
                return RepoResult<AuthenticatedUser>.Fail(RepoErrors.Unauthorized(BadLogin));

            Company? company = null;
            if (user.CompanyId != null)
            {
                company = found!.Company;
                if (company == null)
                    return RepoResult<AuthenticatedUser>.Fail(RepoErrors.Unauthorized(BadLogin));
            }

            if (await _users.IsLockedOutAsync(user))
                return RepoResult<AuthenticatedUser>.Fail(RepoErrors.Unauthorized("Too many failed attempts. Try again in 15 minutes."));

            if (!await _users.CheckPasswordAsync(user, password))
            {
                await _users.AccessFailedAsync(user);
                return RepoResult<AuthenticatedUser>.Fail(RepoErrors.Unauthorized(BadLogin));
            }
            await _users.ResetAccessFailedCountAsync(user);

            // Subscription rules (LF-R6): inactive, suspended or expired companies cannot log in.
            if (company != null)
            {
                if (!company.IsActive || company.Status != CompanyStatus.Active
                    || company.SubscriptionEnd.Date < StoreClock.Today)
                    return RepoResult<AuthenticatedUser>.Fail(RepoErrors.Unauthorized(SubscriptionEnded));
            }

            var role = found!.Role ?? "";
            if (company == null && role != AppRoles.SuperAdmin)
                return RepoResult<AuthenticatedUser>.Fail(RepoErrors.Unauthorized(BadLogin));

            var now = DateTime.UtcNow;
            await _master.Users.Where(u => u.Id == user.Id).ExecuteUpdateAsync(s => s.SetProperty(u => u.LastSignInAt, now));
            user.LastSignInAt = now;

            return RepoResult<AuthenticatedUser>.Ok(new AuthenticatedUser(
                user.Id, user.ShortName, user.FullName, role, user.BranchId, user.MustChangePassword,
                company?.CompanyId, company?.CompanyCode, company?.CompanyName, company?.PlanCode,
                company?.SubscriptionStart, company?.SubscriptionEnd));
        }

        public async Task<RepoError?> ChangePasswordAsync(string userId, string currentPassword, string newPassword)
        {
            var user = await _users.FindByIdAsync(userId);
            if (user == null || !user.IsActive) return RepoErrors.Unauthorized("Sign in again.");
            if (!await _users.CheckPasswordAsync(user, currentPassword))
                return RepoErrors.Field("currentPassword", "Your current password is not right.");
            var result = await _users.ChangePasswordAsync(user, currentPassword, newPassword);
            if (!result.Succeeded)
                return RepoErrors.Field("newPassword", string.Join(" ", result.Errors.Select(e => e.Description)));
            if (user.MustChangePassword)
            {
                user.MustChangePassword = false;
                await _users.UpdateAsync(user);
            }
            return null;
        }
    }
}
