using Aperture.Api.Services;
using Aperture.Domain.Models.Messaging;
using Microsoft.AspNetCore.Mvc;

namespace Aperture.Api.Controllers.Tenant
{
    /// <summary>B1: store staff directory for starting conversations and @mentions.</summary>
    [Route("tenant/staff")]
    public sealed class StaffController : TenantControllerBase
    {
        private readonly MessagingService _messaging;

        public StaffController(MessagingService messaging) => _messaging = messaging;

        [HttpGet]
        public async Task<ActionResult<List<StaffPerson>>> List(CancellationToken ct) =>
            Ok(await _messaging.ListStaffAsync(User, ct));
    }
}
