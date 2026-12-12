using Aperture.Domain.Models.Common;
using Aperture.Domain.Models.Retention;

namespace Aperture.Domain.Interfaces
{
    public interface IRiskRepository
    {
        Task<RepoResult<RiskListResponse>> ListAtRiskAsync(
            int companyId, Actor actor, string? segment, string? q, int? branchId,
            int? page, int? size, SortRequest sort, CancellationToken ct = default);
    }
}
