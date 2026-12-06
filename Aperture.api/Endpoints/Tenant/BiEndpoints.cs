using System.Globalization;
using System.Security.Claims;
using Aperture.api.Auth;
using Aperture.domain.entities;
using Aperture.infrastructure.data;
using Aperture.infrastructure.services;
using Microsoft.EntityFrameworkCore;
using static Aperture.api.Endpoints.Tenant.TenantApi;

namespace Aperture.api.Endpoints.Tenant
{
    /// <summary>One KPI tile: the value in the period and in the previous period of the same length, with the counts behind both.</summary>
    public sealed record Kpi(string Name, string Unit, decimal? Value, decimal? Previous, int? Numerator, int? Denominator,
        int? PreviousNumerator, int? PreviousDenominator, bool AsOfToday, string Definition);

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
            tenant.MapGet("/bi/summary", async (DateTime? from, DateTime? to, ITenantDbContextFactory f, ClaimsPrincipal u) =>
            {
                if (!u.IsStandardOrUp()) return Forbidden("The dashboard comes with the Standard and Premium plans.");
                var (start, end, error) = Period(from, to);
                if (error != null) return error;
                await using var db = await f.OpenAsync(u);
                return Results.Ok(await BuildAsync(db, u.GetCompanyName(), start, end));
            }).RequireAuthorization(Policies.ManagerOrAdmin);

