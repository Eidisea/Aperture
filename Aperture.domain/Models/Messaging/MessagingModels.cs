namespace Aperture.Domain.Models.Messaging
{
    public sealed record StaffPerson(string UserId, string FullName, string Role, string BranchName);

    public sealed record ConversationView(
        int ConversationId,
        string Kind,
        string Title,
        int? BranchId,
        string? OtherUserId,
        string? LastMessage,
        DateTime? LastSentAt,
        int Unread);

    public sealed record RecordLink(string Kind, int Id, string Label);

    public sealed record StaffMessageView(
        int MessageId,
        string SenderUserId,
        string SenderName,
        string Body,
        DateTime SentAt,
        RecordLink? Link);

    public sealed record NotificationView(
        int NotificationId,
        string Kind,
        string Title,
        DateTime CreatedAt,
        bool Read,
        RecordLink? Link);

    public sealed record NotificationPage(List<NotificationView> Items, int Total, int Unread);

    public sealed record DirectConversationRequest(string? UserId);

    public sealed record MessageLinkInput(string? Kind, int Id);

    public sealed record SendMessageRequest(string? Body, MessageLinkInput? Link, string[]? Mentions);

    public sealed record MarkConversationReadRequest(int MessageId);

    public sealed record MarkNotificationsReadRequest(int[]? Ids, bool? All);
}
