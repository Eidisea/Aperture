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
    public sealed record OfferPreview(int CustomerId, string CustomerName, string To, string Subject, string Body);
    public sealed record SendResult(int CustomerId, string CustomerName, int ActionId, int SendId, string Status, string To, string? Error);
    public sealed record SendView(int SendId, int ActionId, int CustomerId, string ToAddress, string IntendedAddress, string Subject,
        string Body, string Status, string? Error, string? GmailMessageId, bool TestMode, DateTime SentAt, string SentByName, short Attempts);
    public sealed record EmailTemplateDto(int TemplateId, string Name, string Subject, string Body, short SortOrder, bool IsActive);
}
