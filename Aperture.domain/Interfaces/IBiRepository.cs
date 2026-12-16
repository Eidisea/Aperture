using Aperture.Domain.Models.Bi;
using Aperture.Domain.Models.Common;

namespace Aperture.Domain.Interfaces
{
    public interface IBiRepository
    {
        Task<RepoResult<BiLoadedData>> LoadBiSummaryDataAsync(
            int companyId, DateTime start, DateTime end, int? branchId,
            (string Key, string Label, decimal Min, decimal Max)[] bands, decimal noCeiling,
            CancellationToken ct = default);

        Task<RepoResult<BiRecordsPage?>> GetGraphRecordsAsync(
            int companyId, Actor actor, int graphNumber, string key, DateTime start, DateTime end,
            int? branchId, int? page, int? size,
            (string Key, string Label, decimal Min, decimal Max)[] bands, decimal noCeiling,
            Func<IReadOnlyList<LabelCount>, (List<int> Ids, bool IncludeNone, List<string> Names)?> resolveOtherSlice,
            CancellationToken ct = default);

        /// <summary>Final round P7: the rows behind one KPI (key from BiMetricCatalog); null when the key is unknown.</summary>
        Task<RepoResult<BiRecordsPage?>> GetKpiRecordsAsync(
            int companyId, Actor actor, string key, DateTime start, DateTime end, int? branchId, int? page, int? size,
            CancellationToken ct = default);
    }
}
