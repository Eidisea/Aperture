namespace Aperture.Domain.Models.Email
{
    public sealed record EmailStatus(bool SetUp, string Connection, DateTime? ConnectedAt, string? ConnectedByName, string? LastError,
        bool TestMode, bool CanSend, int SentToday, int DailyCap, int CooldownDays);
    public sealed record ConnectStart(string? RedirectUri, string? CodeChallenge, string? State);
    public sealed record ConnectFinish(string? Code, string? CodeVerifier, string? RedirectUri);
    public sealed record TemplateSave(string? Name, string? Subject, string? Body, short SortOrder, bool IsActive);
    public sealed record PromoSettingsSave(int? PromoCooldownDays, int? PromoDailyCap);
    public sealed record Recipient(int CustomerId, string CustomerName, string? EmailAddress, bool CanEmail, string? Reason);
    public sealed record OfferRequest(int? TemplateId, List<int>? CustomerIds, string? VoucherCode, DateTime? ValidUntil,
        string? InsightSource, string? Justification, string? AssignedToUserId, DateTime? DueDate);
    public sealed record OfferPreview(int CustomerId, string CustomerName, string To, string Subject, string Body, string? Html = null);
    public sealed record SendResult(int CustomerId, string CustomerName, int ActionId, int SendId, string Status, string To, string? Error);
    public sealed record SendView(int SendId, int ActionId, int CustomerId, string ToAddress, string IntendedAddress, string Subject,
        string Body, string Status, string? Error, string? GmailMessageId, bool TestMode, DateTime SentAt, string SentByName, short Attempts);
    public sealed record EmailTemplateDto(int TemplateId, string Name, string Subject, string Body, short SortOrder, bool IsActive);

    public sealed record EmailStatusData(string ConnectionStatus, DateTime? ConnectedAt, string? ConnectedByName,
        string? LastError, int SentToday, int DailyCap, int CooldownDays, string? CallerEmail);

    public sealed record PromoSettingsResponse(int PromoCooldownDays, int PromoDailyCap);

    public sealed record EmailEligibility(int CustomerId, string CustomerName, string? Email, bool IsActive, bool OptIn,
        DateTime? OptOutAt, Guid? UnsubscribeToken, string? Segment, string? Reasons, bool HasPending,
        DateTime? LastSent, string? LastCategory, int? MatchedRuleId = null);

    public sealed record EmailPreviewData(EmailTemplateDto Template, string? CallerEmail, List<EmailEligibility> Rows, EmailBlockSet? BlockSet = null);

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
