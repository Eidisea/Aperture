using Aperture.Api.Auth;
using Aperture.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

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
        public Task<IResult> Login([FromBody] LoginRequest request) =>
            _auth.LoginAsync(request);

        [HttpPost("change-password")]
        [Authorize]
        public Task<IResult> ChangePassword([FromBody] ChangePasswordRequest body) =>
            _auth.ChangePasswordAsync(body, User);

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
