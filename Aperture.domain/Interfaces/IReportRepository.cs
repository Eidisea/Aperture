using Aperture.Domain.Models.Common;
using Aperture.Domain.Models.Reports;

namespace Aperture.Domain.Interfaces
{
    public interface IReportRepository
    {
        Task<RepoResult<OperationalReportData>> LoadOperationalDataAsync(
            int companyId, Actor actor, DateTime start, DateTime end, int? branchId, CancellationToken ct = default);

        Task<RepoResult<OperationalPreviewResponse>> GetOperationalPreviewAsync(
            int companyId, Actor actor, DateTime start, DateTime end, int? branchId, CancellationToken ct = default);

        Task<RepoResult<BiReportData>> LoadBiReportDataAsync(
            int companyId, Actor actor, DateTime start, DateTime end, int? branchId, CancellationToken ct = default);

        Task<RepoResult<BiPreviewResponse>> GetBiPreviewAsync(
            int companyId, Actor actor, DateTime start, DateTime end, int? branchId, int graphCount, CancellationToken ct = default);
    }
}
