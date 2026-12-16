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
        /// <summary>B2: optional inbox preview snippet (up to 150 chars) for block-based templates.</summary>
        public string? PreviewText { get; set; }
        public short SortOrder { get; set; }
        public bool IsActive { get; set; } = true;

        public ICollection<EmailTemplateBlock> Blocks { get; set; } = new List<EmailTemplateBlock>();

        public static readonly string[] Placeholders = { "{FirstName}", "{StoreName}", "{LastCategory}", "{VoucherCode}", "{ValidUntil}" };
    }

    public static class EmailBlockTypeCodes
    {
        public const byte HeaderImageId = 1;
        public const byte HeadingId = 2;
        public const byte TextId = 3;
        public const byte ImageId = 4;
        public const byte ButtonId = 5;
        public const byte DividerId = 6;

        public const string HeaderImage = "Header image";
        public const string Heading = "Heading";
        public const string Text = "Text";
        public const string Image = "Image";
        public const string Button = "Button";
        public const string Divider = "Divider";

        public static byte? IdOf(string? name) => name?.Trim() switch
        {
            HeaderImage => HeaderImageId,
            Heading => HeadingId,
            Text => TextId,
            Image => ImageId,
            Button => ButtonId,
            Divider => DividerId,
            _ => null
        };
    }

    public sealed class EmailBlockType
    {
        public byte BlockTypeId { get; set; }
        public string Name { get; set; } = string.Empty;
    }

    public sealed class EmailImage
    {
        public int ImageId { get; set; }
        public string FileName { get; set; } = string.Empty;
        public string ContentType { get; set; } = string.Empty;
        public int Width { get; set; }
        public int Height { get; set; }
        public int SizeBytes { get; set; }
        public byte[] Bytes { get; set; } = Array.Empty<byte>();
        public DateTime UploadedAt { get; set; }
        public string UploadedByUserId { get; set; } = string.Empty;

        public TenantUser? UploadedByUser { get; set; }
    }

    public sealed class EmailTemplateBlock
    {
        public int BlockId { get; set; }
        public int TemplateId { get; set; }
        public byte BlockTypeId { get; set; }
        public short SortOrder { get; set; }
        public string? Text { get; set; }
        public int? ImageId { get; set; }
        public string? AltText { get; set; }
        public string? LinkUrl { get; set; }

        public EmailTemplate? Template { get; set; }
        public EmailBlockType? BlockType { get; set; }
        public EmailImage? Image { get; set; }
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
        public short Attempts { get; set; } = 1;
        /// <summary>Final round P7: the customer's first receipt within the conversion window after this email (null = not converted yet).</summary>
        public int? ConvertedReceiptId { get; set; }
        public DateTime? ConvertedAt { get; set; }
        /// <summary>The window in days that applied when the conversion was stamped (TenantSettings.PromoConversionWindowDays then).</summary>
        public short? ConversionWindowDays { get; set; }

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
