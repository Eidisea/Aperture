using System;
using System.Collections.Generic;
using Aperture_CRM.Models.AdminClient.StoreAdministration;
using Aperture_CRM.Models.Shared.Auth;
using Aperture_CRM.Models.Shared.Common;
using Aperture_CRM.Models.Shared.MessageStaff;
using Aperture_CRM.Models.Shared.ReportsAndAnalytics;
using Aperture_CRM.Models.SuperAdmin.PlatformAdministration;

namespace Aperture_CRM.Models.Manager.ReportsAndAnalytics
{
    // Phase 8 (D7): retention offers by email. The shapes of tenant/email/* (EmailEndpoints in the API).

    public sealed class EmailStatus
    {
        public bool SetUp { get; set; }
        /// <summary>Not connected, Connected or Expired.</summary>
        public string Connection { get; set; }
        public DateTime? ConnectedAt { get; set; }
        public string ConnectedByName { get; set; }
        public string LastError { get; set; }
        public bool TestMode { get; set; }
        public bool CanSend { get; set; }
        public int SentToday { get; set; }
        public int DailyCap { get; set; }
        public int CooldownDays { get; set; }
    }

    public sealed class EmailTemplate
    {
        public int TemplateId { get; set; }
        public string Name { get; set; }
        public string Subject { get; set; }
        public string Body { get; set; }
        public short SortOrder { get; set; }
        public bool IsActive { get; set; } = true;
        public override string ToString() => Name;
    }

    public sealed class EmailRecipient
    {
        public int CustomerId { get; set; }
        public string CustomerName { get; set; }
        public string EmailAddress { get; set; }
        public bool CanEmail { get; set; }
        public string Reason { get; set; }
    }

    public sealed class EmailOfferRequest
    {
        public int? TemplateId { get; set; }
        public List<int> CustomerIds { get; set; } = new List<int>();
        public string VoucherCode { get; set; }
        public DateTime? ValidUntil { get; set; }
        public string InsightSource { get; set; }
        public string Justification { get; set; }
        public string AssignedToUserId { get; set; }
        public DateTime? DueDate { get; set; }
    }

    public sealed class EmailPreview
    {
        public int CustomerId { get; set; }
        public string CustomerName { get; set; }
        public string To { get; set; }
        public string Subject { get; set; }
        public string Body { get; set; }
        /// <summary>U8 / B2: the HTML email for a template built from blocks; null for a plain-text template.</summary>
        public string Html { get; set; }
        public PreviewEvidenceView Evidence { get; set; }
        public PromotionGroundsDossierView Dossier { get; set; }
        public override string ToString() => CustomerName;
    }

    public sealed class PreviewEvidenceView
    {
        public string Segment { get; set; }
        public string Reasons { get; set; }
        public int? RuleId { get; set; }
        public string RuleName { get; set; }
        public string RuleBusinessReason { get; set; }
        public string TemplateReason { get; set; }
        public string LastCategory { get; set; }
        public string CategoryMatch { get; set; }
        public bool CanEmail { get; set; }
        public string NotEligibleReason { get; set; }
    }

    public sealed class EmailTemplateCategoryLink
    {
        public int CategoryId { get; set; }
        public string CategoryName { get; set; }
        public string CategoryKind { get; set; }
    }

    // ---------------- U8: templates built from blocks (backend step B2) ----------------

    /// <summary>One block of a template: Header image, Heading, Text, Image, Button or Divider.</summary>
    public sealed class EmailBlock
    {
        public int? BlockId { get; set; }
        public string Type { get; set; }
        public short SortOrder { get; set; }
        public string Text { get; set; }
        public int? ImageId { get; set; }
        public string AltText { get; set; }
        public string LinkUrl { get; set; }
    }

    /// <summary>GET and PUT /tenant/email/templates/{id}/blocks.</summary>
    public sealed class EmailBlockSet
    {
        public string PreviewText { get; set; }
        public List<EmailBlock> Blocks { get; set; } = new List<EmailBlock>();
    }

    /// <summary>POST /tenant/email/images.</summary>
    public sealed class EmailImageInfo
    {
        public int ImageId { get; set; }
        public int Width { get; set; }
        public int Height { get; set; }
        public int SizeBytes { get; set; }
    }

    public sealed class EmailSendResult
    {
        public int CustomerId { get; set; }
        public string CustomerName { get; set; }
        public int ActionId { get; set; }
        public int SendId { get; set; }
        public string Status { get; set; }
        public string To { get; set; }
        public string Error { get; set; }
    }

    public sealed class EmailSendView
    {
        public int SendId { get; set; }
        public int ActionId { get; set; }
        public int CustomerId { get; set; }
        public string ToAddress { get; set; }
        public string IntendedAddress { get; set; }
        public string Subject { get; set; }
        public string Body { get; set; }
        public string Status { get; set; }
        public string Error { get; set; }
        public bool TestMode { get; set; }
        public DateTime SentAt { get; set; }
        public string SentByName { get; set; }
        public short Attempts { get; set; }
    }

    // ---------------- P7 + Phase C: 4-Pillar Promotion Grounds Dossier & Holdout Lift ----------------

    public sealed class ActionEvidenceItemView
    {
        public string EvidenceType { get; set; }
        public string Metric { get; set; }
        public string Operator { get; set; }
        public decimal? ObservedValue { get; set; }
        public decimal? Threshold { get; set; }
        public string ThresholdSetting { get; set; }
        public int? RuleId { get; set; }
        public string SourceTable { get; set; }
        public int? SourceId { get; set; }
        public string Summary { get; set; }
        public DateTime RecordedAt { get; set; }
    }

