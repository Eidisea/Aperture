using System.Security.Claims;
using Aperture.Api.Auth;
using Aperture.Domain.Models.Messaging;
using static Aperture.Api.Services.TenantApi;

namespace Aperture.Api.Services
{
    /// <summary>B1 staff messaging and notifications: validation & actor scoping here; persistence in IMessagingRepository.</summary>
    public sealed class MessagingService
    {
        public const int MaxBodyLength = 2000;

        private readonly IMessagingRepository _repo;

        public MessagingService(IMessagingRepository repo) => _repo = repo;

        public Task<List<StaffPerson>> ListStaffAsync(ClaimsPrincipal u, CancellationToken ct = default) =>
            _repo.ListStaffAsync(u.RequireCompanyId(), u.Actor().UserId, ct);

        public Task<List<ConversationView>> ListConversationsAsync(ClaimsPrincipal u, CancellationToken ct = default) =>
            _repo.ListConversationsAsync(u.RequireCompanyId(), u.Actor(), ct);

        public async Task<IResult> GetOrCreateDirectAsync(ClaimsPrincipal u, DirectConversationRequest body, CancellationToken ct = default)
        {
            var otherUserId = Clean(body.UserId);
            if (otherUserId == null) return FieldError("userId", "Pick who you want to message.");
            var res = await _repo.GetOrCreateDirectAsync(u.RequireCompanyId(), u.Actor(), otherUserId, ct);
            return res.IsError ? ToErrorResult(res.Error!) : Results.Ok(res.Value);
        }

        public async Task<IResult> ListMessagesAsync(
            ClaimsPrincipal u, int conversationId, int? after, int? before, int? size, CancellationToken ct = default)
        {
            if (conversationId <= 0) return NotFound("The conversation");
            var res = await _repo.ListMessagesAsync(u.RequireCompanyId(), u.Actor(), conversationId, after, before, size ?? 50, ct);
            return res.IsError ? ToErrorResult(res.Error!) : Results.Ok(res.Value);
        }

        public async Task<IResult> SendMessageAsync(
            ClaimsPrincipal u, int conversationId, SendMessageRequest body, CancellationToken ct = default)
        {
            if (conversationId <= 0) return NotFound("The conversation");
            var text = Clean(body.Body);
            if (text == null) return FieldError("body", "Write a message first.");
            if (text.Length > MaxBodyLength) return FieldError("body", $"Keep the message under {MaxBodyLength:N0} characters.");

            if (body.Link != null)
            {
                if (string.IsNullOrWhiteSpace(body.Link.Kind) || body.Link.Id <= 0)
                    return FieldError("link", "Pick a valid record to link.");
            }

            var res = await _repo.SendMessageAsync(u.RequireCompanyId(), u.Actor(), conversationId, text, body.Link, body.Mentions, ct);
            return res.IsError ? ToErrorResult(res.Error!) : Results.Ok(res.Value);
        }

        public async Task<IResult> MarkConversationReadAsync(
            ClaimsPrincipal u, int conversationId, MarkConversationReadRequest body, CancellationToken ct = default)
        {
            if (conversationId <= 0) return NotFound("The conversation");
            if (body.MessageId <= 0) return FieldError("messageId", "Enter a valid message id.");
            var err = await _repo.MarkConversationReadAsync(u.RequireCompanyId(), u.Actor(), conversationId, body.MessageId, ct);
            return err != null ? ToErrorResult(err) : Results.NoContent();
        }

        public Task<NotificationPage> ListNotificationsAsync(
            ClaimsPrincipal u, int? after, int? size, CancellationToken ct = default) =>
            _repo.ListNotificationsAsync(u.RequireCompanyId(), u.Actor(), after, size ?? 30, ct);

        public async Task<IResult> MarkNotificationsReadAsync(
            ClaimsPrincipal u, MarkNotificationsReadRequest body, CancellationToken ct = default)
        {
            var all = body.All == true;
            if (!all && (body.Ids == null || body.Ids.Length == 0))
                return Results.NoContent();
            await _repo.MarkNotificationsReadAsync(u.RequireCompanyId(), u.Actor(), body.Ids, all, ct);
            return Results.NoContent();
        }
    }
}
