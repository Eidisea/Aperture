using Aperture.Domain.Models.Common;
using Aperture.Domain.Models.Customers;

namespace Aperture.Domain.Interfaces
{
    public interface ICustomerRepository
    {
        Task<RepoResult<Paged<CustomerSummary>>> ListAsync(
            int companyId, Actor actor, bool isStandardOrUp,
            string? q, string? search, string? segment, string? status, bool? includeInactive,
            DateTime? addedFrom, DateTime? addedTo, DateTime? repeatFrom, DateTime? repeatTo,
            bool? detailsMissing, int? branchId, int? page, int? size, SortRequest sort, CancellationToken ct = default);

        Task<CustomerPicksResponse> PicksAsync(int companyId, CancellationToken ct = default);

        Task<MobileMatch?> FindByMobileAsync(int companyId, string duplicateKey);

        Task<RepoResult<Paged<HistoryEntry>>> GetHistoryAsync(
            int companyId, Actor actor, bool isStandardOrUp,
            int id, string? kind, string? q, int? branchId, int? page, int? size, CancellationToken ct = default);

        Task<CustomerDetail?> GetDetailAsync(int companyId, Actor actor, bool isStandardOrUp, int id, CancellationToken ct = default);

        Task<RepoResult<CustomerDetail>> CreateAsync(int companyId, Actor actor, bool isStandardOrUp, CustomerSave body, SyncStamp? sync = null);

        Task<RepoResult<CustomerDetail>> UpdateAsync(int companyId, Actor actor, bool isStandardOrUp, int id, CustomerSave body);

        Task<bool> SetActiveAsync(int companyId, int id, bool active);
    }
}
