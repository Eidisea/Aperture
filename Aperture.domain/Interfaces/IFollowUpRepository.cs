using Aperture.Domain.Models.Common;
using Aperture.Domain.Models.FollowUps;

namespace Aperture.Domain.Interfaces
{
    public interface IFollowUpRepository
    {
        Task<RepoResult<FollowUpPage>> GetPageAsync(
            int companyId, Actor actor, bool isStandardOrUp,
            string scope, string? q, int? branchId, int? page, int? size, bool countsOnly, CancellationToken ct = default);
    }
}
