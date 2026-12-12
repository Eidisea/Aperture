using Aperture.Domain.Models.Common;
using Aperture.Domain.Models.Master;

namespace Aperture.Domain.Interfaces
{
    public interface IMasterTenantRepository
    {
        Task<List<PlanView>> GetPlansAsync(CancellationToken ct = default);

        Task<Paged<TenantSummary>> ListTenantsAsync(
            string? q, string? plan, string? status, int? expiringWithinDays,
            int? page, int? size, SortRequest sort, CancellationToken ct = default);

        Task<TenantDetail?> GetDetailAsync(int companyId, CancellationToken ct = default);

        Task<RepoResult<TenantDetail>> ChangePlanAsync(int companyId, string planCode, CancellationToken ct = default);

        Task<RepoResult<TenantDetail>> ChangeSubscriptionAsync(
            int companyId, DateTime start, DateTime end, CancellationToken ct = default);

        Task<RepoResult<TenantDetail>> SetSuspendedAsync(int companyId, bool suspend, CancellationToken ct = default);

        Task<RepoResult<CompanyView>> CreateCompanyAsync(
            string code, string name, string planCode, DateTime start, DateTime end, CancellationToken ct = default);

        Task<bool> CompanyExistsAsync(int companyId, CancellationToken ct = default);

        Task<CompanyDatabaseView> CreateCompanyDatabaseAsync(
            int companyId, string server, string database, string credentialKey, bool isActive, CancellationToken ct = default);
    }
}
