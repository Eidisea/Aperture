using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Aperture.Api.Controllers
{
    /// <summary>Health check for client offline detection (Revisions R1). Anonymous, no data.</summary>
    [ApiController]
    public sealed class PingController : ControllerBase
    {
        [HttpGet("ping")]
        [AllowAnonymous]
        public IActionResult Ping() => Ok(new { ok = true });
    }
}
