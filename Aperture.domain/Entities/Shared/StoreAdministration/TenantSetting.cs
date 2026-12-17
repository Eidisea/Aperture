namespace Aperture.Domain.Entities
{
    /// <summary>
    /// The store's own thresholds (plan 5.12, Store settings). Exactly one row (SettingsId = 1) per tenant.
    /// </summary>
    public class TenantSetting
    {
        public const int SingleRowId = 1;

        public int SettingsId { get; set; } = SingleRowId;

        /// <summary>An inquiry still Open after this many days joins Follow-ups (default 3, Lab 1).</summary>
        public int InquiryFollowUpDays { get; set; } = 3;

        /// <summary>At or below this quantity an item shows Low stock (default 2).</summary>
        public int LowStockThreshold { get; set; } = 2;

        /// <summary>A complaint still open after this many days is Overdue (default 7; editable from Lab 2).</summary>
        public int ComplaintTimeLimitDays { get; set; } = 7;

        // ---------- At-risk rules (Lab 2, Phase 11): every limit the risk view uses is one of these ----------

        /// <summary>With this many receipts or more, the customer's own average gap is their cycle.</summary>
        public int MinPurchasesForPersonalCycle { get; set; } = 3;

        /// <summary>The cycle when there is neither a personal nor a category gap.</summary>
        public int DefaultCycleDays { get; set; } = 365;

        /// <summary>The expected cycle is never shorter than this.</summary>
        public int MinCycleDays { get; set; } = 30;

        /// <summary>Overdue after this many cycles without a purchase.</summary>
        public decimal RecencyMultiplier { get; set; } = 1.5m;

        /// <summary>Lost after this many cycles without a purchase.</summary>
        public decimal LostMultiplier { get; set; } = 3.0m;

        /// <summary>Any interaction (or retention action) in this many days keeps a customer off the Overdue rule.</summary>
        public int EngagementWindowDays { get; set; } = 60;

        /// <summary>How many of the latest ratings are averaged.</summary>
        public int RatingWindow { get; set; } = 3;

        /// <summary>At risk when that average is below this.</summary>
        public decimal LowRatingThreshold { get; set; } = 2.5m;

        /// <summary>A first sale within this many days makes the customer New.</summary>
        public int NewCustomerDays { get; set; } = 30;

        // ---------- Retention emails (phase 8, D7) ----------

        /// <summary>No second offer to the same customer within this many days (7 to 365).</summary>
        public int PromoCooldownDays { get; set; } = 30;

        /// <summary>At most this many offers a day (1 to 400; Gmail allows about 500 a day for a personal account).</summary>
        public int PromoDailyCap { get; set; } = 100;
        /// <summary>Final round P7: a purchase within this many days after a promotional email counts as its conversion (1 to 180).</summary>
        public int PromoConversionWindowDays { get; set; } = 30;

        /// <summary>Final round P7 (D3=A): optional percentage (0 to 50, default 0 = off) of eligible recipients held out as control to measure incremental lift.</summary>
        public byte PromoHoldoutPercent { get; set; } = 0;

        /// <summary>Phase D: master kill-switch for scheduled autonomous/auto-queue retention engine.</summary>
        public bool AutoRetentionEnabled { get; set; } = false;

        /// <summary>Phase D: store-local hour (0..23, UTC+08:00, default 8 = 08:00 AM) when daily autonomous retention runs.</summary>
        public byte AutoRetentionRunHour { get; set; } = 8;
    }
}
