using Aperture.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace Aperture.Api.Controllers.Tenant
{
    /// <summary>Daily follow-ups queue and badge counts (UC-02, UC-07, UC-12).</summary>
    [Route("tenant/follow-ups")]
    public sealed class FollowUpsController : TenantControllerBase
    {
        private readonly FollowUpService _followUps;

        public FollowUpsController(FollowUpService followUps) => _followUps = followUps;

        [HttpGet]
        public Task<IResult> Get(
            [FromQuery] string? scope, [FromQuery] string? q, [FromQuery] int? branchId,
            [FromQuery] int? page, [FromQuery] int? size, [FromQuery] bool? countsOnly, CancellationToken ct) =>
            _followUps.GetAsync(scope, q, branchId, page, size, countsOnly, User, ct);
    }
}
