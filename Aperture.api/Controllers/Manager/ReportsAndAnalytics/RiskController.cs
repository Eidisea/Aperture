using Aperture.Api.Auth;
using Aperture.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Aperture.Api.Controllers.Tenant
{
    /// <summary>UC-07: at-risk and lost customer list from vw_CustomerRisk.</summary>
    [Route("tenant/risk")]
    [Authorize(Policy = Policies.ManagerOrAdmin)]
    public sealed class RiskController : TenantControllerBase
    {
        private readonly RiskService _risk;

        public RiskController(RiskService risk) => _risk = risk;

        [HttpGet]
        public Task<IResult> List(
            [FromQuery] string? segment, [FromQuery] string? q, [FromQuery] int? branchId,
            [FromQuery] int? page, [FromQuery] int? size,
            [FromQuery] string? sortBy, [FromQuery] string? sortDir, CancellationToken ct) =>
            _risk.ListAsync(segment, q, branchId, page, size, sortBy, sortDir, User, ct);
    }
}
