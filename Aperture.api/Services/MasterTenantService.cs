using Aperture.Domain.Entities;
using Aperture.Infrastructure.Data;
using Aperture.Infrastructure.Time;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using static Aperture.Api.Services.TenantApi;

namespace Aperture.Api.Services
{
    /// <summary>UC-09 Master tenant & subscription management (SuperAdmin only; reads MasterCrm only, returns DTOs only).</summary>
    public sealed class MasterTenantService
    {
        private static readonly string[] TenantSortKeys =
            { "companyName", "companyCode", "planCode", "status", "subscriptionEnd", "daysRemaining", "createdAt" };

        private readonly MasterCrmDbContext _master;
        private readonly IMemoryCache _cache;

        public MasterTenantService(MasterCrmDbContext master, IMemoryCache cache)
        {
            _master = master;
            _cache = cache;
        }

        public Task<List<PlanView>> GetPlansAsync(CancellationToken ct = default) =>
            _master.Plans.AsNoTracking()
                .OrderBy(p => p.MonthlyFee)
                .Select(p => new PlanView(p.PlanCode, p.PlanName, p.MonthlyFee))
                .ToListAsync(ct);

        public async Task<IResult> ListTenantsAsync(string? q, string? plan, string? status, int? expiringWithinDays,
            int? page, int? size, string? sortBy, string? sortDir, CancellationToken ct = default)
        {
            if (!TryParseSort(sortBy, sortDir, TenantSortKeys, false, out var sort, out var sortErr))
                return sortErr!;
            if (expiringWithinDays is < 0)
                return FieldError("expiringWithinDays", "expiringWithinDays must be 0 or greater.");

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

            if (Clean(q) is string term)
                rows = rows.Where(x => x.CompanyName.Contains(term, StringComparison.OrdinalIgnoreCase)
                    || x.CompanyCode.Contains(term, StringComparison.OrdinalIgnoreCase));

            if (Clean(plan) is string p)
                rows = rows.Where(x => x.PlanCode.Equals(p, StringComparison.OrdinalIgnoreCase));

            if (Clean(status) is string st)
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

            return Results.Ok(rows.ToPaged(page, size));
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

        public async Task<IResult> ChangePlanAsync(int companyId, TenantPlanChange body, CancellationToken ct = default)
        {
            var code = Clean(body.PlanCode)?.ToUpperInvariant();
            if (code == null) return FieldError("planCode", "Pick a subscription plan.");

            var company = await _master.Companies.FirstOrDefaultAsync(c => c.CompanyId == companyId, ct);
            if (company == null) return NotFound("The tenant");

            var planExists = await _master.Plans.AsNoTracking().AnyAsync(p => p.PlanCode == code, ct);
            if (!planExists) return FieldError("planCode", $"Unknown plan '{code}'.");

            company.PlanCode = code;
            await _master.SaveChangesAsync(ct);
            TenantStatusGuard.Invalidate(_cache, companyId);
            return Results.Ok(await GetDetailAsync(companyId, ct));
        }

        public async Task<IResult> ChangeSubscriptionAsync(int companyId, TenantSubscriptionChange body, CancellationToken ct = default)
        {
            if (body.SubscriptionStart == null) return FieldError("subscriptionStart", "Enter a subscription start date.");
            if (body.SubscriptionEnd == null) return FieldError("subscriptionEnd", "Enter a subscription end date.");
            var start = body.SubscriptionStart.Value.Date;
            var end = body.SubscriptionEnd.Value.Date;
            if (end < start) return FieldError("subscriptionEnd", "Subscription end date must be on or after the start date.");

            var company = await _master.Companies.FirstOrDefaultAsync(c => c.CompanyId == companyId, ct);
            if (company == null) return NotFound("The tenant");

            company.SubscriptionStart = start;
            company.SubscriptionEnd = end;
            await _master.SaveChangesAsync(ct);
            TenantStatusGuard.Invalidate(_cache, companyId);
            return Results.Ok(await GetDetailAsync(companyId, ct));
        }

        public async Task<IResult> SetSuspendedAsync(int companyId, bool suspend, CancellationToken ct = default)
        {
            var company = await _master.Companies.FirstOrDefaultAsync(c => c.CompanyId == companyId, ct);
            if (company == null) return NotFound("The tenant");

            if (suspend)
            {
                company.Status = CompanyStatus.Suspended;
            }
            else
            {
                company.Status = CompanyStatus.Active;
                company.IsActive = true;
            }
            await _master.SaveChangesAsync(ct);
            TenantStatusGuard.Invalidate(_cache, companyId);
            return Results.Ok(await GetDetailAsync(companyId, ct));
        }

        public async Task<IResult> CreateCompanyAsync(CompanyCreateRequest body, CancellationToken ct = default)
        {
            var code = Clean(body.CompanyCode)?.ToUpperInvariant();
            var name = Clean(body.CompanyName);
            var planCode = (Clean(body.PlanCode) ?? PlanCodes.Basic).ToUpperInvariant();
            if (code == null || code.Length > 20) return FieldError("companyCode", "Enter a company code (20 characters or fewer).");
            if (name == null || name.Length > 150) return FieldError("companyName", "Enter a company name (150 characters or fewer).");

            var start = (body.SubscriptionStart ?? StoreClock.Today).Date;
            var end = (body.SubscriptionEnd ?? start.AddYears(1)).Date;
            if (end < start) return FieldError("subscriptionEnd", "Subscription end date must be on or after the start date.");

            if (!await _master.Plans.AsNoTracking().AnyAsync(p => p.PlanCode == planCode, ct))
                return FieldError("planCode", $"Unknown plan '{planCode}'.");
            if (await _master.Companies.AsNoTracking().AnyAsync(c => c.CompanyCode == code, ct))
                return FieldError("companyCode", $"Company code '{code}' already exists.", status: 409);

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
            return Results.Created($"/companies/{company.CompanyId}", view);
        }

        public async Task<IResult> CreateCompanyDatabaseAsync(CompanyDatabaseCreateRequest body, CancellationToken ct = default)
        {
            var server = Clean(body.ServerName);
            var database = Clean(body.DatabaseName);
            var key = Clean(body.CredentialKey);
            if (body.CompanyId <= 0 || !await _master.Companies.AsNoTracking().AnyAsync(c => c.CompanyId == body.CompanyId, ct))
                return FieldError("companyId", "Company was not found.", status: 404);
            if (server == null || server.Length > 200) return FieldError("serverName", "Enter a valid server name.");
            if (database == null || database.Length > 128) return FieldError("databaseName", "Enter a valid database name.");
            if (key == null || key.Length > 64) return FieldError("credentialKey", "Enter a credential key.");

            var row = new CompanyDatabase
            {
                CompanyId = body.CompanyId,
                ServerName = server,
                DatabaseName = database,
                CredentialKey = key,
                IsActive = body.IsActive
            };
            _master.CompanyDatabases.Add(row);
            await _master.SaveChangesAsync(ct);
            TenantStatusGuard.Invalidate(_cache, row.CompanyId);

            var view = new CompanyDatabaseView(row.CompanyDatabaseId, row.CompanyId, row.ServerName, row.DatabaseName,
                row.IsActive, row.CredentialKey);
            return Results.Created($"/company-databases/{row.CompanyDatabaseId}", view);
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
