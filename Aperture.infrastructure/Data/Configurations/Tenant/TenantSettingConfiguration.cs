using Aperture.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Aperture.Infrastructure.Data.Configurations.Tenant
{
    public sealed class TenantSettingConfiguration : IEntityTypeConfiguration<TenantSetting>
    {
        public void Configure(EntityTypeBuilder<TenantSetting> e)
        {
            e.HasKey(x => x.SettingsId);
            e.Property(x => x.SettingsId).ValueGeneratedNever();
            e.Property(x => x.InquiryFollowUpDays).HasDefaultValue(3);
            e.Property(x => x.LowStockThreshold).HasDefaultValue(2);
            e.Property(x => x.ComplaintTimeLimitDays).HasDefaultValue(7);
            e.Property(x => x.MinPurchasesForPersonalCycle).HasDefaultValue(3);
            e.Property(x => x.DefaultCycleDays).HasDefaultValue(365);
            e.Property(x => x.MinCycleDays).HasDefaultValue(30);
            e.Property(x => x.RecencyMultiplier).HasPrecision(4, 2).HasDefaultValue(1.5m);
            e.Property(x => x.LostMultiplier).HasPrecision(4, 2).HasDefaultValue(3.0m);
            e.Property(x => x.EngagementWindowDays).HasDefaultValue(60);
            e.Property(x => x.RatingWindow).HasDefaultValue(3);
            e.Property(x => x.LowRatingThreshold).HasPrecision(3, 1).HasDefaultValue(2.5m);
            e.Property(x => x.NewCustomerDays).HasDefaultValue(30);
            e.Property(x => x.PromoCooldownDays).HasDefaultValue(30);
            e.Property(x => x.PromoDailyCap).HasDefaultValue(100);
            e.Property(x => x.PromoConversionWindowDays).HasDefaultValue(30);
            e.Property(x => x.PromoHoldoutPercent).HasDefaultValue((byte)0, "DF_TenantSettings_PromoHoldoutPercent");
            e.Property(x => x.AutoRetentionEnabled).HasDefaultValue(false, "DF_TenantSettings_AutoRetentionEnabled");
            e.Property(x => x.AutoRetentionRunHour).HasDefaultValue((byte)8, "DF_TenantSettings_AutoRetentionRunHour");
            e.ToTable(t =>
            {
                t.HasCheckConstraint("CK_TenantSettings_RiskMultipliers",
                    "[RecencyMultiplier] BETWEEN 1.0 AND 10 AND [LostMultiplier] BETWEEN 1.0 AND 10 AND [LostMultiplier] > [RecencyMultiplier]");
                t.HasCheckConstraint("CK_TenantSettings_RiskDays",
                    "[DefaultCycleDays] BETWEEN 1 AND 3650 AND [MinCycleDays] BETWEEN 1 AND 3650 AND [EngagementWindowDays] BETWEEN 1 AND 3650 AND [NewCustomerDays] BETWEEN 1 AND 3650");
                t.HasCheckConstraint("CK_TenantSettings_RiskCounts",
                    "[MinPurchasesForPersonalCycle] BETWEEN 2 AND 50 AND [RatingWindow] BETWEEN 1 AND 50 AND [LowRatingThreshold] BETWEEN 1.0 AND 5.0");
                t.HasCheckConstraint("CK_TenantSettings_SingleRow", "[SettingsId] = 1");
                t.HasCheckConstraint("CK_TenantSettings_FollowUp", "[InquiryFollowUpDays] BETWEEN 1 AND 60");
                t.HasCheckConstraint("CK_TenantSettings_LowStock", "[LowStockThreshold] BETWEEN 0 AND 1000");
                t.HasCheckConstraint("CK_TenantSettings_ComplaintLimit", "[ComplaintTimeLimitDays] BETWEEN 1 AND 90");
                t.HasCheckConstraint("CK_TenantSettings_PromoConversionWindowDays", "[PromoConversionWindowDays] BETWEEN 1 AND 180");
                t.HasCheckConstraint("CK_TenantSettings_PromoHoldout", "[PromoHoldoutPercent] BETWEEN 0 AND 50");
                t.HasCheckConstraint("CK_TenantSettings_AutoRetentionRunHour", "[AutoRetentionRunHour] BETWEEN 0 AND 23");
                t.HasCheckConstraint("CK_TenantSettings_Promo", "[PromoCooldownDays] BETWEEN 7 AND 365 AND [PromoDailyCap] BETWEEN 1 AND 400");
            });
            e.HasData(new TenantSetting());
        }
    }
}
