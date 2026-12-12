using Aperture.Domain.Models.Common;
using Aperture.Domain.Models.Settings;

namespace Aperture.Domain.Interfaces
{
    public interface ISettingsRepository
    {
        Task<SettingsView> GetViewAsync(int companyId);
        Task<RepoResult<SettingsView>> UpdateAsync(int companyId, SettingsSave body);
    }
}
