using System.Globalization;
using System.Security.Claims;
using Aperture.api.Auth;
using Aperture.api.Services;
using Aperture.domain.entities;
using Aperture.infrastructure.data;
using Aperture.infrastructure.services;
using Microsoft.EntityFrameworkCore;
using static Aperture.api.Endpoints.Tenant.TenantApi;

namespace Aperture.api.Endpoints.Tenant
{
    /// <summary>One KPI tile: the value in the period and in the previous period of the same length, with the counts behind both.</summary>
    public sealed record Kpi(string Name, string Unit, decimal? Value, decimal? Previous, int? Numerator, int? Denominator,
        int? PreviousNumerator, int? PreviousDenominator, bool AsOfToday, string Definition,
        int? PreviousBase = null, bool ChangeShown = true);

    public sealed record LabelCount(string Label, int Count, int? Id = null);
    public sealed record MonthAverage(string Month, decimal? Average, int Count);

    /// <summary>Graph 1: receipts in a month from new customers (their first-ever receipt) and from returning ones.</summary>
    public sealed record MonthSplit(string Month, int New, int Returning);

    /// <summary>Graph 4: the outcomes recorded in the period for one action type.</summary>
    public sealed record OutcomeRow(int ActionTypeId, string Label, int Retained, int NoResponse, int Lost)
    {
        public int Total => Retained + NoResponse + Lost;
    }

    /// <summary>Graph 6: customers At risk or Lost today in one lifetime-value band, and their value.</summary>
    public sealed record BandRow(string Key, string Label, int Customers, decimal Value, int AtRisk, int Lost,
        decimal Min = 0, decimal? Max = null);   // Revisions R5: the band's range, for the scatter's stripes (no Max for the top band)

    /// <summary>
    /// What a graph shows, how to read it, and the rule-based insight with 1 to 3 suggestions (Revisions R3). Computed here from the
    /// same numbers the graph draws; worded as suggestions, never orders; never blank.
    /// </summary>
    public sealed record GraphNote(int Number, string Title, string Description, string HowToRead, string Insight, IReadOnlyList<string> Suggestions,
        string ChartType = "");   // Revisions R5: stackedArea, doughnut, hbar, heatmap, line or scatter

    /// <summary>Graph 6's dots (Revisions R5): one customer At risk or Lost today.</summary>
    public sealed record RiskPoint(int CustomerId, string Name, int DaysSinceLast, decimal LifetimeValue, string Segment, decimal CycleDays);

    /// <summary>The dashboard in one call: 7 KPIs and the data of the 6 graphs, with their notes.</summary>
    public sealed record BiSummary(string Store, DateTime From, DateTime To, DateTime PreviousFrom, DateTime PreviousTo,
        IReadOnlyList<Kpi> Kpis, BiGraphs Graphs);

    public sealed record BiGraphs(
        IReadOnlyList<MonthSplit> ReturningVsNew,       // Graph 1
        IReadOnlyList<LabelCount> InquiryTopics,        // Graph 2
        IReadOnlyList<LabelCount> ComplaintTypes,       // Graph 3
        IReadOnlyList<OutcomeRow> RetentionOutcomes,    // Graph 4
        IReadOnlyList<MonthAverage> ResolutionSpeed,    // Graph 5 (average days to resolve)
        int ComplaintTimeLimitDays,                     // Graph 5's dashed line
        IReadOnlyList<BandRow> ValueAtRisk,             // Graph 6, today: the value bands
        IReadOnlyList<RiskPoint> ValuePoints,           // Graph 6, today: one dot per customer (Revisions R5)
        IReadOnlyList<string> Titles,
        IReadOnlyList<GraphNote> Notes);

    /// <summary>
    /// UC-06 BI dashboard data. Standard and up; Manager and Admin Client. Every number is computed here from the tenant's
    /// own rows (Revisions R2 chose the six graphs; R3 added the notes and GET /bi/graphs/{n}/records, the rows behind a point).
    /// </summary>
    public static class BiEndpoints
    {
        /// <summary>Revisions R5: six different kinds of chart, one per graph (Shared\BiChartKit.cs draws them).</summary>
        public static readonly string[] ChartTypes = Aperture.Charts.BiChartKit.Types;

        public static readonly string[] GraphTitles =
        {
            "Are we keeping the customers we win?", "What are customers asking about?", "Where do we let customers down?",
            "Which retention actions work?", "Are complaints handled fast enough?", "How much customer value is at risk?"
        };

        /// <summary>
        /// The top band's upper limit. Not decimal.MaxValue: the limit goes to SQL as a decimal(18,2) parameter (the LifetimeValue column)
        /// and decimal.MaxValue overflows it. A trillion pesos fits and no customer's lifetime value comes near it.
        /// </summary>
        public const decimal NoCeiling = 1_000_000_000_000m;

        /// <summary>Graph 6's lifetime-value bands: key, label, lowest value (inclusive), highest (exclusive).</summary>
        public static readonly (string Key, string Label, decimal Min, decimal Max)[] Bands =
        {
            ("b1", "₱150k and up", 150000m, NoCeiling), ("b2", "₱75k to 150k", 75000m, 150000m),
            ("b3", "₱30k to 75k", 30000m, 75000m), ("b4", "Under ₱30k", 0m, 30000m)
        };

        public static readonly CultureInfo En = CultureInfo.InvariantCulture;
        public static string MonthKey(DateTime d) => d.ToString("yyyy-MM", En);

