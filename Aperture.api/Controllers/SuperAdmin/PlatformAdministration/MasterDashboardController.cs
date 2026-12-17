using Aperture.Api.Auth;
using Aperture.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Aperture.Api.Controllers.Master
{
    /// <summary>UC-10 / LF-R5: Super Admin platform-wide BI metrics from Master DB only.</summary>
    [ApiController]
    [Route("master/dashboard")]
    [Authorize(Policy = Policies.SuperAdmin)]
    [Tags("Master")]
    public sealed class MasterDashboardController : ControllerBase
    {
        private readonly MasterDashboardService _dashboard;

        public MasterDashboardController(MasterDashboardService dashboard) => _dashboard = dashboard;

        [HttpGet]
        public async Task<ActionResult<MasterDashboard>> Get(CancellationToken ct) =>
            Ok(await _dashboard.BuildAsync(ct));
    }
}
