using Aperture.Domain.Models.Auth;
using Aperture.Domain.Models.Common;

namespace Aperture.Domain.Interfaces
{
    public interface IAuthRepository
    {
        Task<RepoResult<AuthenticatedUser>> AuthenticateAsync(string username, string password);
        Task<RepoError?> ChangePasswordAsync(string userId, string currentPassword, string newPassword);
        Task<TermsVersionDto?> GetCurrentTermsAsync(string userId, CancellationToken ct = default);
        Task<RepoResult<AcceptTermsResult>> AcceptTermsAsync(string userId, string versionCode, string? appVersion, string? userAgent, CancellationToken ct = default);
        Task<(bool Accepted, string? CurrentVersion)> GetTermsStatusAsync(string userId, CancellationToken ct = default);
    }
}
