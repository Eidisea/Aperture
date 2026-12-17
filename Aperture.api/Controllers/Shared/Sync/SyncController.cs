using Aperture.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace Aperture.Api.Controllers.Tenant
{
    /// <summary>UC-02 / UC-03 / UC-04: offline queue batch upload with idempotent ClientRowId handling.</summary>
    [Route("tenant/sync")]
    public sealed class SyncController : TenantControllerBase
    {
        private readonly SyncService _sync;

        public SyncController(SyncService sync) => _sync = sync;

        [HttpPost]
        public Task<IResult> Sync([FromBody] SyncBatch body) =>
            _sync.SyncAsync(body, User);
    }
}
