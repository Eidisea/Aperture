using Aperture.Domain.Entities;
using Aperture.Domain.Entities.Shared.Auth;
using Aperture.Domain.Interfaces;
using Aperture.Domain.Models.Auth;
using Aperture.Domain.Models.Common;
using Aperture.Domain.Rules;
using Aperture.Infrastructure.Data;
using Aperture.Infrastructure.Identity;
using Aperture.Infrastructure.Time;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace Aperture.Infrastructure.Repositories
{
    public sealed class AuthRepository : IAuthRepository
    {
        private const string BadLogin = "Wrong username or password.";
        private const string SubscriptionEnded = "This store's subscription has ended. Ask your administrator.";

        private readonly UserManager<ApplicationUser> _users;
        private readonly MasterCrmDbContext _master;
        private readonly IMemoryCache _cache;

        public AuthRepository(UserManager<ApplicationUser> users, MasterCrmDbContext master, IMemoryCache cache)
        {
            _users = users;
            _master = master;
            _cache = cache;
        }

        private static string TermsCacheKey(string userId) => "tos:" + userId;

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

            var (accepted, currentVersion) = await GetTermsStatusAsync(user.Id);
            var mustAccept = currentVersion != null && !accepted;

            return RepoResult<AuthenticatedUser>.Ok(new AuthenticatedUser(
                user.Id, user.ShortName, user.FullName, role, user.BranchId, user.MustChangePassword,
                company?.CompanyId, company?.CompanyCode, company?.CompanyName, company?.PlanCode,
                company?.SubscriptionStart, company?.SubscriptionEnd, mustAccept, currentVersion));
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

        public async Task<TermsVersionDto?> GetCurrentTermsAsync(string userId, CancellationToken ct = default)
        {
            var cur = await _master.TermsVersions.AsNoTracking()
                .Where(t => t.IsCurrent)
                .OrderByDescending(t => t.TermsVersionId)
                .FirstOrDefaultAsync(ct);
            if (cur == null) return null;
            var accepted = await _master.UserTermsAcceptances.AsNoTracking()
                .AnyAsync(a => a.UserId == userId && a.TermsVersionId == cur.TermsVersionId, ct);
            return new TermsVersionDto(cur.VersionCode, cur.Title, cur.SummaryBullets, cur.ContentMarkdown, cur.EffectiveAt, accepted);
        }

        public async Task<RepoResult<AcceptTermsResult>> AcceptTermsAsync(
            string userId, string versionCode, string? appVersion, string? userAgent, CancellationToken ct = default)
        {
            var code = versionCode.Trim();
            var ver = await _master.TermsVersions.AsNoTracking()
                .FirstOrDefaultAsync(t => t.VersionCode == code && t.IsCurrent, ct);
            if (ver == null)
                return RepoResult<AcceptTermsResult>.Fail(RepoErrors.Field("versionCode", "That Terms of Service version is not the current active version."));

            var existing = await _master.UserTermsAcceptances.AsNoTracking()
                .FirstOrDefaultAsync(a => a.UserId == userId && a.TermsVersionId == ver.TermsVersionId, ct);
            if (existing != null)
            {
                _cache.Set(TermsCacheKey(userId), (true, (string?)ver.VersionCode), TimeSpan.FromMinutes(2));
                return RepoResult<AcceptTermsResult>.Ok(new AcceptTermsResult(ver.VersionCode, existing.AcceptedAt));
            }

            var now = DateTime.UtcNow;
            var row = new UserTermsAcceptance
            {
                UserId = userId,
                TermsVersionId = ver.TermsVersionId,
                AcceptedAt = now,
                AppVersion = string.IsNullOrWhiteSpace(appVersion) ? null : appVersion.Trim()[..Math.Min(40, appVersion.Trim().Length)],
                UserAgent = string.IsNullOrWhiteSpace(userAgent) ? null : userAgent.Trim()[..Math.Min(200, userAgent.Trim().Length)]
            };
            _master.UserTermsAcceptances.Add(row);
            try { await _master.SaveChangesAsync(ct); }
            catch (DbUpdateException)
            {
                var again = await _master.UserTermsAcceptances.AsNoTracking()
                    .FirstOrDefaultAsync(a => a.UserId == userId && a.TermsVersionId == ver.TermsVersionId, ct);
                if (again != null) now = again.AcceptedAt;
            }
            _cache.Set(TermsCacheKey(userId), (true, (string?)ver.VersionCode), TimeSpan.FromMinutes(2));
            return RepoResult<AcceptTermsResult>.Ok(new AcceptTermsResult(ver.VersionCode, now));
        }

        public async Task<(bool Accepted, string? CurrentVersion)> GetTermsStatusAsync(string userId, CancellationToken ct = default)
        {
            if (_cache.TryGetValue(TermsCacheKey(userId), out (bool Accepted, string? CurrentVersion) cached))
                return cached;

            var cur = await _master.TermsVersions.AsNoTracking()
                .Where(t => t.IsCurrent)
                .Select(t => new { t.TermsVersionId, t.VersionCode })
                .FirstOrDefaultAsync(ct);
            if (cur == null)
                return (true, null);

            var accepted = await _master.UserTermsAcceptances.AsNoTracking()
                .AnyAsync(a => a.UserId == userId && a.TermsVersionId == cur.TermsVersionId, ct);
            var status = (accepted, (string?)cur.VersionCode);
            // Only cache accepted state aggressively; unaccepted state is short-lived (10s) so acceptance/tests reflect immediately.
            _cache.Set(TermsCacheKey(userId), status, accepted ? TimeSpan.FromMinutes(2) : TimeSpan.FromSeconds(10));
            return status;
        }
    }
}
