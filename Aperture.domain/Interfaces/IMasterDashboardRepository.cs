using Aperture.Domain.Models.Master;

namespace Aperture.Domain.Interfaces
{
    public interface IMasterDashboardRepository
    {
        Task<MasterDashboard> BuildAsync(CancellationToken ct = default);
    }
}