            // the rows behind one point, bar or slice, with the plain-words rule (Revisions R3)
            tenant.MapGet("/bi/graphs/{n:int}/records", async (int n, string? key, DateTime? from, DateTime? to, int? page, int? size,
                ITenantDbContextFactory f, ClaimsPrincipal u) =>
            {
                if (!u.IsStandardOrUp()) return Forbidden("The dashboard comes with the Standard and Premium plans.");
                var (start, end, error) = Period(from, to);
                if (error != null) return error;
                if (n < 1 || n > 6) return NotFound($"Graph {n}");
                await using var db = await f.OpenAsync(u);
                var result = await BiRecords.GetAsync(db, n, key ?? "", start, end, page, size);
                return result == null ? BadRequest($"Graph {n} has no part called '{key}'.") : Results.Ok(result);
            }).RequireAuthorization(Policies.ManagerOrAdmin);
        }

        /// <summary>The period both routes take: the last 12 months by default; the start never after the end.</summary>
        public static (DateTime Start, DateTime End, IResult? Error) Period(DateTime? from, DateTime? to)
        {
            var end = (to ?? DateTime.Today).Date;
            var start = (from ?? end.AddMonths(-12).AddDays(1)).Date;
            return start > end ? (start, end, BadRequest("The start date must be on or before the end date.")) : (start, end, null);
        }

        /// <summary>The summary for a period (also used by the BI report PDF).</summary>
        public static async Task<BiSummary> BuildAsync(TenantCrmDbContext db, string store, DateTime start, DateTime end)
        {
            var days = (end - start).Days + 1;
            var prevEnd = start.AddDays(-1);
            var prevStart = prevEnd.AddDays(-(days - 1));
            var until = end.AddDays(1);
            var prevUntil = start;
            var settings = await SettingsEndpoints.GetAsync(db);

            // ---------- KPIs ----------
            var segments = await db.CustomerRisk.AsNoTracking().GroupBy(r => r.Segment)
                .Select(g => new { g.Key, N = g.Count() }).ToDictionaryAsync(x => x.Key, x => x.N);
            int seg(string s) => segments.TryGetValue(s, out var n) ? n : 0;
            var activeNow = seg(RiskSegments.New) + seg(RiskSegments.Active);
            var atRiskNow = seg(RiskSegments.AtRisk);

            async Task<(int repeat, int buyers)> RepeatAsync(DateTime before)
            {
                var perCustomer = await SalesEndpoints.SaleRows(db, null, before.AddDays(-1), status: SaleStatus.Recorded)
                    .GroupBy(r => r.CustomerId).Select(g => g.Count()).ToListAsync();
                return (perCustomer.Count(n => n >= 2), perCustomer.Count);
            }
            var (rep, buyers) = await RepeatAsync(until);
            var (prevRep, prevBuyers) = await RepeatAsync(prevUntil);

            async Task<(int converted, int all)> ConversionAsync(DateTime a, DateTime b) =>
                (await db.Inquiries.CountAsync(x => x.CreatedAt >= a && x.CreatedAt < b && x.Status == InquiryStatus.Converted),
                 await db.Inquiries.CountAsync(x => x.CreatedAt >= a && x.CreatedAt < b));
            var (conv, inq) = await ConversionAsync(start, until);
            var (prevConv, prevInq) = await ConversionAsync(prevStart, prevUntil);

            async Task<(int resolved, int all)> ResolutionAsync(DateTime a, DateTime b) =>
                (await db.Complaints.CountAsync(x => x.CreatedAt >= a && x.CreatedAt < b && x.Status == ComplaintStatus.Resolved),
                 await db.Complaints.CountAsync(x => x.CreatedAt >= a && x.CreatedAt < b));
            var (res, cmp) = await ResolutionAsync(start, until);
            var (prevRes, prevCmp) = await ResolutionAsync(prevStart, prevUntil);

            async Task<(int sum, int count)> RatingAsync(DateTime a, DateTime b)
            {
                var r = await db.Feedback.Where(x => x.CreatedAt >= a && x.CreatedAt < b).Select(x => (int)x.Rating).ToListAsync();
                return (r.Sum(), r.Count);
            }
            var (rSum, rCount) = await RatingAsync(start, until);
            var (prSum, prCount) = await RatingAsync(prevStart, prevUntil);

            async Task<(int retained, int outcomes)> RetentionAsync(DateTime a, DateTime b) =>
                (await db.RetentionActions.CountAsync(x => x.OutcomeAt >= a && x.OutcomeAt < b && x.Status == RetentionStatus.Retained),
                 await db.RetentionActions.CountAsync(x => x.OutcomeAt >= a && x.OutcomeAt < b && x.Status != RetentionStatus.Pending));
            var (ret, outc) = await RetentionAsync(start, until);
            var (prevRet, prevOutc) = await RetentionAsync(prevStart, prevUntil);

            static decimal? Pct(int n, int d) => d == 0 ? null : Math.Round(100m * n / d, 1);
            static decimal? Avg(int sum, int n) => n == 0 ? null : Math.Round((decimal)sum / n, 1);
            var kpis = new List<Kpi>
            {
                new("Active customers", "count", activeNow, null, activeNow, null, null, null, true,
                    "Customers whose segment is New or Active today"),
                new("Repeat customer rate", "percent", Pct(rep, buyers), Pct(prevRep, prevBuyers), rep, buyers, prevRep, prevBuyers, false,
                    "Customers with 2+ receipts ÷ customers with 1+ receipt, up to the end of the period"),
                new("Inquiry conversion", "percent", Pct(conv, inq), Pct(prevConv, prevInq), conv, inq, prevConv, prevInq, false,
                    "Inquiries created in the period that are Converted ÷ inquiries created in the period"),
                new("Complaint resolution", "percent", Pct(res, cmp), Pct(prevRes, prevCmp), res, cmp, prevRes, prevCmp, false,
                    "Complaints created in the period that are Resolved ÷ complaints created in the period"),
                new("Average rating", "rating", Avg(rSum, rCount), Avg(prSum, prCount), rSum, rCount, prSum, prCount, false,
                    "Average of the feedback ratings in the period (sum ÷ count)"),
                new("At-risk customers", "count", atRiskNow, null, atRiskNow, null, null, null, true,
                    "Customers whose segment is At risk today"),
                new("Retention success", "percent", Pct(ret, outc), Pct(prevRet, prevOutc), ret, outc, prevRet, prevOutc, false,
                    "Retained ÷ retention actions given an outcome in the period"),
            };

            // ---------- graphs ----------
            var months = new List<DateTime>();
            for (var m = new DateTime(start.Year, start.Month, 1); m <= end; m = m.AddMonths(1)) months.Add(m);

            // Graph 1: each receipt in the period is New when it falls on the customer's first-ever receipt day, else Returning
            var receipts = await ReceiptsAsync(db, start, end);
            var g1 = months.Select(m => new MonthSplit(MonthKey(m),
                receipts.Count(r => MonthKey(r.Date) == MonthKey(m) && r.IsNew), receipts.Count(r => MonthKey(r.Date) == MonthKey(m) && !r.IsNew))).ToList();

            var g2 = await InquiryTopicsAsync(db, start, until);

            var g3 = await db.Complaints.Where(x => x.CreatedAt >= start && x.CreatedAt < until)
                .GroupBy(x => new { x.ComplaintTypeId, x.ComplaintType!.Name })
                .Select(g => new LabelCount(g.Key.Name, g.Count(), g.Key.ComplaintTypeId)).ToListAsync();
            g3 = g3.OrderByDescending(x => x.Count).ThenBy(x => x.Label).ToList();

            // Graph 4: outcomes recorded in the period, by action type, the best share of Retained first
            var outcomes = await db.RetentionActions.Where(x => x.OutcomeAt >= start && x.OutcomeAt < until && x.Status != RetentionStatus.Pending)
                .GroupBy(x => new { x.ActionTypeId, x.ActionType!.Name, x.Status })
                .Select(g => new { g.Key.ActionTypeId, g.Key.Name, g.Key.Status, N = g.Count() }).ToListAsync();
            var g4 = outcomes.GroupBy(x => new { x.ActionTypeId, x.Name })
                .Select(g => new OutcomeRow(g.Key.ActionTypeId, g.Key.Name,
                    g.Where(x => x.Status == RetentionStatus.Retained).Sum(x => x.N),
                    g.Where(x => x.Status == RetentionStatus.NoResponse).Sum(x => x.N),
                    g.Where(x => x.Status == RetentionStatus.Lost).Sum(x => x.N)))
                .OrderByDescending(r => r.Total == 0 ? 0 : (double)r.Retained / r.Total).ThenByDescending(r => r.Total).ToList();

            var resolved = await db.Complaints.Where(x => x.CreatedAt >= start && x.CreatedAt < until && x.ResolvedAt != null)
                .Select(x => new { x.CreatedAt, ResolvedAt = x.ResolvedAt!.Value }).ToListAsync();
            var g5 = months.Select(m =>
            {
                var r = resolved.Where(x => MonthKey(x.CreatedAt) == MonthKey(m)).Select(x => (x.ResolvedAt - x.CreatedAt).TotalDays).ToList();
                return new MonthAverage(MonthKey(m), r.Count == 0 ? null : Math.Round((decimal)r.Average(), 1), r.Count);
            }).ToList();

            // Graph 6: At risk and Lost today, one dot per customer, and the value bands they fall in
            var flagged = await (from r in db.CustomerRisk.AsNoTracking()
                                 join c in db.Customers.AsNoTracking() on r.CustomerId equals c.CustomerId
                                 where r.Segment == RiskSegments.AtRisk || r.Segment == RiskSegments.Lost
                                 orderby r.LifetimeValue descending, c.CustomerName
                                 select new RiskPoint(r.CustomerId, c.CustomerName, r.DaysSinceLast, r.LifetimeValue, r.Segment, r.ExpectedCycleDays))
                .ToListAsync();
            var g6 = Bands.Select(b =>
            {
                var inBand = flagged.Where(x => x.LifetimeValue >= b.Min && x.LifetimeValue < b.Max).ToList();
                return new BandRow(b.Key, b.Label, inBand.Count, inBand.Sum(x => x.LifetimeValue),
                    inBand.Count(x => x.Segment == RiskSegments.AtRisk), inBand.Count(x => x.Segment == RiskSegments.Lost),
                    b.Min, b.Max >= NoCeiling ? null : b.Max);
            }).ToList();

            var graphs = new BiGraphs(g1, g2, g3, g4, g5, settings.ComplaintTimeLimitDays, g6, flagged, GraphTitles, Array.Empty<GraphNote>());
            var notes = (await BiInsights.NotesAsync(db, graphs, start, end, settings))
                .Select(n => n with { ChartType = ChartTypes[n.Number - 1] }).ToList();
            return new BiSummary(store, start, end, prevStart, prevEnd, kpis, graphs with { Notes = notes });
        }

        /// <summary>
        /// Graph 2's data: inquiries logged in the period by category, largest first then by name. The doughnut groups the smallest as
        /// "Other" from this same order (BiChartKit.GroupSlices), so the records behind "Other" are exactly the grouped categories.
        /// </summary>
        public static async Task<List<LabelCount>> InquiryTopicsAsync(TenantCrmDbContext db, DateTime start, DateTime until)
        {
            var rows = await db.Inquiries.Where(x => x.CreatedAt >= start && x.CreatedAt < until)
                .GroupBy(x => new { x.CategoryId, Name = x.Category != null ? x.Category.Name : "No category" })
                .Select(g => new LabelCount(g.Key.Name, g.Count(), g.Key.CategoryId)).ToListAsync();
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
        public static async Task<List<ReceiptRow>> ReceiptsAsync(TenantCrmDbContext db, DateTime start, DateTime end)
        {
            var first = await SalesEndpoints.SaleRows(db, null, end, status: SaleStatus.Recorded)
                .GroupBy(r => r.CustomerId).Select(g => new { CustomerId = g.Key, First = g.Min(r => r.PurchaseDate) })
                .ToDictionaryAsync(x => x.CustomerId, x => x.First);
            var rows = await SalesEndpoints.SaleRows(db, start, end, status: SaleStatus.Recorded)
                .Select(r => new { r.ReceiptNo, r.PurchaseDate, r.CustomerId }).ToListAsync();
            return rows.Select(r => new ReceiptRow(r.ReceiptNo, r.PurchaseDate, r.CustomerId,
                first.TryGetValue(r.CustomerId, out var d) && d.Date == r.PurchaseDate.Date)).ToList();
        }
    }
}
