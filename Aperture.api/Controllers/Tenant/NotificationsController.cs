using Aperture.Api.Services;
using Aperture.Domain.Models.Messaging;
using Microsoft.AspNetCore.Mvc;

namespace Aperture.Api.Controllers.Tenant
{
    /// <summary>B1: per-user notifications feed (15s pollable) and mark-read endpoint.</summary>
    [Route("tenant/notifications")]
    public sealed class NotificationsController : TenantControllerBase
    {
        private readonly MessagingService _messaging;

        public NotificationsController(MessagingService messaging) => _messaging = messaging;

        [HttpGet]
        public async Task<ActionResult<NotificationPage>> List(
            [FromQuery] int? after, [FromQuery] int? size, CancellationToken ct) =>
            Ok(await _messaging.ListNotificationsAsync(User, after, size, ct));

        [HttpPost("read")]
        public Task<IResult> MarkRead([FromBody] MarkNotificationsReadRequest body, CancellationToken ct) =>
            _messaging.MarkNotificationsReadAsync(User, body, ct);
    }
}