        public static void MapBiEndpoints(this RouteGroupBuilder tenant)
        {
            tenant.MapGet("/bi/summary", async (DateTime? from, DateTime? to, int? branchId, BiService bi, ITenantDbContextFactory f, ClaimsPrincipal u, CancellationToken ct) =>
            {
                if (!u.IsStandardOrUp()) return Forbidden("The dashboard comes with the Standard and Premium plans.");
                var (start, end, error) = Period(from, to);
                if (error != null) return error;
                int? scopeBranch;
                if (!u.IsInRole(Aperture.infrastructure.identity.AppRoles.AdminClient))
                {
                    var own = u.GetBranchId();
                    if (branchId != null && branchId.Value != own)
                        return Forbidden("You can only view records for your own branch.");
                    scopeBranch = own;
                }
                else if (branchId != null)
                {
                    await using var db = await f.OpenAsync(u);
                    var (resolved, scopeErr) = await ResolveBranchScopeAsync(db, u, branchId, ct);
                    if (scopeErr != null) return scopeErr;
                    scopeBranch = resolved;
                }
                else
                {
                    scopeBranch = null;
                }
                return Results.Ok(await bi.BuildAsync(u, start, end, scopeBranch, ct));
            }).RequireAuthorization(Policies.ManagerOrAdmin);

            // the rows behind one point, bar or slice, with the plain-words rule (Revisions R3)
            tenant.MapGet("/bi/graphs/{n:int}/records", async (int n, string? key, DateTime? from, DateTime? to, int? branchId, int? page, int? size,
                ITenantDbContextFactory f, ClaimsPrincipal u, CancellationToken ct) =>
            {
                if (!u.IsStandardOrUp()) return Forbidden("The dashboard comes with the Standard and Premium plans.");
                var (start, end, error) = Period(from, to);
                if (error != null) return error;
                if (n < 1 || n > 6) return NotFound($"Graph {n}");
                await using var db = await f.OpenAsync(u);
                var (scopeBranch, scopeErr) = await ResolveBranchScopeAsync(db, u, branchId, ct);
                if (scopeErr != null) return scopeErr;
                var result = await BiRecords.GetAsync(db, n, key ?? "", start, end, page, size, scopeBranch);
                return result == null ? BadRequest($"Graph {n} has no part called '{key}'.") : Results.Ok(result);
            }).RequireAuthorization(Policies.ManagerOrAdmin);
        }

        /// <summary>The period both routes take: the last 12 months by default; the start never after the end.</summary>
        public static (DateTime Start, DateTime End, IResult? Error) Period(DateTime? from, DateTime? to)
        {
            var end = (to ?? StoreClock.Today).Date;
            var start = (from ?? end.AddMonths(-12).AddDays(1)).Date;
            return start > end ? (start, end, BadRequest("The start date must be on or before the end date.")) : (start, end, null);
        }

        /// <summary>
        /// Graph 2's data: inquiries logged in the period by category, largest first then by name. The doughnut groups the smallest as
        /// "Other" from this same order (BiChartKit.GroupSlices), so the records behind "Other" are exactly the grouped categories.
        /// </summary>
        public static async Task<List<LabelCount>> InquiryTopicsAsync(TenantCrmDbContext db, DateTime start, DateTime until, int? branchId = null, CancellationToken ct = default)
        {
            var rows = await db.Inquiries.AsNoTracking()
                .Where(x => (branchId == null || x.BranchId == branchId.Value) && x.CreatedAt >= start && x.CreatedAt < until)
                .GroupBy(x => new { x.CategoryId, Name = x.Category != null ? x.Category.Name : "No category" })
                .Select(g => new LabelCount(g.Key.Name, g.Count(), g.Key.CategoryId)).ToListAsync(ct);
            return rows.OrderByDescending(x => x.Count).ThenBy(x => x.Label).ToList();
        }

        /// <summary>The doughnut's slices for Graph 2 (at most six; the rest as "Other").</summary>
        public static List<Aperture.Charts.Slice> TopicSlices(IReadOnlyList<LabelCount> topics) =>
            Aperture.Charts.BiChartKit.GroupSlices(topics.Select(t => t.Id == null ? "none" : t.Id.Value.ToString(En)).ToList(),
                topics.Select(t => t.Label).ToList(), topics.Select(t => (double)t.Count).ToList());

        public sealed record ReceiptRow(string ReceiptNo, DateTime Date, int CustomerId, bool IsNew);

        /// <summary>
        /// Recorded receipts in the period, each marked New when it falls on the customer's first-ever receipt day (Graph 1 and its
        /// records use this one rule). Voided receipts are left out.
        /// </summary>
        public static async Task<List<ReceiptRow>> ReceiptsAsync(TenantCrmDbContext db, DateTime start, DateTime end, int? branchId = null, CancellationToken ct = default)
        {
            // Store-wide first-ever receipt determines New vs Returning even when filtered to one branch.
            var first = await SalesEndpoints.SaleRows(db, null, end, status: SaleStatus.Recorded)
                .GroupBy(r => r.CustomerId).Select(g => new { CustomerId = g.Key, First = g.Min(r => r.PurchaseDate) })
                .ToDictionaryAsync(x => x.CustomerId, x => x.First, ct);
            var rows = await SalesEndpoints.SaleRows(db, start, end, status: SaleStatus.Recorded, branchId: branchId)
                .Select(r => new { r.ReceiptNo, r.PurchaseDate, r.CustomerId }).ToListAsync(ct);
            return rows.Select(r => new ReceiptRow(r.ReceiptNo, r.PurchaseDate, r.CustomerId,
                first.TryGetValue(r.CustomerId, out var d) && d.Date == r.PurchaseDate.Date)).ToList();
        }
    }
}
