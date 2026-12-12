using Aperture.Domain.Entities;
using Aperture.Domain.Interfaces;
using Aperture.Domain.Models.Common;
using Aperture.Domain.Models.Master;
using Aperture.Infrastructure.Data;
using Aperture.Infrastructure.Time;
using Microsoft.EntityFrameworkCore;

namespace Aperture.Infrastructure.Repositories
{
    public sealed class MasterTenantRepository : IMasterTenantRepository
    {
        private readonly MasterCrmDbContext _master;
        private readonly ITenantStatusRepository _tenantStatus;

        public MasterTenantRepository(MasterCrmDbContext master, ITenantStatusRepository tenantStatus)
        {
            _master = master;
            _tenantStatus = tenantStatus;
        }

        public Task<List<PlanView>> GetPlansAsync(CancellationToken ct = default) =>
            _master.Plans.AsNoTracking()
                .OrderBy(p => p.MonthlyFee)
                .Select(p => new PlanView(p.PlanCode, p.PlanName, p.MonthlyFee))
                .ToListAsync(ct);

        public async Task<Paged<TenantSummary>> ListTenantsAsync(
            string? q, string? plan, string? status, int? expiringWithinDays,
            int? page, int? size, SortRequest sort, CancellationToken ct = default)
        {
            var today = StoreClock.Today;
            var raw = await _master.Companies.AsNoTracking()
                .Select(c => new
                {
                    c.CompanyId, c.CompanyCode, c.CompanyName, c.PlanCode,
                    PlanName = c.Plan != null ? c.Plan.PlanName : c.PlanCode,
                    MonthlyFee = c.Plan != null ? c.Plan.MonthlyFee : 0m,
                    c.Status, c.IsActive, c.SubscriptionStart, c.SubscriptionEnd, c.CreatedAt,
                    UserCount = _master.Users.Count(u => u.CompanyId == c.CompanyId)
                })
                .ToListAsync(ct);

            IEnumerable<TenantSummary> rows = raw.Select(c => ToSummary(
                c.CompanyId, c.CompanyCode, c.CompanyName, c.PlanCode, c.PlanName, c.MonthlyFee,
                c.Status, c.IsActive, c.SubscriptionStart, c.SubscriptionEnd, c.UserCount, c.CreatedAt, today));

            if (q is string term)
                rows = rows.Where(x => x.CompanyName.Contains(term, StringComparison.OrdinalIgnoreCase)
                    || x.CompanyCode.Contains(term, StringComparison.OrdinalIgnoreCase));

            if (plan is string p)
                rows = rows.Where(x => x.PlanCode.Equals(p, StringComparison.OrdinalIgnoreCase));

            if (status is string st)
            {
                if (st.Equals("Expired", StringComparison.OrdinalIgnoreCase))
                    rows = rows.Where(x => x.IsExpired);
                else if (st.Equals(CompanyStatus.Suspended, StringComparison.OrdinalIgnoreCase))
                    rows = rows.Where(x => !x.IsActive || x.Status.Equals(CompanyStatus.Suspended, StringComparison.OrdinalIgnoreCase));
                else if (st.Equals(CompanyStatus.Active, StringComparison.OrdinalIgnoreCase))
                    rows = rows.Where(x => x.IsActive && x.Status.Equals(CompanyStatus.Active, StringComparison.OrdinalIgnoreCase) && !x.IsExpired);
                else
                    rows = rows.Where(x => x.Status.Equals(st, StringComparison.OrdinalIgnoreCase));
            }

            if (expiringWithinDays is int days)
                rows = rows.Where(x => x.IsActive && x.Status == CompanyStatus.Active && !x.IsExpired && x.DaysRemaining <= days);

            rows = sort.Key switch
            {
                "companyCode" => sort.Descending ? rows.OrderByDescending(x => x.CompanyCode, StringComparer.OrdinalIgnoreCase) : rows.OrderBy(x => x.CompanyCode, StringComparer.OrdinalIgnoreCase),
                "planCode" => sort.Descending ? rows.OrderByDescending(x => x.PlanCode, StringComparer.OrdinalIgnoreCase).ThenBy(x => x.CompanyName, StringComparer.OrdinalIgnoreCase) : rows.OrderBy(x => x.PlanCode, StringComparer.OrdinalIgnoreCase).ThenBy(x => x.CompanyName, StringComparer.OrdinalIgnoreCase),
                "status" => sort.Descending ? rows.OrderByDescending(x => x.Status, StringComparer.OrdinalIgnoreCase).ThenBy(x => x.CompanyName, StringComparer.OrdinalIgnoreCase) : rows.OrderBy(x => x.Status, StringComparer.OrdinalIgnoreCase).ThenBy(x => x.CompanyName, StringComparer.OrdinalIgnoreCase),
                "subscriptionEnd" => sort.Descending ? rows.OrderByDescending(x => x.SubscriptionEnd).ThenBy(x => x.CompanyName, StringComparer.OrdinalIgnoreCase) : rows.OrderBy(x => x.SubscriptionEnd).ThenBy(x => x.CompanyName, StringComparer.OrdinalIgnoreCase),
                "daysRemaining" => sort.Descending ? rows.OrderByDescending(x => x.DaysRemaining).ThenBy(x => x.CompanyName, StringComparer.OrdinalIgnoreCase) : rows.OrderBy(x => x.DaysRemaining).ThenBy(x => x.CompanyName, StringComparer.OrdinalIgnoreCase),
                "createdAt" => sort.Descending ? rows.OrderByDescending(x => x.CreatedAt).ThenByDescending(x => x.CompanyId) : rows.OrderBy(x => x.CreatedAt).ThenBy(x => x.CompanyId),
                "companyName" => sort.Descending ? rows.OrderByDescending(x => x.CompanyName, StringComparer.OrdinalIgnoreCase) : rows.OrderBy(x => x.CompanyName, StringComparer.OrdinalIgnoreCase),
                _ => sort.Descending ? rows.OrderByDescending(x => x.CompanyName, StringComparer.OrdinalIgnoreCase) : rows.OrderBy(x => x.CompanyName, StringComparer.OrdinalIgnoreCase)
            };

            return rows.ToPaged(page, size);
        }

