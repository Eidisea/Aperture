using Aperture.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace Aperture.Api.Controllers.Tenant
{
    /// <summary>Role-aware Home workspace payload in one request (UC-02, UC-03, UC-04, UC-07).</summary>
    [Route("tenant/home")]
    public sealed class HomeController : TenantControllerBase
    {
        private readonly HomeService _home;

        public HomeController(HomeService home) => _home = home;

        [HttpGet]
        public Task<IResult> Get([FromQuery] int? branchId, CancellationToken ct) =>
            _home.BuildAsync(User, branchId, ct);
    }
}
