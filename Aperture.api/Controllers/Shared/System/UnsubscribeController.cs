using Aperture.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Aperture.Api.Controllers
{
    /// <summary>Public promo-email opt-out page (UC-07 / RET-04, RFC 8058).</summary>
    [ApiController]
    public sealed class UnsubscribeController : ControllerBase
    {
        private readonly EmailService _email;

        public UnsubscribeController(EmailService email) => _email = email;

        [HttpGet("unsubscribe")]
        [AllowAnonymous]
        [EnableRateLimiting("unsubscribe")]
        public async Task<IActionResult> UnsubscribeGet([FromQuery] string? t) =>
            Content(await _email.UnsubscribeHtmlAsync(t), "text/html; charset=utf-8");

        [HttpPost("unsubscribe")]
        [AllowAnonymous]
        [EnableRateLimiting("unsubscribe")]
        [IgnoreAntiforgeryToken]
        public async Task<IActionResult> UnsubscribePost([FromQuery] string? t) =>
            Content(await _email.UnsubscribeHtmlAsync(t), "text/html; charset=utf-8");
    }
}
