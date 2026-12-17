using Aperture.Domain.Entities;
using Aperture.Domain.Interfaces;
using Aperture.Domain.Models.Common;
using Aperture.Domain.Models.Settings;
using Aperture.Infrastructure.Tenancy;
using Microsoft.EntityFrameworkCore;
using static Aperture.Infrastructure.Repositories.RepoHelpers;

namespace Aperture.Infrastructure.Repositories
{
    public sealed class SettingsRepository : ISettingsRepository
    {
        private readonly ITenantDbContextFactory _factory;

        public SettingsRepository(ITenantDbContextFactory factory) => _factory = factory;

        private static SettingsView View(TenantSetting s) => new(s.InquiryFollowUpDays, s.LowStockThreshold, s.ComplaintTimeLimitDays,
            s.MinPurchasesForPersonalCycle, s.DefaultCycleDays, s.MinCycleDays, s.RecencyMultiplier, s.LostMultiplier,
            s.EngagementWindowDays, s.RatingWindow, s.LowRatingThreshold, s.NewCustomerDays,
            s.AutoRetentionEnabled, s.AutoRetentionRunHour, s.PromoConversionWindowDays, s.PromoHoldoutPercent);

        private static RepoError? ValidateRisk(SettingsSave b, TenantSetting current)
        {
            foreach (var (name, v) in new[] { ("defaultCycleDays", b.DefaultCycleDays), ("minCycleDays", b.MinCycleDays),
                         ("engagementWindowDays", b.EngagementWindowDays), ("newCustomerDays", b.NewCustomerDays) })
                if (v is int d && (d < 1 || d > 3650)) return RepoErrors.Field(name, "Days: between 1 and 3,650.");
            foreach (var (name, v) in new[] { ("recencyMultiplier", b.RecencyMultiplier), ("lostMultiplier", b.LostMultiplier) })
                if (v is decimal m && (m < 1.0m || m > 10m)) return RepoErrors.Field(name, "A multiplier is between 1.0 and 10.");
            if (b.MinPurchasesForPersonalCycle is int k && (k < 2 || k > 50)) return RepoErrors.Field("minPurchasesForPersonalCycle", "Between 2 and 50 receipts.");
            if (b.RatingWindow is int r && (r < 1 || r > 50)) return RepoErrors.Field("ratingWindow", "Between 1 and 50 ratings.");
            if (b.LowRatingThreshold is decimal t && (t < 1.0m || t > 5.0m)) return RepoErrors.Field("lowRatingThreshold", "A rating between 1.0 and 5.0.");
            if ((b.LostMultiplier ?? current.LostMultiplier) < (b.RecencyMultiplier ?? current.RecencyMultiplier) + 0.1m)
                return RepoErrors.Field("lostMultiplier", "Lost must come after Overdue: make it at least 0.1 larger.");
            if (b.AutoRetentionRunHour is byte h && h > 23)
                return RepoErrors.Field("autoRetentionRunHour", "Run hour: between 0 and 23.");
            if (b.PromoConversionWindowDays is int w && (w < 1 || w > 180))
                return RepoErrors.Field("promoConversionWindowDays", "Conversion window: between 1 and 180 days.");
            if (b.PromoHoldoutPercent is byte hp && hp > 50)
                return RepoErrors.Field("promoHoldoutPercent", "Holdout percentage: between 0 and 50.");
            return null;
        }

        public async Task<SettingsView> GetViewAsync(int companyId)
        {
            await using var db = await _factory.CreateAsync(companyId);
            return View(await GetSettingsAsync(db));
        }

        public async Task<RepoResult<SettingsView>> UpdateAsync(int companyId, SettingsSave body)
        {
            await using var db = await _factory.CreateAsync(companyId);
            var row = await db.TenantSettings.FirstOrDefaultAsync(s => s.SettingsId == TenantSetting.SingleRowId);
            if (row == null) { row = new TenantSetting(); db.TenantSettings.Add(row); }
            if (ValidateRisk(body, row) is RepoError bad) return RepoResult<SettingsView>.Fail(bad);
            row.MinPurchasesForPersonalCycle = body.MinPurchasesForPersonalCycle ?? row.MinPurchasesForPersonalCycle;
            row.DefaultCycleDays = body.DefaultCycleDays ?? row.DefaultCycleDays;
            row.MinCycleDays = body.MinCycleDays ?? row.MinCycleDays;
            row.RecencyMultiplier = body.RecencyMultiplier ?? row.RecencyMultiplier;
            row.LostMultiplier = body.LostMultiplier ?? row.LostMultiplier;
            row.EngagementWindowDays = body.EngagementWindowDays ?? row.EngagementWindowDays;
            row.RatingWindow = body.RatingWindow ?? row.RatingWindow;
            row.LowRatingThreshold = body.LowRatingThreshold ?? row.LowRatingThreshold;
            row.NewCustomerDays = body.NewCustomerDays ?? row.NewCustomerDays;
            row.InquiryFollowUpDays = body.InquiryFollowUpDays ?? row.InquiryFollowUpDays;
            row.LowStockThreshold = body.LowStockThreshold ?? row.LowStockThreshold;
            row.ComplaintTimeLimitDays = body.ComplaintTimeLimitDays ?? row.ComplaintTimeLimitDays;
            row.AutoRetentionEnabled = body.AutoRetentionEnabled ?? row.AutoRetentionEnabled;
            row.AutoRetentionRunHour = body.AutoRetentionRunHour ?? row.AutoRetentionRunHour;
            row.PromoConversionWindowDays = body.PromoConversionWindowDays ?? row.PromoConversionWindowDays;
            row.PromoHoldoutPercent = body.PromoHoldoutPercent ?? row.PromoHoldoutPercent;
            await db.SaveChangesAsync();
            db.Cache?.Remove(SettingsCacheKey(db.CompanyId));
            return RepoResult<SettingsView>.Ok(View(row));
        }
    }
}
