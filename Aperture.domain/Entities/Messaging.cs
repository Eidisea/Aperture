namespace Aperture.Domain.Entities
{
    public static class ConversationKindCodes
    {
        public const byte BranchTeamId = 1;
        public const byte DirectId = 2;

        public const string BranchTeam = "Branch team";
        public const string Direct = "Direct";
    }

    public static class NotificationKindCodes
    {
        public const byte MentionId = 1;
        public const byte DirectMessageId = 2;
        public const byte BackInStockId = 3;
        public const byte ComplaintNearLimitId = 4;
        public const byte ComplaintPastLimitId = 5;
        public const byte RetentionActionDueId = 6;
        public const byte AssignedToYouId = 7;

        public const string Mention = "Mention";
        public const string DirectMessage = "Direct message";
        public const string BackInStock = "Back in stock";
        public const string ComplaintNearLimit = "Complaint near limit";
        public const string ComplaintPastLimit = "Complaint past limit";
        public const string RetentionActionDue = "Retention action due";
        public const string AssignedToYou = "Assigned to you";
    }

    public static class MessageLinkKinds
    {
        public const string Customer = "Customer";
        public const string Complaint = "Complaint";
        public const string Inquiry = "Inquiry";
        public const string Item = "Item";
        public const string Action = "Action";
        public const string Message = "Message";
    }

    public sealed class ConversationKind
    {
        public byte KindId { get; set; }
        public string Name { get; set; } = string.Empty;
    }

    public sealed class Conversation
    {
        public int ConversationId { get; set; }
        public byte KindId { get; set; }
        public int? BranchId { get; set; }
        public DateTime CreatedAt { get; set; }

        public ConversationKind? Kind { get; set; }
        public Branch? Branch { get; set; }
        public ICollection<ConversationMember> Members { get; set; } = new List<ConversationMember>();
        public ICollection<StaffMessage> Messages { get; set; } = new List<StaffMessage>();
    }

    public sealed class ConversationMember
    {
        public int ConversationId { get; set; }
        public string UserId { get; set; } = string.Empty;
        public int? LastReadMessageId { get; set; }
        public DateTime JoinedAt { get; set; }

        public Conversation? Conversation { get; set; }
        public TenantUser? User { get; set; }
    }

    public sealed class StaffMessage
    {
        public int MessageId { get; set; }
        public int ConversationId { get; set; }
        public string SenderUserId { get; set; } = string.Empty;
        public string Body { get; set; } = string.Empty;
        public int? CustomerId { get; set; }
        public int? ComplaintId { get; set; }
        public int? InquiryId { get; set; }
        public int? ItemId { get; set; }
        public DateTime SentAt { get; set; }

        public Conversation? Conversation { get; set; }
        public TenantUser? Sender { get; set; }
        public Customer? Customer { get; set; }
        public Complaint? Complaint { get; set; }
        public Inquiry? Inquiry { get; set; }
        public Product? Item { get; set; }
        public ICollection<MessageMention> Mentions { get; set; } = new List<MessageMention>();
    }

    public sealed class MessageMention
    {
        public int MessageId { get; set; }
        public string UserId { get; set; } = string.Empty;

        public StaffMessage? Message { get; set; }
        public TenantUser? User { get; set; }
    }

    public sealed class NotificationKind
    {
        public byte KindId { get; set; }
        public string Name { get; set; } = string.Empty;
    }

    public sealed class Notification
    {
        public int NotificationId { get; set; }
        public string UserId { get; set; } = string.Empty;
        public byte KindId { get; set; }
        public string Title { get; set; } = string.Empty;
        public int? MessageId { get; set; }
        public int? CustomerId { get; set; }
        public int? ComplaintId { get; set; }
        public int? InquiryId { get; set; }
        public int? ItemId { get; set; }
        public int? ActionId { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? ReadAt { get; set; }
        public DateTime? NoticeDay { get; set; }

        public TenantUser? User { get; set; }
        public NotificationKind? Kind { get; set; }
        public StaffMessage? Message { get; set; }
        public Customer? Customer { get; set; }
        public Complaint? Complaint { get; set; }
        public Inquiry? Inquiry { get; set; }
        public Product? Item { get; set; }
        public RetentionAction? Action { get; set; }
    }
}