    public sealed class ActionEvidenceView
    {
        public int ActionId { get; set; }
        public int CustomerId { get; set; }
        public string CustomerName { get; set; }
        public DateTime CreatedAt { get; set; }
        public string InsightSource { get; set; }
        public int? RuleId { get; set; }
        public string RuleName { get; set; }
        public string RuleBusinessReason { get; set; }
        public string RiskReasons { get; set; }
        public List<string> ReasonCodes { get; set; } = new List<string>();
        public List<ActionEvidenceItemView> Items { get; set; } = new List<ActionEvidenceItemView>();
    }

    public sealed class SendEligibilityView
    {
        public DateTime CheckedAt { get; set; }
        public bool ConsentOptIn { get; set; }
        public DateTime? ConsentAt { get; set; }
        public string ConsentSource { get; set; }
        public bool Unsubscribed { get; set; }
        public bool AddressValid { get; set; }
        public int CooldownDays { get; set; }
        public DateTime? LastPromoAt { get; set; }
        public bool CooldownPassed { get; set; }
        public int SentTodayBefore { get; set; }
        public int DailyCap { get; set; }
        public string Segment { get; set; }
    }

    public sealed class SendOfferView
    {
        public int TemplateId { get; set; }
        public string TemplateName { get; set; }
        public string TemplateReason { get; set; }
        public int? RuleId { get; set; }
        public string RuleName { get; set; }
        public string LastCategory { get; set; }
        public string CategoryMatch { get; set; }
        public string ValueBand { get; set; }
        public decimal? LifetimeValue { get; set; }
    }

    public sealed class SendConversionView
    {
        public bool Converted { get; set; }
        public string ReceiptNo { get; set; }
        public DateTime? ConvertedAt { get; set; }
        public int? WindowDays { get; set; }
    }

    public sealed class TriggerGroundsView
    {
        public int? RuleId { get; set; }
        public string RuleName { get; set; }
        public string BusinessReason { get; set; }
        public short? Priority { get; set; }
        public List<ActionEvidenceItemView> Conditions { get; set; } = new List<ActionEvidenceItemView>();
        public string LastReceiptNo { get; set; }
        public DateTime? LastPurchaseDate { get; set; }
        public string LastPurchasedItemsSummary { get; set; }
        public int? OpenComplaintId { get; set; }
        public decimal? RecentRatingAvg { get; set; }
    }

    public sealed class OfferGroundsView
    {
        public string ValueBand { get; set; }
        public decimal? LifetimeValue { get; set; }
        public int PurchaseCount { get; set; }
        public string LastCategory { get; set; }
        public string CategoryMatch { get; set; }
        public string TemplateReason { get; set; }
        public int? TemplateId { get; set; }
        public string TemplateName { get; set; }
        public string OfferRationaleSummary { get; set; }
    }

    public sealed class ComplianceGroundsView
    {
        public DateTime CheckedAt { get; set; }
        public bool ConsentOptIn { get; set; }
        public DateTime? ConsentAt { get; set; }
        public string ConsentSource { get; set; }
        public bool Unsubscribed { get; set; }
        public bool AddressValid { get; set; }
        public int CooldownDays { get; set; }
        public DateTime? LastPromoAt { get; set; }
        public bool CooldownPassed { get; set; }
        public int SentTodayBefore { get; set; }
        public int DailyCap { get; set; }
        public bool AllGatesPassed { get; set; }
    }

    public sealed class AttributionGroundsView
    {
        public bool Converted { get; set; }
        public string ConvertedReceiptNo { get; set; }
        public decimal? ConvertedAmount { get; set; }
        public DateTime? ConvertedAt { get; set; }
        public int? DaysToConvert { get; set; }
        public int? WindowDays { get; set; }
        public bool HeldOutAsControl { get; set; }
    }

    public sealed class PromotionGroundsDossierView
    {
        public TriggerGroundsView TriggerGrounds { get; set; }
        public OfferGroundsView OfferGrounds { get; set; }
        public ComplianceGroundsView ComplianceGrounds { get; set; }
        public AttributionGroundsView AttributionGrounds { get; set; }
    }

    public sealed class SendEvidenceView
    {
        public int SendId { get; set; }
        public int ActionId { get; set; }
        public int CustomerId { get; set; }
        public string CustomerName { get; set; }
        public DateTime SentAt { get; set; }
        public bool TestMode { get; set; }
        public string Status { get; set; }
        public SendEligibilityView Eligibility { get; set; }
        public SendOfferView Offer { get; set; }
        public SendConversionView Conversion { get; set; }
        public ActionEvidenceView Action { get; set; }
        public PromotionGroundsDossierView Dossier { get; set; }
    }

    public sealed class PromotionHoldoutRowView
    {
        public int HoldoutId { get; set; }
        public int CustomerId { get; set; }
        public string CustomerName { get; set; }
        public int TemplateId { get; set; }
        public string TemplateName { get; set; }
        public int? RuleId { get; set; }
        public DateTime HeldOutAt { get; set; }
        public string Segment { get; set; }
        public decimal? LifetimeValue { get; set; }
        public short ConversionWindowDays { get; set; }
        public int? ConvertedReceiptId { get; set; }
        public DateTime? ConvertedAt { get; set; }
    }

    public sealed class PromotionHoldoutSummaryView
    {
        public byte HoldoutPercent { get; set; }
        public int ConversionWindowDays { get; set; }
        public int SentCount { get; set; }
        public int SentConverted { get; set; }
        public decimal? SentConversionRatePct { get; set; }
        public int HoldoutCount { get; set; }
        public int HoldoutConverted { get; set; }
        public decimal? HoldoutConversionRatePct { get; set; }
        public decimal? IncrementalLiftPts { get; set; }
        public List<PromotionHoldoutRowView> Items { get; set; } = new List<PromotionHoldoutRowView>();
    }
}
