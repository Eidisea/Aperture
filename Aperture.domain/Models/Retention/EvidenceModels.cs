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

    // ---------- Phase C: Reinforced 4-Pillar Promotion Grounds Dossier ----------

    /// <summary>Pillar 1: Behavioral & Risk Grounds (rule, conditions, and concrete anchor CRM records).</summary>
    public sealed record TriggerGroundsView(
        int? RuleId, string? RuleName, string? BusinessReason, short? Priority,
        IReadOnlyList<ActionEvidenceItem> Conditions,
        string? LastReceiptNo, DateTime? LastPurchaseDate, string? LastPurchasedItemsSummary,
        int? OpenComplaintId, decimal? RecentRatingAvg);

    /// <summary>Pillar 2: Offer & Merchandising Grounds (LTV tier, category match, template reason, and plain-English rationale).</summary>
    public sealed record OfferGroundsView(
        string? ValueBand, decimal? LifetimeValue, int PurchaseCount,
        string? LastCategory, string? CategoryMatch, string TemplateReason,
        int? TemplateId, string? TemplateName, string OfferRationaleSummary);

    /// <summary>Pillar 3: RA 10173 Compliance & Frequency Grounds frozen at preview/send time.</summary>
    public sealed record ComplianceGroundsView(
        DateTime CheckedAt, bool ConsentOptIn, DateTime? ConsentAt, string? ConsentSource,
        bool Unsubscribed, bool AddressValid, int CooldownDays, DateTime? LastPromoAt,
        bool CooldownPassed, int SentTodayBefore, int DailyCap, bool AllGatesPassed);

    /// <summary>Pillar 4: Closed-Loop Attribution Grounds (conversion receipt & amount, or holdout control assignment).</summary>
    public sealed record AttributionGroundsView(
        bool Converted, string? ConvertedReceiptNo, decimal? ConvertedAmount, DateTime? ConvertedAt,
        int? DaysToConvert, int? WindowDays, bool HeldOutAsControl);

    /// <summary>Unified 4-Pillar Promotion Grounds Dossier attached additively to email preview and send evidence.</summary>
    public sealed record PromotionGroundsDossier(
        TriggerGroundsView TriggerGrounds,
        OfferGroundsView OfferGrounds,
        ComplianceGroundsView? ComplianceGrounds,
        AttributionGroundsView? AttributionGrounds);

    /// <summary>GET tenant/email/sends/{id}/evidence. Eligibility and Offer are null for sends made before final round P7.</summary>
    public sealed record SendEvidenceView(int SendId, int ActionId, int CustomerId, string CustomerName, DateTime SentAt, bool TestMode, string Status,
        SendEligibilityView? Eligibility, SendOfferView? Offer, SendConversionView Conversion, ActionEvidenceView? Action,
        PromotionGroundsDossier? Dossier = null);
}
