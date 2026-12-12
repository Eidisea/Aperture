namespace Aperture.Api.Services
{
    /// <summary>
    /// UC-10 Master Business Intelligence (LF-R5): reads the master database ONLY and never opens any tenant database.
    /// Computes tenant counts per plan, active / expiring-within-30-days / expired-or-suspended counts,
    /// current monthly subscription revenue, and a 12-month revenue series from subscription dates.
    /// </summary>
    public sealed class MasterDashboardService
    {
        private readonly IMasterDashboardRepository _repo;

        public MasterDashboardService(IMasterDashboardRepository repo) => _repo = repo;

        public Task<MasterDashboard> BuildAsync(CancellationToken ct = default) =>
            _repo.BuildAsync(ct);
    }
}
