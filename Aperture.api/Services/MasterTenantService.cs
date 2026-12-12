using Aperture.Domain.Entities;
using Aperture.Infrastructure.Time;
using static Aperture.Api.Services.TenantApi;

namespace Aperture.Api.Services
{
    /// <summary>UC-09 Master tenant &amp; subscription management (SuperAdmin only; reads MasterCrm only, returns DTOs only).</summary>
    public sealed class MasterTenantService
    {
        private static readonly string[] TenantSortKeys =
            { "companyName", "companyCode", "planCode", "status", "subscriptionEnd", "daysRemaining", "createdAt" };

        private readonly IMasterTenantRepository _repo;

        public MasterTenantService(IMasterTenantRepository repo) => _repo = repo;

        public Task<List<PlanView>> GetPlansAsync(CancellationToken ct = default) =>
            _repo.GetPlansAsync(ct);

        public async Task<IResult> ListTenantsAsync(string? q, string? plan, string? status, int? expiringWithinDays,
            int? page, int? size, string? sortBy, string? sortDir, CancellationToken ct = default)
        {
            if (!TryParseSort(sortBy, sortDir, TenantSortKeys, false, out var sort, out var sortErr))
                return sortErr!;
            if (expiringWithinDays is < 0)
                return FieldError("expiringWithinDays", "expiringWithinDays must be 0 or greater.");

            return Results.Ok(await _repo.ListTenantsAsync(
                Clean(q), Clean(plan), Clean(status), expiringWithinDays, page, size, sort, ct));
        }

        public Task<TenantDetail?> GetDetailAsync(int companyId, CancellationToken ct = default) =>
            _repo.GetDetailAsync(companyId, ct);

        public async Task<IResult> ChangePlanAsync(int companyId, TenantPlanChange body, CancellationToken ct = default)
        {
            var code = Clean(body.PlanCode)?.ToUpperInvariant();
            if (code == null) return FieldError("planCode", "Pick a subscription plan.");

            var res = await _repo.ChangePlanAsync(companyId, code, ct);
            return res.IsError ? ToErrorResult(res.Error!) : Results.Ok(res.Value);
        }

        public async Task<IResult> ChangeSubscriptionAsync(int companyId, TenantSubscriptionChange body, CancellationToken ct = default)
        {
            if (body.SubscriptionStart == null) return FieldError("subscriptionStart", "Enter a subscription start date.");
            if (body.SubscriptionEnd == null) return FieldError("subscriptionEnd", "Enter a subscription end date.");
            var start = body.SubscriptionStart.Value.Date;
            var end = body.SubscriptionEnd.Value.Date;
            if (end < start) return FieldError("subscriptionEnd", "Subscription end date must be on or after the start date.");

            var res = await _repo.ChangeSubscriptionAsync(companyId, start, end, ct);
            return res.IsError ? ToErrorResult(res.Error!) : Results.Ok(res.Value);
        }

        public async Task<IResult> SetSuspendedAsync(int companyId, bool suspend, CancellationToken ct = default)
        {
            var res = await _repo.SetSuspendedAsync(companyId, suspend, ct);
            return res.IsError ? ToErrorResult(res.Error!) : Results.Ok(res.Value);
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

            var res = await _repo.CreateCompanyAsync(code, name, planCode, start, end, ct);
            return res.IsError ? ToErrorResult(res.Error!) : Results.Created($"/companies/{res.Value!.CompanyId}", res.Value);
        }

        public async Task<IResult> CreateCompanyDatabaseAsync(CompanyDatabaseCreateRequest body, CancellationToken ct = default)
        {
            var server = Clean(body.ServerName);
            var database = Clean(body.DatabaseName);
            var key = Clean(body.CredentialKey);
            if (body.CompanyId <= 0 || !await _repo.CompanyExistsAsync(body.CompanyId, ct))
                return FieldError("companyId", "Company was not found.", status: 404);
            if (server == null || server.Length > 200) return FieldError("serverName", "Enter a valid server name.");
            if (database == null || database.Length > 128) return FieldError("databaseName", "Enter a valid database name.");
            if (key == null || key.Length > 60) return FieldError("credentialKey", "Enter a credential key.");

            var view = await _repo.CreateCompanyDatabaseAsync(body.CompanyId, server, database, key, body.IsActive, ct);
            return Results.Created($"/company-databases/{view.CompanyDatabaseId}", view);
        }
    }
}
