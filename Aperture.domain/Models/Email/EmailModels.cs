namespace Aperture.Domain.Models.Email
{
    public sealed record EmailStatus(bool SetUp, string Connection, DateTime? ConnectedAt, string? ConnectedByName, string? LastError,
        bool TestMode, bool CanSend, int SentToday, int DailyCap, int CooldownDays);
    public sealed record ConnectStart(string? RedirectUri, string? CodeChallenge, string? State);
    public sealed record ConnectFinish(string? Code, string? CodeVerifier, string? RedirectUri);
    public sealed record TemplateSave(string? Name, string? Subject, string? Body, short SortOrder, bool IsActive);
    public sealed record PromoSettingsSave(int? PromoCooldownDays, int? PromoDailyCap, int? PromoConversionWindowDays = null, byte? PromoHoldoutPercent = null);
    public sealed record Recipient(int CustomerId, string CustomerName, string? EmailAddress, bool CanEmail, string? Reason);
    public sealed record OfferRequest(int? TemplateId, List<int>? CustomerIds, string? VoucherCode, DateTime? ValidUntil,
        string? InsightSource, string? Justification, string? AssignedToUserId, DateTime? DueDate);
    public sealed record OfferPreview(int CustomerId, string CustomerName, string To, string Subject, string Body, string? Html = null,
        PreviewEvidence? Evidence = null, Aperture.Domain.Models.Retention.PromotionGroundsDossier? Dossier = null);

    /// <summary>
    /// Final round P7 (notes 6 and 7): what the send will record as its reason, shown before sending. Why this customer
    /// (segment, the rule and its business reason, the reasons) and why this offer (rule default, category match or staff choice).
    /// </summary>
    public sealed record PreviewEvidence(string? Segment, string? Reasons, int? RuleId, string? RuleName, string? RuleBusinessReason,
        string TemplateReason, string? LastCategory, string? CategoryMatch, bool CanEmail, string? NotEligibleReason);

    /// <summary>A retention rule as the preview needs it.</summary>
    public sealed record PreviewRule(int RuleId, string Name, string BusinessReason, int? DefaultTemplateId);
    public sealed record SendResult(int CustomerId, string CustomerName, int ActionId, int SendId, string Status, string To, string? Error);
    public sealed record SendView(int SendId, int ActionId, int CustomerId, string ToAddress, string IntendedAddress, string Subject,
        string Body, string Status, string? Error, string? GmailMessageId, bool TestMode, DateTime SentAt, string SentByName, short Attempts);
    public sealed record EmailTemplateDto(int TemplateId, string Name, string Subject, string Body, short SortOrder, bool IsActive);

    public sealed record EmailStatusData(string ConnectionStatus, DateTime? ConnectedAt, string? ConnectedByName,
        string? LastError, int SentToday, int DailyCap, int CooldownDays, string? CallerEmail);

    public sealed record PromoSettingsResponse(int PromoCooldownDays, int PromoDailyCap, int PromoConversionWindowDays = 30, byte PromoHoldoutPercent = 0);

    /// <summary>Final round P7 (D3=A): one control-group customer held out of an email campaign to measure lift.</summary>
    public sealed record PromotionHoldoutRow(int HoldoutId, int CustomerId, string CustomerName, int TemplateId, string TemplateName,
        int? RuleId, DateTime HeldOutAt, string Segment, decimal? LifetimeValue, short ConversionWindowDays,
        int? ConvertedReceiptId, DateTime? ConvertedAt);

    /// <summary>Final round P7 (D3=A): promotion conversion vs holdout control lift summary.</summary>
    public sealed record PromotionHoldoutSummary(byte HoldoutPercent, int ConversionWindowDays,
        int SentCount, int SentConverted, decimal? SentConversionRatePct,
        int HoldoutCount, int HoldoutConverted, decimal? HoldoutConversionRatePct,
        decimal? IncrementalLiftPts, IReadOnlyList<PromotionHoldoutRow> Items);

    public sealed record EmailEligibility(int CustomerId, string CustomerName, string? Email, bool IsActive, bool OptIn,
        DateTime? OptOutAt, Guid? UnsubscribeToken, string? Segment, string? Reasons, bool HasPending,
        DateTime? LastSent, string? LastCategory, int? MatchedRuleId = null, DateTime? OptInAt = null, string? OptInSource = null);

    public sealed record EmailPreviewData(EmailTemplateDto Template, string? CallerEmail, List<EmailEligibility> Rows, EmailBlockSet? BlockSet = null,
        IReadOnlyList<PreviewRule>? Rules = null, IReadOnlyList<string>? TemplateCategories = null, int CooldownDays = 0);

    public sealed record QueuedEmailItem(int CustomerId, string CustomerName, int ActionId, int SendId, Guid? UnsubscribeToken,
        string ToAddress, string Subject, string Body, bool TestMode, string? Html = null, List<EmailImageBinary>? InlineImages = null);

    public sealed record EmailBlockDto(int? BlockId, string Type, short SortOrder, string? Text, int? ImageId, string? AltText, string? LinkUrl);

    public sealed record EmailBlockSet(string? PreviewText, List<EmailBlockDto> Blocks);

    public sealed record EmailImageInfo(int ImageId, int Width, int Height, int SizeBytes);

    public sealed record EmailImageBinary(int ImageId, string FileName, string ContentType, byte[] Bytes);

    public sealed record EmailTemplateCategoryLink(int CategoryId, string CategoryName, string CategoryKind);

    public sealed record TemplateCategoriesSave(List<int>? CategoryIds);

    public sealed record RetrySendContext(int SendId, int ActionId, int CustomerId, string IntendedAddress, string Subject,
        string? UnsubscribeTokenStr, Guid? UnsubscribeToken, string? CallerEmail);

    public sealed record SendBatchReserveInput(
        List<int> CustomerIds, int TemplateId, string InsightSource, string Justification,
        string AssignedToUserId, DateTime DueDate, string? VoucherCode, DateTime? ValidUntil,
        bool TestMode, Func<EmailEligibility, EmailTemplateDto, (string To, string Subject, string Body)> Composer,
        Func<EmailEligibility, int, Recipient> ToRecipient);
}
