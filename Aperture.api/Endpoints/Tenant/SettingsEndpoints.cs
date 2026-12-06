using System.Security.Claims;
using Aperture.api.Auth;
using Aperture.domain.entities;
using Aperture.infrastructure.data;
using Aperture.infrastructure.services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using static Aperture.api.Endpoints.Tenant.TenantApi;

namespace Aperture.api.Endpoints.Tenant
{
    /// <summary>Changes to the store's thresholds; a field left out (null) keeps its value.</summary>
    public sealed record SettingsSave(int? InquiryFollowUpDays, int? LowStockThreshold, int? ComplaintTimeLimitDays,
        int? MinPurchasesForPersonalCycle = null, int? DefaultCycleDays = null, int? MinCycleDays = null,
        decimal? RecencyMultiplier = null, decimal? LostMultiplier = null, int? EngagementWindowDays = null,
        int? RatingWindow = null, decimal? LowRatingThreshold = null, int? NewCustomerDays = null);

    public sealed record SettingsView(int InquiryFollowUpDays, int LowStockThreshold, int ComplaintTimeLimitDays,
        int MinPurchasesForPersonalCycle, int DefaultCycleDays, int MinCycleDays, decimal RecencyMultiplier, decimal LostMultiplier,
        int EngagementWindowDays, int RatingWindow, decimal LowRatingThreshold, int NewCustomerDays);

    /// <summary>Store settings: thresholds (plan 5.12). Everyone reads them; the Admin Client changes them.</summary>
    public static class SettingsEndpoints
    {
        /// <summary>How long the settings row is kept before the tenant database is asked again (PERF-04); PUT /settings clears it.</summary>
        public static readonly TimeSpan CacheFor = TimeSpan.FromMinutes(10);

        public static string CacheKey(int companyId) => $"settings:{companyId}";

        /// <summary>
        /// The store's one settings row, or the defaults if it is missing. Cached per company for 10 minutes (PERF-04) under the
        /// company of the context it would be read from; a context with no company (not made by the factory) always reads.
        /// Callers only read the row: it is shared by the requests of that store.
        /// </summary>
        public static async Task<TenantSetting> GetAsync(TenantCrmDbContext db)
        {
            if (db.Cache == null || db.CompanyId <= 0) return await ReadAsync(db);
            if (db.Cache.TryGetValue(CacheKey(db.CompanyId), out TenantSetting? cached) && cached != null) return cached;
            var row = await ReadAsync(db);
            db.Cache.Set(CacheKey(db.CompanyId), row, CacheFor);
            return row;
        }

        private static async Task<TenantSetting> ReadAsync(TenantCrmDbContext db) =>
            await db.TenantSettings.AsNoTracking().FirstOrDefaultAsync(s => s.SettingsId == TenantSetting.SingleRowId)
            ?? new TenantSetting();

        private static SettingsView View(TenantSetting s) => new(s.InquiryFollowUpDays, s.LowStockThreshold, s.ComplaintTimeLimitDays,
            s.MinPurchasesForPersonalCycle, s.DefaultCycleDays, s.MinCycleDays, s.RecencyMultiplier, s.LostMultiplier,
            s.EngagementWindowDays, s.RatingWindow, s.LowRatingThreshold, s.NewCustomerDays);

        private static IResult Field(string message, string field) =>
            Results.Problem(message, statusCode: 400, extensions: new Dictionary<string, object?> { ["field"] = field });

        /// <summary>Lab 2 ranges: multipliers 1.0 to 10, days 1 to 3650; null when the values are fine.</summary>
        private static IResult? ValidateRisk(SettingsSave b, TenantSetting current)
        {
            foreach (var (name, v) in new[] { ("defaultCycleDays", b.DefaultCycleDays), ("minCycleDays", b.MinCycleDays),
                         ("engagementWindowDays", b.EngagementWindowDays), ("newCustomerDays", b.NewCustomerDays) })
                if (v is int d && (d < 1 || d > 3650)) return Field("Days: between 1 and 3,650.", name);
            foreach (var (name, v) in new[] { ("recencyMultiplier", b.RecencyMultiplier), ("lostMultiplier", b.LostMultiplier) })
                if (v is decimal m && (m < 1.0m || m > 10m)) return Field("A multiplier is between 1.0 and 10.", name);
            if (b.MinPurchasesForPersonalCycle is int k && (k < 2 || k > 50)) return Field("Between 2 and 50 receipts.", "minPurchasesForPersonalCycle");
            if (b.RatingWindow is int r && (r < 1 || r > 50)) return Field("Between 1 and 50 ratings.", "ratingWindow");
            if (b.LowRatingThreshold is decimal t && (t < 1.0m || t > 5.0m)) return Field("A rating between 1.0 and 5.0.", "lowRatingThreshold");
            if ((b.LostMultiplier ?? current.LostMultiplier) <= (b.RecencyMultiplier ?? current.RecencyMultiplier))
                return Field("Lost must come after Overdue: make it the larger multiplier.", "lostMultiplier");
            return null;
        }

        public static void MapSettingsEndpoints(this RouteGroupBuilder tenant)
        {
            tenant.MapGet("/settings", async (ITenantDbContextFactory f, ClaimsPrincipal u) =>
            {
                await using var db = await f.OpenAsync(u);
                return Results.Ok(View(await GetAsync(db)));
            });

            tenant.MapPut("/settings", async (SettingsSave body, ITenantDbContextFactory f, ClaimsPrincipal u) =>
            {
                if (body.InquiryFollowUpDays is int days && (days < 1 || days > 60))
                    return BadRequest("Inquiry follow-up: between 1 and 60 days.");
                if (body.LowStockThreshold is int low && (low < 0 || low > 1000))
                    return BadRequest("Low stock: between 0 and 1,000.");
                if (body.ComplaintTimeLimitDays is int limit && (limit < 1 || limit > 90))
                    return BadRequest("Complaint time limit: between 1 and 90 days.");
                await using var db = await f.OpenAsync(u);
                var row = await db.TenantSettings.FirstOrDefaultAsync(s => s.SettingsId == TenantSetting.SingleRowId);
                if (row == null) { row = new TenantSetting(); db.TenantSettings.Add(row); }
                if (ValidateRisk(body, row) is IResult bad) return bad;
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
                await db.SaveChangesAsync();
                db.Cache?.Remove(CacheKey(db.CompanyId));   // the next read takes the saved row
                return Results.Ok(View(row));
            }).RequireAuthorization(Policies.AdminClient);
        }
    }
}
