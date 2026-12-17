using Aperture.Api.Auth;
using Aperture.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Aperture.Api.Controllers.Auth
{
    /// <summary>UC-01 / LF-R6 / LF-R7: user sign-in, password change, and token identity check.</summary>
    [ApiController]
    [Route("auth")]
    [Tags("Auth")]
    public sealed class AuthController : ControllerBase
    {
        private readonly AuthService _auth;

        public AuthController(AuthService auth) => _auth = auth;

        [HttpPost("login")]
        [AllowAnonymous]
        [EnableRateLimiting("auth")]
        public Task<IResult> Login([FromBody] LoginRequest request) =>
            _auth.LoginAsync(request);

        [HttpPost("change-password")]
        [Authorize]
        public Task<IResult> ChangePassword([FromBody] ChangePasswordRequest body) =>
            _auth.ChangePasswordAsync(body, User);

        [HttpGet("terms/current")]
        [Authorize]
        public Task<IResult> GetCurrentTerms(CancellationToken ct) =>
            _auth.GetCurrentTermsAsync(User, ct);

        [HttpPost("terms/accept")]
        [Authorize]
        public Task<IResult> AcceptTerms([FromBody] AcceptTermsRequest? body, CancellationToken ct) =>
            _auth.AcceptTermsAsync(body, User, HttpContext, ct);

        [HttpGet("me")]
        [Authorize]
        public IActionResult Me() => Ok(new
        {
            userId = User.GetUserId(),
            fullName = User.GetFullName(),
            role = User.GetRole(),
            companyId = User.GetCompanyId(),
            companyName = User.GetCompanyName(),
            plan = User.GetPlan(),
            branchId = User.GetBranchId()
        });
    }
}
