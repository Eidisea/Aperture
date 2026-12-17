using Aperture.Api.Auth;
using Aperture.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Aperture.Api.Controllers.Tenant
{
    /// <summary>UC-11 / UC-07: store operational, risk-model, and promo thresholds.</summary>
    [Route("tenant/settings")]
    public sealed class SettingsController : TenantControllerBase
    {
        private readonly SettingsService _settings;

        public SettingsController(SettingsService settings) => _settings = settings;

        [HttpGet]
        public async Task<ActionResult<SettingsView>> Get() =>
            Ok(await _settings.GetViewAsync(User));

        [HttpPut]
        [Authorize(Policy = Policies.AdminClient)]
        public Task<IResult> Update([FromBody] SettingsSave body) =>
            _settings.UpdateAsync(body, User);
    }
}
