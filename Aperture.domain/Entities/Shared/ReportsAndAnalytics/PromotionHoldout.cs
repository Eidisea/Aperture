using Aperture.Domain.Entities;
using Aperture.Domain.Entities.AdminClient.StoreAdministration;

namespace Aperture.Domain.Entities.Shared.ReportsAndAnalytics
{
    /// <summary>
    /// Final round P7 (Decision D3=A): eligible at-risk/lost customer intentionally held out of a promotional email send
    /// as a control group so the store can measure true incremental lift (emailed conversion rate minus holdout conversion rate).
    /// </summary>
    public sealed class PromotionHoldout
    {
        public int HoldoutId { get; set; }
        public int CustomerId { get; set; }
        public int TemplateId { get; set; }
        public int? RuleId { get; set; }
        public DateTime HeldOutAt { get; set; }
        public string HeldOutByUserId { get; set; } = string.Empty;
        public string Segment { get; set; } = string.Empty;
        public decimal? LifetimeValue { get; set; }
        public short ConversionWindowDays { get; set; } = 30;
        public int? ConvertedReceiptId { get; set; }
        public DateTime? ConvertedAt { get; set; }

        public Customer? Customer { get; set; }
        public EmailTemplate? Template { get; set; }
        public RetentionRule? Rule { get; set; }
        public TenantUser? HeldOutByUser { get; set; }
        public Receipt? ConvertedReceipt { get; set; }
    }
}
