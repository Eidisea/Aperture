using Aperture.Domain.Models.Common;
using Aperture.Domain.Models.Users;

namespace Aperture.Domain.Interfaces
{
    public interface IUserRepository
    {
        Task<RepoResult<Paged<UserView>>> ListAsync(int companyId, string? q, string? role, int? branchId, int? page, int? size, SortRequest sort, CancellationToken ct = default);
        Task<RepoResult<UserCreated>> CreateAsync(int companyId, UserCreate body, string temporaryPassword, CancellationToken ct = default);
        Task<RepoResult<UserView>> UpdateAsync(int companyId, string callerUserId, string id, UserUpdate body, CancellationToken ct = default);
        Task<string> SuggestUsernameAsync(string fullName);
        Task<RepoError?> SetActiveAsync(int companyId, string callerUserId, string id, bool active);
    }
}