        public async Task<TenantDetail?> GetDetailAsync(int companyId, CancellationToken ct = default)
        {
            var today = StoreClock.Today;
            var row = await _master.Companies.AsNoTracking()
                .Where(c => c.CompanyId == companyId)
                .Select(c => new
                {
                    c.CompanyId, c.CompanyCode, c.CompanyName, c.PlanCode,
                    PlanName = c.Plan != null ? c.Plan.PlanName : c.PlanCode,
                    MonthlyFee = c.Plan != null ? c.Plan.MonthlyFee : 0m,
                    c.Status, c.IsActive, c.SubscriptionStart, c.SubscriptionEnd, c.CreatedAt,
                    ActiveUsers = _master.Users.Count(u => u.CompanyId == c.CompanyId && u.IsActive),
                    DisabledUsers = _master.Users.Count(u => u.CompanyId == c.CompanyId && !u.IsActive),
                    Db = _master.CompanyDatabases
                        .Where(d => d.CompanyId == c.CompanyId)
                        .OrderByDescending(d => d.IsActive).ThenBy(d => d.CompanyDatabaseId)
                        .Select(d => new TenantDatabaseView(
                            d.CompanyDatabaseId, d.CompanyId, d.ServerName, d.DatabaseName,
                            d.IsActive, d.CredentialKey,
                            !string.IsNullOrEmpty(d.SqlUserId) && !string.IsNullOrEmpty(d.SqlPasswordEnc),
                            d.SqlUserId))
                        .FirstOrDefault()
                })
                .FirstOrDefaultAsync(ct);

            if (row == null) return null;
            var summary = ToSummary(
                row.CompanyId, row.CompanyCode, row.CompanyName, row.PlanCode, row.PlanName, row.MonthlyFee,
                row.Status, row.IsActive, row.SubscriptionStart, row.SubscriptionEnd,
                row.ActiveUsers + row.DisabledUsers, row.CreatedAt, today);
            return new TenantDetail(summary, row.Db, row.ActiveUsers, row.DisabledUsers);
        }

        public async Task<RepoResult<TenantDetail>> ChangePlanAsync(int companyId, string planCode, CancellationToken ct = default)
        {
            var company = await _master.Companies.FirstOrDefaultAsync(c => c.CompanyId == companyId, ct);
            if (company == null) return RepoResult<TenantDetail>.Fail(RepoErrors.NotFound("The tenant"));

            var planExists = await _master.Plans.AsNoTracking().AnyAsync(p => p.PlanCode == planCode, ct);
            if (!planExists) return RepoResult<TenantDetail>.Fail(RepoErrors.Field("planCode", $"Unknown plan '{planCode}'."));

            company.PlanCode = planCode;
            await _master.SaveChangesAsync(ct);
            _tenantStatus.Invalidate(companyId);
            return RepoResult<TenantDetail>.Ok((await GetDetailAsync(companyId, ct))!);
        }

