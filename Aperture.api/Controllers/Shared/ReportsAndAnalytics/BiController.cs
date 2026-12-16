using Aperture.Api.Auth;
using Aperture.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Aperture.Api.Controllers.Tenant
{
    /// <summary>UC-06: strategic BI summary (7 KPIs + 6 graphs) and graph drill-down records.</summary>
    [Route("tenant/bi")]
    [Authorize(Policy = Policies.ManagerOrAdmin)]
    public sealed class BiController : TenantControllerBase
    {
        private readonly BiService _bi;

        public BiController(BiService bi) => _bi = bi;

        [HttpGet("summary")]
        public Task<IResult> Summary([FromQuery] DateTime? from, [FromQuery] DateTime? to, [FromQuery] int? branchId, CancellationToken ct) =>
            _bi.GetSummaryAsync(from, to, branchId, User, ct);

        [HttpGet("graphs/{n:int}/records")]
        public Task<IResult> GraphRecords(int n, [FromQuery] string? key, [FromQuery] DateTime? from, [FromQuery] DateTime? to,
            [FromQuery] int? branchId, [FromQuery] int? page, [FromQuery] int? size, CancellationToken ct) =>
            _bi.GetGraphRecordsAsync(n, key, from, to, branchId, page, size, User, ct);

        /// <summary>Final round P7 (note 4): the rows behind one KPI tile; key from the metric catalog (for example repeat-customer-rate).</summary>
        [HttpGet("kpis/{key}/records")]
        public Task<IResult> KpiRecords(string key, [FromQuery] DateTime? from, [FromQuery] DateTime? to,
            [FromQuery] int? branchId, [FromQuery] int? page, [FromQuery] int? size, CancellationToken ct) =>
            _bi.GetKpiRecordsAsync(key, from, to, branchId, page, size, User, ct);
    }
}
