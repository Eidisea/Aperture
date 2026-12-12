using Aperture.Domain.Models.Auth;
using Aperture.Domain.Models.Common;

namespace Aperture.Domain.Interfaces
{
    public interface IAuthRepository
    {
        Task<RepoResult<AuthenticatedUser>> AuthenticateAsync(string username, string password);
        Task<RepoError?> ChangePasswordAsync(string userId, string currentPassword, string newPassword);
    }
}