        public async Task<RepoResult<TenantDetail>> ChangeSubscriptionAsync(
            int companyId, DateTime start, DateTime end, CancellationToken ct = default)
        {
            var company = await _master.Companies.FirstOrDefaultAsync(c => c.CompanyId == companyId, ct);
            if (company == null) return RepoResult<TenantDetail>.Fail(RepoErrors.NotFound("The tenant"));

            company.SubscriptionStart = start;
            company.SubscriptionEnd = end;
            await _master.SaveChangesAsync(ct);
            _tenantStatus.Invalidate(companyId);
            return RepoResult<TenantDetail>.Ok((await GetDetailAsync(companyId, ct))!);
        }

        public async Task<RepoResult<TenantDetail>> SetSuspendedAsync(int companyId, bool suspend, CancellationToken ct = default)
        {
            var company = await _master.Companies.FirstOrDefaultAsync(c => c.CompanyId == companyId, ct);
            if (company == null) return RepoResult<TenantDetail>.Fail(RepoErrors.NotFound("The tenant"));

            if (suspend)
            {
                company.Status = CompanyStatus.Suspended;
                company.IsActive = false;
            }
            else
            {
                company.Status = CompanyStatus.Active;
                company.IsActive = true;
            }
            await _master.SaveChangesAsync(ct);
            _tenantStatus.Invalidate(companyId);
            return RepoResult<TenantDetail>.Ok((await GetDetailAsync(companyId, ct))!);
        }

        public async Task<RepoResult<CompanyView>> CreateCompanyAsync(
            string code, string name, string planCode, DateTime start, DateTime end, CancellationToken ct = default)
        {
            if (!await _master.Plans.AsNoTracking().AnyAsync(p => p.PlanCode == planCode, ct))
                return RepoResult<CompanyView>.Fail(RepoErrors.Field("planCode", $"Unknown plan '{planCode}'."));
            if (await _master.Companies.AsNoTracking().AnyAsync(c => c.CompanyCode == code, ct))
                return RepoResult<CompanyView>.Fail(RepoErrors.Field("companyCode", $"Company code '{code}' already exists.", statusCode: 409));

            var company = new Company
            {
                CompanyCode = code,
                CompanyName = name,
                PlanCode = planCode,
                Status = CompanyStatus.Active,
                IsActive = true,
                SubscriptionStart = start,
                SubscriptionEnd = end,
                CreatedAt = DateTime.UtcNow
            };
            _master.Companies.Add(company);
            await _master.SaveChangesAsync(ct);

            var view = new CompanyView(company.CompanyId, company.CompanyCode, company.CompanyName, company.PlanCode,
                company.Status, company.IsActive, company.SubscriptionStart, company.SubscriptionEnd, company.CreatedAt);
            return RepoResult<CompanyView>.Ok(view);
        }

        public Task<bool> CompanyExistsAsync(int companyId, CancellationToken ct = default) =>
            _master.Companies.AsNoTracking().AnyAsync(c => c.CompanyId == companyId, ct);

        public async Task<CompanyDatabaseView> CreateCompanyDatabaseAsync(
            int companyId, string server, string database, string credentialKey, bool isActive, CancellationToken ct = default)
        {
            var row = new CompanyDatabase
            {
                CompanyId = companyId,
                ServerName = server,
                DatabaseName = database,
                CredentialKey = credentialKey,
                IsActive = isActive
            };
            _master.CompanyDatabases.Add(row);
            await _master.SaveChangesAsync(ct);
            _tenantStatus.Invalidate(row.CompanyId);

            return new CompanyDatabaseView(row.CompanyDatabaseId, row.CompanyId, row.ServerName, row.DatabaseName,
                row.IsActive, row.CredentialKey);
        }

        internal static TenantSummary ToSummary(
            int companyId, string companyCode, string companyName, string planCode, string planName, decimal monthlyFee,
            string status, bool isActive, DateTime start, DateTime end, int userCount, DateTime createdAt, DateTime today)
        {
            var daysRemaining = (end.Date - today).Days;
            var isExpired = daysRemaining < 0;
            var isExpiringSoon = isActive && status == CompanyStatus.Active && !isExpired && daysRemaining <= 30;
            return new TenantSummary(
                companyId, companyCode, companyName, planCode, planName, monthlyFee,
                status, isActive, start, end, daysRemaining, isExpired, isExpiringSoon, userCount, createdAt);
        }
    }
}
