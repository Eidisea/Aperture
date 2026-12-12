using Aperture.Domain.Models.Branches;
using Aperture.Domain.Models.Common;

namespace Aperture.Domain.Interfaces
{
    public interface IBranchRepository
    {
        Task<Paged<BranchView>> ListAsync(int companyId, string? q, bool showInactive, int? page, int? size, CancellationToken ct = default);
        Task<RepoResult<BranchView>> CreateAsync(int companyId, string name, string? address, bool isActive, CancellationToken ct = default);
        Task<RepoResult<BranchView>> UpdateAsync(int companyId, int id, string name, string? address, bool isActive, CancellationToken ct = default);
        Task<bool> ExistsAsync(int companyId, int branchId, CancellationToken ct = default);
        Task<string> GetNameAsync(int companyId, int? branchId, CancellationToken ct = default);
    }
}
