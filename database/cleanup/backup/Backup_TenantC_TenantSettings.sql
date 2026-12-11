-- Backup of dbo.TenantSettings (TenantC_Aperture) WHERE 1=1, 2026-12-11 10:36: 1 rows.
-- Restore: run this file against the same database (the table must exist). It inserts the rows with their original keys.
SET NOCOUNT ON;
SET XACT_ABORT ON;
BEGIN TRANSACTION;
INSERT dbo.[TenantSettings] ([SettingsId], [InquiryFollowUpDays], [LowStockThreshold], [ComplaintTimeLimitDays], [DefaultCycleDays], [EngagementWindowDays], [LostMultiplier], [LowRatingThreshold], [MinCycleDays], [MinPurchasesForPersonalCycle], [NewCustomerDays], [RatingWindow], [RecencyMultiplier], [PromoCooldownDays], [PromoDailyCap]) VALUES (1, 3, 2, 7, 365, 60, 3.0, 2.5, 30, 3, 30, 3, 1.5, 30, 100);
COMMIT TRANSACTION;
