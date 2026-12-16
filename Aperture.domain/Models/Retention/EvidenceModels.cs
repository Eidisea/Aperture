namespace Aperture.Domain.Models.Retention
{
    /// <summary>Final round P7 (notes 6 and 7): one frozen fact behind a retention action.</summary>
    public sealed record ActionEvidenceItem(string EvidenceType, string Metric, string? Operator, decimal? ObservedValue, decimal? Threshold,
        string? ThresholdSetting, int? RuleId, string? SourceTable, int? SourceId, string Summary, DateTime RecordedAt);

    /// <summary>GET tenant/retention/actions/{id}/evidence: why this customer, as recorded when the action was created.</summary>
    public sealed record ActionEvidenceView(int ActionId, int CustomerId, string CustomerName, DateTime CreatedAt, string InsightSource,
        int? RuleId, string? RuleName, string? RuleBusinessReason, string? RiskReasons, IReadOnlyList<string> ReasonCodes,
        IReadOnlyList<ActionEvidenceItem> Items);

    /// <summary>The eligibility checks of one promotional email, as they stood at send time.</summary>
    public sealed record SendEligibilityView(DateTime CheckedAt, bool ConsentOptIn, DateTime? ConsentAt, string? ConsentSource, bool Unsubscribed,
        bool AddressValid, int CooldownDays, DateTime? LastPromoAt, bool CooldownPassed, int SentTodayBefore, int DailyCap, string Segment);

    /// <summary>Why this template was the offer: the rule's default, a category match or the staff member's choice.</summary>
    public sealed record SendOfferView(int TemplateId, string? TemplateName, string TemplateReason, int? RuleId, string? RuleName,
        string? LastCategory, string? CategoryMatch, string? ValueBand, decimal? LifetimeValue);

    /// <summary>The purchase that counted as this email's conversion (last touch within the window), if any.</summary>
    public sealed record SendConversionView(bool Converted, string? ReceiptNo, DateTime? ConvertedAt, int? WindowDays);

    /// <summary>GET tenant/email/sends/{id}/evidence. Eligibility and Offer are null for sends made before final round P7.</summary>
    public sealed record SendEvidenceView(int SendId, int ActionId, int CustomerId, string CustomerName, DateTime SentAt, bool TestMode, string Status,
        SendEligibilityView? Eligibility, SendOfferView? Offer, SendConversionView Conversion, ActionEvidenceView? Action);
}
