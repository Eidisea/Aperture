namespace Aperture.Domain.Entities
{
    /// <summary>A promo email the store can send to an at-risk customer (phase 8, D7; a store list in Store settings).</summary>
    public class EmailTemplate
    {
        public int TemplateId { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Subject { get; set; } = string.Empty;
        /// <summary>Plain text with {FirstName}, {StoreName}, {LastCategory}, {VoucherCode} and {ValidUntil}.</summary>
        public string Body { get; set; } = string.Empty;
        public short SortOrder { get; set; }
        public bool IsActive { get; set; } = true;

        public static readonly string[] Placeholders = { "{FirstName}", "{StoreName}", "{LastCategory}", "{VoucherCode}", "{ValidUntil}" };
    }

    /// <summary>
    /// One email of one "Email offer" retention action (exactly one per action, so a retry updates this row and never sends a
    /// second email for the same action). ToAddress is where it went; in test mode that is an allow-listed address, never the
    /// customer's own.
    /// </summary>
    public class EmailSend
    {
        public int SendId { get; set; }
        public int ActionId { get; set; }
        public int CustomerId { get; set; }
        public string ToAddress { get; set; } = string.Empty;
        public string IntendedAddress { get; set; } = string.Empty;
        public string Subject { get; set; } = string.Empty;
        public string Body { get; set; } = string.Empty;
        public string? GmailMessageId { get; set; }
        public string Status { get; set; } = EmailSendStatus.Sending;
        public string? Error { get; set; }
        public bool TestMode { get; set; }
        public DateTime SentAt { get; set; }
        public string SentByUserId { get; set; } = string.Empty;
        public string SentByName { get; set; } = string.Empty;
        public short Attempts { get; set; } = 1;

        public RetentionAction? Action { get; set; }
        public TenantUser? SentByUser { get; set; }
    }

    public static class EmailSendStatus
    {
        public const string Sending = "Sending", Sent = "Sent", Failed = "Failed";
    }

    /// <summary>
    /// The store's Gmail connection (one row, ConnectionId = 1; no row = not connected). The refresh token is stored encrypted by
    /// SecretProtector and never leaves the API; the access token lives only in the API's memory.
    /// </summary>
    public class GmailConnection
    {
        public const int SingleRowId = 1;
        public int ConnectionId { get; set; } = SingleRowId;
        public string RefreshTokenEnc { get; set; } = string.Empty;
        public DateTime ConnectedAt { get; set; }
        public string? ConnectedByUserId { get; set; }
        public string ConnectedByName { get; set; } = string.Empty;
        public string Status { get; set; } = GmailStatus.Connected;
        public string? LastError { get; set; }
        public DateTime? LastErrorAt { get; set; }

        public TenantUser? ConnectedByUser { get; set; }
    }

    public static class GmailStatus
    {
        public const string Connected = "Connected", Expired = "Expired";
    }

    /// <summary>Fixed codes of retention action types the program itself relies on (found by code, never by display name).</summary>
    public static class ActionTypeCodes
    {
        public const string EmailOffer = "EMAIL_OFFER";
    }
}
