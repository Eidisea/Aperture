using Aperture.Domain.Models.Common;
using Aperture.Domain.Models.Messaging;

namespace Aperture.Domain.Interfaces
{
    public interface IMessagingRepository
    {
        Task<List<StaffPerson>> ListStaffAsync(int companyId, string currentUserId, CancellationToken ct = default);

        Task<List<ConversationView>> ListConversationsAsync(int companyId, Actor actor, CancellationToken ct = default);

        Task<RepoResult<ConversationView>> GetOrCreateDirectAsync(int companyId, Actor actor, string otherUserId, CancellationToken ct = default);

        Task<RepoResult<Paged<StaffMessageView>>> ListMessagesAsync(
            int companyId, Actor actor, int conversationId, int? after, int? before, int size, CancellationToken ct = default);

        Task<RepoResult<StaffMessageView>> SendMessageAsync(
            int companyId, Actor actor, int conversationId, string body, MessageLinkInput? link, string[]? mentions, CancellationToken ct = default);

        Task<RepoError?> MarkConversationReadAsync(
            int companyId, Actor actor, int conversationId, int messageId, CancellationToken ct = default);

        Task<NotificationPage> ListNotificationsAsync(
            int companyId, Actor actor, int? after, int size, CancellationToken ct = default);

        Task MarkNotificationsReadAsync(
            int companyId, Actor actor, int[]? ids, bool all, CancellationToken ct = default);

        Task<int> GenerateDueNoticesForAllActiveTenantsAsync(CancellationToken ct = default);
    }
}
