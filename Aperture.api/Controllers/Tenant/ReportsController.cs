using Aperture.Api.Auth;
using Aperture.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Aperture.Api.Controllers.Tenant
{
    /// <summary>UC-05: locked PDF operational and BI reports plus preview counts.</summary>
    [Route("tenant/reports")]
    [Authorize(Policy = Policies.ManagerOrAdmin)]
    public sealed class ReportsController : TenantControllerBase
    {
        private readonly ReportService _reports;

        public ReportsController(ReportService reports) => _reports = reports;

        [HttpGet("operational")]
        public Task<IResult> OperationalPdf([FromQuery] DateTime? from, [FromQuery] DateTime? to, [FromQuery] int? branchId, CancellationToken ct) =>
            _reports.OperationalPdfAsync(from, to, branchId, User, ct);

        [HttpGet("operational/preview")]
        public Task<IResult> OperationalPreview([FromQuery] DateTime? from, [FromQuery] DateTime? to, [FromQuery] int? branchId, CancellationToken ct) =>
            _reports.OperationalPreviewAsync(from, to, branchId, User, ct);

        [HttpGet("bi")]
        public Task<IResult> BiPdf([FromQuery] DateTime? from, [FromQuery] DateTime? to, [FromQuery] int? branchId, CancellationToken ct) =>
            _reports.BiPdfAsync(from, to, branchId, User, ct);

        [HttpGet("bi/preview")]
        public Task<IResult> BiPreview([FromQuery] DateTime? from, [FromQuery] DateTime? to, [FromQuery] int? branchId, CancellationToken ct) =>
            _reports.BiPreviewAsync(from, to, branchId, User, ct);
    }
}
