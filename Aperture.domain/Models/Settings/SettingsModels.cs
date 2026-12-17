namespace Aperture.Domain.Models.Settings
{
    /// <summary>Changes to the store's thresholds; a field left out (null) keeps its value.</summary>
    public sealed record SettingsSave(int? InquiryFollowUpDays, int? LowStockThreshold, int? ComplaintTimeLimitDays,
        int? MinPurchasesForPersonalCycle = null, int? DefaultCycleDays = null, int? MinCycleDays = null,
        decimal? RecencyMultiplier = null, decimal? LostMultiplier = null, int? EngagementWindowDays = null,
        int? RatingWindow = null, decimal? LowRatingThreshold = null, int? NewCustomerDays = null,
        bool? AutoRetentionEnabled = null, byte? AutoRetentionRunHour = null,
        int? PromoConversionWindowDays = null, byte? PromoHoldoutPercent = null);

    public sealed record SettingsView(int InquiryFollowUpDays, int LowStockThreshold, int ComplaintTimeLimitDays,
        int MinPurchasesForPersonalCycle, int DefaultCycleDays, int MinCycleDays, decimal RecencyMultiplier, decimal LostMultiplier,
        int EngagementWindowDays, int RatingWindow, decimal LowRatingThreshold, int NewCustomerDays,
        bool AutoRetentionEnabled = false, byte AutoRetentionRunHour = 8,
        int PromoConversionWindowDays = 30, byte PromoHoldoutPercent = 0);
}
