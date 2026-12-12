using Aperture.Domain.Models.Common;
using Aperture.Domain.Models.Master;

namespace Aperture.Domain.Interfaces
{
    public interface IOnboardingRepository
    {
        Task<RepoResult<TenantOnboarded>> OnboardModeBAsync(
            string companyCode,
            string companyName,
            string planCode,
            DateTime subscriptionStart,
            DateTime subscriptionEnd,
            string adminFullName,
            string adminUsernameRaw,
            string serverName,
            string databaseName,
            string sqlUserId,
            string sqlPasswordPlain,
            string sqlPasswordEncrypted,
            string temporaryPassword,
            CancellationToken ct = default);
    }
}
