using Aperture.Domain.Models.Common;
using Aperture.Domain.Models.Home;

namespace Aperture.Domain.Interfaces
{
    public interface IHomeRepository
    {
        Task<RepoResult<HomeResponse>> BuildHomeDataAsync(
            int companyId, Actor actor, bool isStandardOrUp, int? branchId, CancellationToken ct = default);
    }
}
