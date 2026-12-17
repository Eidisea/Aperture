using Aperture.Domain.Models.Retention;

namespace Aperture.Domain.Interfaces
{
    public interface IRetentionAutomationRepository
    {
        Task<List<int>> GetActiveStandardOrPremiumCompanyIdsAsync(CancellationToken ct = default);
        Task<AutomationStatusDto> GetStatusAsync(int companyId, CancellationToken ct = default);
        Task<AutomationRunDto> RunTenantSweepAsync(
            int companyId,
            string triggerKind,
            int? scheduledHourCheck,
            Func<int, int, int, CancellationToken, Task<(bool Sent, bool Halted, string? HaltReason)>> autoDeliver,
            CancellationToken ct = default);
    }
}
