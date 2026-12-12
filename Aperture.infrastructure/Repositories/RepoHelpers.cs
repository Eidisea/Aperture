using Aperture.Domain.Entities;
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
    /// <summary>Shared repository helpers for branch scoping, cached store settings, and Identity lookups.</summary>
    public static class RepoHelpers
    {
        public static readonly TimeSpan SettingsCacheFor = TimeSpan.FromMinutes(10);
        public static string SettingsCacheKey(int companyId) => $"settings:{companyId}";

        public static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

        /// <summary>
        /// The store's one settings row, cached per company for 10 minutes (PERF-04).
        /// Shared by tenant repositories and TenantWarmUp.
        /// </summary>
        public static async Task<TenantSetting> GetSettingsAsync(TenantCrmDbContext db)
        {
            if (db.Cache == null || db.CompanyId <= 0) return await ReadSettingsAsync(db);
            if (db.Cache.TryGetValue(SettingsCacheKey(db.CompanyId), out TenantSetting? cached) && cached != null) return cached;
            var row = await ReadSettingsAsync(db);
            db.Cache.Set(SettingsCacheKey(db.CompanyId), row, SettingsCacheFor);
            return row;
        }

        private static async Task<TenantSetting> ReadSettingsAsync(TenantCrmDbContext db) =>
            await db.TenantSettings.AsNoTracking().FirstOrDefaultAsync(s => s.SettingsId == TenantSetting.SingleRowId)
            ?? new TenantSetting();

        /// <summary>
        /// Resolves the effective branch filter for a branch-scoped request (LF-R1).
        /// Adds zero SQL queries on the common default path (omitted branchId or own branch).
        /// </summary>
        public static async Task<(int? BranchId, RepoError? Error)> ResolveBranchScopeAsync(
            TenantCrmDbContext db, Actor actor, int? requestedBranchId, CancellationToken ct = default)
        {
            if (actor.Role != AppRoles.AdminClient)
            {
                var own = actor.BranchId;
                if (requestedBranchId != null && requestedBranchId.Value != own)
                    return (null, RepoErrors.Forbidden("You can only view records for your own branch."));
                return (own, null);
            }
            if (requestedBranchId == null) return (null, null);
            if (requestedBranchId.Value <= 0 || !await db.Branches.AsNoTracking().AnyAsync(b => b.BranchId == requestedBranchId.Value, ct))
                return (null, RepoErrors.Field("branchId", "The selected branch was not found."));
            return (requestedBranchId.Value, null);
        }

        public static async Task<string> ResolveBranchNameAsync(TenantCrmDbContext db, int? branchId, CancellationToken ct = default)
        {
            if (branchId == null) return "All branches";
            return await db.Branches.AsNoTracking()
                .Where(b => b.BranchId == branchId.Value)
                .Select(b => b.BranchName)
                .FirstOrDefaultAsync(ct) ?? $"Branch {branchId.Value}";
        }

        public sealed class UserWithRole
        {
            public ApplicationUser User { get; init; } = null!;
            public string? Role { get; init; }
        }

        /// <summary>Users with their roles in one SQL statement (PERF-10).</summary>
        public static IQueryable<UserWithRole> WithRole(MasterCrmDbContext master, IQueryable<ApplicationUser> users) =>
            users.Select(x => new UserWithRole
            {
                User = x,
                Role = (from ur in master.UserRoles
                        join r in master.Roles on ur.RoleId equals r.Id
                        where ur.UserId == x.Id
                        select r.Name).FirstOrDefault()
            });

        /// <summary>"maria.santos" if no store uses it, otherwise "maria.santos2", "maria.santos3"...</summary>
        public static async Task<string> FirstFreeUsernameAsync(UserManager<ApplicationUser> users, string wanted)
        {
            var name = UsernameRules.Normalize(wanted);
            if (await users.FindByNameAsync(name) == null) return name;
            for (var n = 2; ; n++)
                if (await users.FindByNameAsync(name + n) == null) return name + n;
        }

        /// <summary>Upserts a MasterCrm ApplicationUser into the tenant's dbo.Users directory (D2).</summary>
        public static async Task UpsertTenantUserAsync(TenantCrmDbContext db, ApplicationUser user, string role, CancellationToken ct = default)
        {
            var existing = await db.Users.FirstOrDefaultAsync(u => u.UserId == user.Id, ct);
            if (existing == null)
            {
                db.Users.Add(new TenantUser
                {
                    UserId = user.Id,
                    Username = user.ShortName,
                    FullName = user.FullName,
                    Role = role,
                    BranchId = user.BranchId,
                    IsActive = user.IsActive,
                    CreatedAt = StoreClock.Now
                });
            }
            else
            {
                existing.Username = user.ShortName;
                existing.FullName = user.FullName;
                existing.Role = role;
                existing.BranchId = user.BranchId;
                existing.IsActive = user.IsActive;
            }
            await db.SaveChangesAsync(ct);

            // B1: keep Branch team conversation membership in step when users are added, moved, or disabled
            if (role is AppRoles.Staff or AppRoles.Manager or AppRoles.AdminClient)
                await MessagingRepository.SyncUserBranchTeamAsync(db, user.Id, user.BranchId, user.IsActive, ct);
        }
    }
}
