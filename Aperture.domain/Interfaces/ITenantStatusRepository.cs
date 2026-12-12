namespace Aperture.Domain.Interfaces
{
    /// <summary>Cached MasterCrm tenant status lookup and invalidation for the LF-R6 runtime guard.</summary>
    public interface ITenantStatusRepository
    {
        Task<bool> IsAllowedAsync(int companyId, CancellationToken ct = default);
        void MarkActive(int companyId);
        void Invalidate(int companyId);
    }
}
