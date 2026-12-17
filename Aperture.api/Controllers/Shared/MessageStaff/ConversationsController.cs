using Aperture.Api.Services;
using Aperture.Domain.Models.Messaging;
using Microsoft.AspNetCore.Mvc;

namespace Aperture.Api.Controllers.Tenant
{
    /// <summary>B1: branch team and direct staff conversations, messages, mentions, and read markers.</summary>
    [Route("tenant/conversations")]
    public sealed class ConversationsController : TenantControllerBase
    {
        private readonly MessagingService _messaging;

        public ConversationsController(MessagingService messaging) => _messaging = messaging;

        [HttpGet]
        public async Task<ActionResult<List<ConversationView>>> List(CancellationToken ct) =>
            Ok(await _messaging.ListConversationsAsync(User, ct));

        [HttpPost("direct")]
        public Task<IResult> Direct([FromBody] DirectConversationRequest body, CancellationToken ct) =>
            _messaging.GetOrCreateDirectAsync(User, body, ct);

        [HttpGet("{id:int}/messages")]
        public Task<IResult> ListMessages(
            int id, [FromQuery] int? after, [FromQuery] int? before, [FromQuery] int? size, CancellationToken ct) =>
            _messaging.ListMessagesAsync(User, id, after, before, size, ct);

        [HttpPost("{id:int}/messages")]
        public Task<IResult> SendMessage(int id, [FromBody] SendMessageRequest body, CancellationToken ct) =>
            _messaging.SendMessageAsync(User, id, body, ct);

        [HttpPost("{id:int}/read")]
        public Task<IResult> MarkRead(int id, [FromBody] MarkConversationReadRequest body, CancellationToken ct) =>
            _messaging.MarkConversationReadAsync(User, id, body, ct);
    }
}
