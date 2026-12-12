using System.Globalization;
using System.Security.Claims;
using Aperture.Api.Auth;
using Aperture.Domain.Entities;
using Aperture.Infrastructure.Data;
using Aperture.Infrastructure.Tenancy;
using Aperture.Infrastructure.Time;
using Microsoft.EntityFrameworkCore;
using static Aperture.Api.Services.TenantApi;

namespace Aperture.Api.Services
{
    /// <summary>
    /// bi/summary (PERF-01, PERF-07): the 7 KPIs, the 6 graphs and their notes for a period, for the dashboard and the BI report.
    /// Each KPI's two periods come from one conditional-count statement; vw_CustomerRisk is read once (with the customer's name and
    /// whether an action is pending) and the KPIs, Graph 6 and the insights take what they need from that one read; Graph 5's
    /// complaints and the past-the-limit count serve both places that use them. Three groups (KPIs, graphs, risk) run at the same time
    /// on three contexts of the caller's tenant database. The JSON is the same as before (V-numbers).
    /// </summary>
    public sealed class BiService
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

        /// <summary>The period both routes take: the last 12 months by default; the start never after the end.</summary>
        public static (DateTime Start, DateTime End, IResult? Error) Period(DateTime? from, DateTime? to) =>
            DateRangeMonths(from, to, 12);

        public static async Task<List<LabelCount>> InquiryTopicsAsync(TenantCrmDbContext db, DateTime start, DateTime until, int? branchId = null, CancellationToken ct = default)
        {
            var rows = await db.Inquiries.AsNoTracking()
                .Where(x => (branchId == null || x.BranchId == branchId.Value) && x.CreatedAt >= start && x.CreatedAt < until)
                .GroupBy(x => new { x.CategoryId, Name = x.Category != null ? x.Category.Name : "No category" })
                .Select(g => new LabelCount(g.Key.Name, g.Count(), g.Key.CategoryId)).ToListAsync(ct);
            return rows.OrderByDescending(x => x.Count).ThenBy(x => x.Label).ToList();
        }

        public static List<Aperture.Charts.Slice> TopicSlices(IReadOnlyList<LabelCount> topics) =>
            Aperture.Charts.BiChartKit.GroupSlices(topics.Select(t => t.Id == null ? "none" : t.Id.Value.ToString(En)).ToList(),
                topics.Select(t => t.Label).ToList(), topics.Select(t => (double)t.Count).ToList());

        public static async Task<List<ReceiptRow>> ReceiptsAsync(TenantCrmDbContext db, DateTime start, DateTime end, int? branchId = null, CancellationToken ct = default)
        {
            // Store-wide first-ever receipt determines New vs Returning even when filtered to one branch.
            var first = await Aperture.Infrastructure.Repositories.SharedQueryHelpers.SaleRows(db, null, end, status: SaleStatus.Recorded)
                .GroupBy(r => r.CustomerId).Select(g => new { CustomerId = g.Key, First = g.Min(r => r.PurchaseDate) })
                .ToDictionaryAsync(x => x.CustomerId, x => x.First, ct);
            var rows = await Aperture.Infrastructure.Repositories.SharedQueryHelpers.SaleRows(db, start, end, status: SaleStatus.Recorded, branchId: branchId)
                .Select(r => new { r.ReceiptNo, r.PurchaseDate, r.CustomerId }).ToListAsync(ct);
            return rows.Select(r => new ReceiptRow(r.ReceiptNo, r.PurchaseDate, r.CustomerId,
                first.TryGetValue(r.CustomerId, out var d) && d.Date == r.PurchaseDate.Date)).ToList();
        }

        private readonly ITenantDbContextFactory _factory;

        public BiService(ITenantDbContextFactory factory) => _factory = factory;

        public async Task<IResult> GetSummaryAsync(DateTime? from, DateTime? to, int? branchId, ClaimsPrincipal u, CancellationToken ct)
        {
            if (!u.IsStandardOrUp()) return Forbidden("The dashboard comes with the Standard and Premium plans.");
            var (start, end, error) = Period(from, to);
            if (error != null) return error;
            int? scopeBranch;
            if (!u.IsInRole(AppRoles.AdminClient))
            {
                var own = u.GetBranchId();
                if (branchId != null && branchId.Value != own)
                    return Forbidden("You can only view records for your own branch.");
                scopeBranch = own;
            }
            else if (branchId != null)
            {
                await using var db = await _factory.OpenAsync(u);
                var (resolved, scopeErr) = await ResolveBranchScopeAsync(db, u, branchId, ct);
                if (scopeErr != null) return scopeErr;
                scopeBranch = resolved;
            }
            else
            {
                scopeBranch = null;
            }
            return Results.Ok(await BuildAsync(u, start, end, scopeBranch, ct));
        }

        public async Task<IResult> GetGraphRecordsAsync(int n, string? key, DateTime? from, DateTime? to, int? branchId, int? page, int? size,
            ClaimsPrincipal u, CancellationToken ct)
        {
            if (!u.IsStandardOrUp()) return Forbidden("The dashboard comes with the Standard and Premium plans.");
            var (start, end, error) = Period(from, to);
            if (error != null) return error;
            if (n < 1 || n > 6) return NotFound($"Graph {n}");
            await using var db = await _factory.OpenAsync(u);
            var (scopeBranch, scopeErr) = await ResolveBranchScopeAsync(db, u, branchId, ct);
            if (scopeErr != null) return scopeErr;
            var result = await BiRecords.GetAsync(db, n, key ?? "", start, end, page, size, scopeBranch);
            return result == null ? BadRequest($"Graph {n} has no part called '{key}'.") : Results.Ok(result);
        }

        /// <summary>The caller's own store (company from the token), optionally filtered by branchId.</summary>
        public Task<BiSummary> BuildAsync(ClaimsPrincipal user, DateTime start, DateTime end, int? branchId = null, CancellationToken ct = default) =>
            BuildAsync(user.RequireCompanyId(), user.GetCompanyName(), start, end, branchId, ct);

        public async Task<BiSummary> BuildAsync(int companyId, string store, DateTime start, DateTime end, int? branchId = null, CancellationToken ct = default)
        {
            var days = (end - start).Days + 1;
            var prevEnd = start.AddDays(-1);
            var prevStart = prevEnd.AddDays(-(days - 1));
            var until = end.AddDays(1);

            // one context per group: a DbContext runs one statement at a time
            await using var kpiDb = await _factory.CreateAsync(companyId);
            await using var graphDb = await _factory.CreateAsync(companyId);
            await using var riskDb = await _factory.CreateAsync(companyId);
            var settings = await Aperture.Infrastructure.Repositories.RepoHelpers.GetSettingsAsync(kpiDb);

            var kpiTask = KpisAsync(kpiDb, start, until, prevStart, prevEnd, branchId, ct);
            var graphTask = GraphsAsync(graphDb, start, end, until, branchId, ct);
            var riskTask = RiskAsync(riskDb, start, until, settings, branchId, ct);
            await Task.WhenAll(kpiTask, graphTask, riskTask);
            var g = await graphTask;
            var risk = await riskTask;

            // Graph 5 from the resolved complaints the risk group read (its insight uses the same list)
            var g5 = Months(start, end).Select(m =>
            {
                var r = risk.Resolved.Where(x => MonthKey(x.CreatedAt) == MonthKey(m)).Select(x => (x.ResolvedAt - x.CreatedAt).TotalDays).ToList();
                return new MonthAverage(MonthKey(m), r.Count == 0 ? null : Math.Round((decimal)r.Average(), 1), r.Count);
            }).ToList();

            // Graph 6 from the one risk read: At risk and Lost today, the most valuable first (the read's order).
            // Store-wide invariant: LifetimeValue, Segment, DaysSinceLast come from vw_CustomerRisk across ALL branches.
            var flagged = risk.Rows.Where(r => r.Segment == RiskSegments.AtRisk || r.Segment == RiskSegments.Lost)
                .Select(r => new RiskPoint(r.CustomerId, r.Name, r.DaysSinceLast, r.LifetimeValue, r.Segment, r.CycleDays)).ToList();
            var g6 = Bands.Select(b =>
            {
                var inBand = flagged.Where(x => x.LifetimeValue >= b.Min && x.LifetimeValue < b.Max).ToList();
                return new BandRow(b.Key, b.Label, inBand.Count, inBand.Sum(x => x.LifetimeValue),
                    inBand.Count(x => x.Segment == RiskSegments.AtRisk), inBand.Count(x => x.Segment == RiskSegments.Lost),
                    b.Min, b.Max >= NoCeiling ? null : b.Max);
            }).ToList();
            var graphs = new BiGraphs(g.ReturningVsNew, g.InquiryTopics, g.ComplaintTypes, g.RetentionOutcomes, g5,
                settings.ComplaintTimeLimitDays, g6, flagged, GraphTitles, Array.Empty<GraphNote>());

            // the three insight counts that depend on a graph's top entry, one per context, at the same time
            var topCategory = g.InquiryTopics.FirstOrDefault();
            var topType = g.ComplaintTypes.FirstOrDefault();
            var askedTask = topCategory == null ? Task.FromResult<(string? Name, int N)>((null, 0)) : MostAskedAsync(kpiDb, start, until, topCategory.Id, branchId, ct);
            var openTask = topCategory == null ? Task.FromResult(0) : OpenInCategoryAsync(graphDb, topCategory.Id, settings, branchId, ct);
            var peopleTask = topType == null ? Task.FromResult(0) : PeopleAsync(riskDb, start, until, topType.Id, branchId, ct);
            await Task.WhenAll(askedTask, openTask, peopleTask);
            var asked = await askedTask;

            var segments = risk.Rows.GroupBy(r => r.Segment).ToDictionary(x => x.Key, x => x.Count());
            int seg(string s) => segments.TryGetValue(s, out var n) ? n : 0;
            var facts = new BiFacts(risk.AskedNeverBought, seg(RiskSegments.AtRisk), asked.Name, asked.N, await openTask, await peopleTask,
                risk.PastLimit, risk.DuePast, risk.Resolved, risk.Rows);
            var notes = BiInsights.Notes(graphs, settings, facts)
                .Select(n => n with { ChartType = ChartTypes[n.Number - 1] }).ToList();
            var kpis = Kpis(await kpiTask, seg(RiskSegments.New) + seg(RiskSegments.Active), seg(RiskSegments.AtRisk));
            return new BiSummary(store, start, end, prevStart, prevEnd, kpis, graphs with { Notes = notes });
        }

        // ---------- KPIs ----------

        private sealed record KpiCounts(int Rep, int Buyers, int PrevRep, int PrevBuyers, int Conv, int Inq, int PrevConv, int PrevInq,
            int Res, int Cmp, int PrevRes, int PrevCmp, int RSum, int RCount, int PrSum, int PrCount, int Ret, int Outc, int PrevRet, int PrevOutc);

        /// <summary>Minimum previous-period denominator required before showing a period-over-period change (revision task 7.2).</summary>
        public const int MinPreviousBase = 30;

        /// <summary>
        /// Five statements, each covering both periods: the previous period runs from prevStart up to start, the current one from
        /// start up to until, so one range [prevStart, until) holds both and a CASE on the date splits them.
        /// Repeat customer rate follows Decision 10: buyers with >=1 receipt in the period who have >=2 store-wide receipts on or
        /// before the period's end, divided by buyers with >=1 receipt in the period (previous period uses its own window).
        /// </summary>
        private static async Task<KpiCounts> KpisAsync(TenantCrmDbContext db, DateTime start, DateTime until, DateTime prevStart, DateTime prevEnd,
            int? branchId, CancellationToken ct)
        {
            var startDate = start.Date;
            var endDate = until.AddDays(-1).Date;
            var prevStartDate = prevStart.Date;
            var prevLast = prevEnd.Date;
            var perCustomer = await Aperture.Infrastructure.Repositories.SharedQueryHelpers.SaleRows(db, null, endDate, status: SaleStatus.Recorded)
                .GroupBy(r => r.CustomerId)
                .Select(x => new
                {
                    TotalUpToEnd = x.Count(),
                    TotalUpToPrevEnd = x.Count(r => r.PurchaseDate <= prevLast),
                    InPeriod = x.Any(r => r.PurchaseDate >= startDate && r.PurchaseDate <= endDate && (branchId == null || r.BranchId == branchId.Value)),
                    InPrevPeriod = x.Any(r => r.PurchaseDate >= prevStartDate && r.PurchaseDate <= prevLast && (branchId == null || r.BranchId == branchId.Value))
                })
                .ToListAsync(ct);

            var inq = await db.Inquiries.AsNoTracking()
                .Where(x => (branchId == null || x.BranchId == branchId.Value) && x.CreatedAt >= prevStart && x.CreatedAt < until).GroupBy(x => 1)
                .Select(x => new
                {
                    Conv = x.Count(i => i.CreatedAt >= start && i.Status == InquiryStatus.Converted),
                    All = x.Count(i => i.CreatedAt >= start),
                    PrevConv = x.Count(i => i.CreatedAt < start && i.Status == InquiryStatus.Converted),
                    PrevAll = x.Count(i => i.CreatedAt < start)
                }).FirstOrDefaultAsync(ct);

            var cmp = await db.Complaints.AsNoTracking()
                .Where(x => (branchId == null || x.BranchId == branchId.Value) && x.CreatedAt >= prevStart && x.CreatedAt < until).GroupBy(x => 1)
                .Select(x => new
                {
                    Res = x.Count(c => c.CreatedAt >= start && c.Status == ComplaintStatus.Resolved),
                    All = x.Count(c => c.CreatedAt >= start),
                    PrevRes = x.Count(c => c.CreatedAt < start && c.Status == ComplaintStatus.Resolved),
                    PrevAll = x.Count(c => c.CreatedAt < start)
                }).FirstOrDefaultAsync(ct);

            var rating = await db.Feedback.AsNoTracking()
                .Where(x => (branchId == null || x.BranchId == branchId.Value) && x.CreatedAt >= prevStart && x.CreatedAt < until).GroupBy(x => 1)
                .Select(x => new
                {
                    Sum = x.Sum(f => f.CreatedAt >= start ? (int)f.Rating : 0),
                    N = x.Count(f => f.CreatedAt >= start),
                    PrevSum = x.Sum(f => f.CreatedAt < start ? (int)f.Rating : 0),
                    PrevN = x.Count(f => f.CreatedAt < start)
                }).FirstOrDefaultAsync(ct);

            var ret = await db.RetentionActions.AsNoTracking()
                .Where(x => (branchId == null || x.BranchId == branchId.Value) && x.OutcomeAt >= prevStart && x.OutcomeAt < until).GroupBy(x => 1)
                .Select(x => new
                {
                    Ret = x.Count(a => a.OutcomeAt >= start && a.Status == RetentionStatus.Retained),
                    Outc = x.Count(a => a.OutcomeAt >= start && a.Status != RetentionStatus.Pending),
                    PrevRet = x.Count(a => a.OutcomeAt < start && a.Status == RetentionStatus.Retained),
                    PrevOutc = x.Count(a => a.OutcomeAt < start && a.Status != RetentionStatus.Pending)
                }).FirstOrDefaultAsync(ct);

            return new KpiCounts(
                perCustomer.Count(c => c.InPeriod && c.TotalUpToEnd >= 2),
                perCustomer.Count(c => c.InPeriod),
                perCustomer.Count(c => c.InPrevPeriod && c.TotalUpToPrevEnd >= 2),
                perCustomer.Count(c => c.InPrevPeriod),
                inq?.Conv ?? 0, inq?.All ?? 0, inq?.PrevConv ?? 0, inq?.PrevAll ?? 0,
                cmp?.Res ?? 0, cmp?.All ?? 0, cmp?.PrevRes ?? 0, cmp?.PrevAll ?? 0,
                rating?.Sum ?? 0, rating?.N ?? 0, rating?.PrevSum ?? 0, rating?.PrevN ?? 0,
                ret?.Ret ?? 0, ret?.Outc ?? 0, ret?.PrevRet ?? 0, ret?.PrevOutc ?? 0);
        }

        private static List<Kpi> Kpis(KpiCounts k, int activeNow, int atRiskNow)
        {
            static decimal? Pct(int n, int d) => d == 0 ? null : Math.Round(100m * n / d, 1);
            static decimal? Avg(int sum, int n) => n == 0 ? null : Math.Round((decimal)sum / n, 1);
            static Kpi PeriodKpi(string name, string unit, decimal? value, decimal? prevValue, int num, int den, int prevNum, int prevDen, string def)
            {
                var shown = prevDen >= MinPreviousBase;
                return new Kpi(name, unit, value, shown ? prevValue : null, num, den, prevNum, prevDen, false, def,
                    PreviousBase: prevDen, ChangeShown: shown);
            }
            return new List<Kpi>
            {
                new("Active customers", "count", activeNow, null, activeNow, null, null, null, true,
                    "Customers whose segment is New or Active today", PreviousBase: null, ChangeShown: false),
                PeriodKpi("Repeat customer rate", "percent", Pct(k.Rep, k.Buyers), Pct(k.PrevRep, k.PrevBuyers), k.Rep, k.Buyers, k.PrevRep, k.PrevBuyers,
                    "Buyers in the period who have 2+ receipts up to the period's end ÷ buyers in the period"),
                PeriodKpi("Inquiry conversion", "percent", Pct(k.Conv, k.Inq), Pct(k.PrevConv, k.PrevInq), k.Conv, k.Inq, k.PrevConv, k.PrevInq,
                    "Inquiries created in the period that are Converted ÷ inquiries created in the period"),
                PeriodKpi("Complaint resolution", "percent", Pct(k.Res, k.Cmp), Pct(k.PrevRes, k.PrevCmp), k.Res, k.Cmp, k.PrevRes, k.PrevCmp,
                    "Complaints created in the period that are Resolved ÷ complaints created in the period"),
                PeriodKpi("Average rating", "rating", Avg(k.RSum, k.RCount), Avg(k.PrSum, k.PrCount), k.RSum, k.RCount, k.PrSum, k.PrCount,
                    "Average of the feedback ratings in the period (sum ÷ count)"),
                new("At-risk customers", "count", atRiskNow, null, atRiskNow, null, null, null, true,
                    "Customers whose segment is At risk today", PreviousBase: null, ChangeShown: false),
                PeriodKpi("Retention success", "percent", Pct(k.Ret, k.Outc), Pct(k.PrevRet, k.PrevOutc), k.Ret, k.Outc, k.PrevRet, k.PrevOutc,
                    "Retained ÷ retention actions given an outcome in the period"),
            };
        }

        // ---------- graphs 1 to 5 ----------

        /// <summary>The first day of each month the period touches.</summary>
        private static List<DateTime> Months(DateTime start, DateTime end)
        {
            var months = new List<DateTime>();
            for (var m = new DateTime(start.Year, start.Month, 1); m <= end; m = m.AddMonths(1)) months.Add(m);
            return months;
        }

        private sealed record GraphParts(List<MonthSplit> ReturningVsNew, List<LabelCount> InquiryTopics, List<LabelCount> ComplaintTypes,
            List<OutcomeRow> RetentionOutcomes);

        private static async Task<GraphParts> GraphsAsync(TenantCrmDbContext db, DateTime start, DateTime end, DateTime until,
            int? branchId, CancellationToken ct)
        {
            var months = Months(start, end);

            // Graph 1: each receipt in the period is New when it falls on the customer's first-ever store-wide receipt day, else Returning
            var receipts = await ReceiptsAsync(db, start, end, branchId, ct);
            var g1 = months.Select(m => new MonthSplit(MonthKey(m),
                receipts.Count(r => MonthKey(r.Date) == MonthKey(m) && r.IsNew), receipts.Count(r => MonthKey(r.Date) == MonthKey(m) && !r.IsNew))).ToList();

            var g2 = await InquiryTopicsAsync(db, start, until, branchId, ct);

            var g3 = await db.Complaints.AsNoTracking()
                .Where(x => (branchId == null || x.BranchId == branchId.Value) && x.CreatedAt >= start && x.CreatedAt < until)
                .GroupBy(x => new { x.ComplaintTypeId, x.ComplaintType!.Name })
                .Select(x => new LabelCount(x.Key.Name, x.Count(), x.Key.ComplaintTypeId)).ToListAsync(ct);
            g3 = g3.OrderByDescending(x => x.Count).ThenBy(x => x.Label).ToList();

            // Graph 4: outcomes recorded in the period, by action type, the best share of Retained first
            var outcomes = await db.RetentionActions.AsNoTracking()
                .Where(x => (branchId == null || x.BranchId == branchId.Value) && x.OutcomeAt >= start && x.OutcomeAt < until && x.Status != RetentionStatus.Pending)
                .GroupBy(x => new { x.ActionTypeId, x.ActionType!.Name, x.Status })
                .Select(x => new { x.Key.ActionTypeId, x.Key.Name, x.Key.Status, N = x.Count() }).ToListAsync(ct);
            var g4 = outcomes.GroupBy(x => new { x.ActionTypeId, x.Name })
                .Select(x => new OutcomeRow(x.Key.ActionTypeId, x.Key.Name,
                    x.Where(o => o.Status == RetentionStatus.Retained).Sum(o => o.N),
                    x.Where(o => o.Status == RetentionStatus.NoResponse).Sum(o => o.N),
                    x.Where(o => o.Status == RetentionStatus.Lost).Sum(o => o.N)))
                .OrderByDescending(r => r.Total == 0 ? 0 : (double)r.Retained / r.Total).ThenByDescending(r => r.Total).ToList();

            return new GraphParts(g1, g2, g3, g4);
        }

        // ---------- risk: vw_CustomerRisk once, Graph 5's complaints and the counts that need no graph ----------

        private sealed record RiskParts(List<BiRiskEntry> Rows, List<ResolvedComplaint> Resolved, int AskedNeverBought, int PastLimit, int DuePast);

        private static async Task<RiskParts> RiskAsync(TenantCrmDbContext db, DateTime start, DateTime until, TenantSetting settings,
            int? branchId, CancellationToken ct)
        {
            var rows = await (from r in db.CustomerRisk.AsNoTracking()
                              join c in db.Customers.AsNoTracking() on r.CustomerId equals c.CustomerId
                              where branchId == null || c.BranchId == branchId.Value
                              orderby r.LifetimeValue descending, c.CustomerName
                              select new BiRiskEntry(r.CustomerId, c.CustomerName, r.DaysSinceLast, r.LifetimeValue, r.Segment, r.ExpectedCycleDays,
                                  db.RetentionActions.Any(a => a.CustomerId == r.CustomerId && a.Status == RetentionStatus.Pending)))
                .ToListAsync(ct);

            var resolved = await db.Complaints.AsNoTracking()
                .Where(x => (branchId == null || x.BranchId == branchId.Value) && x.CreatedAt >= start && x.CreatedAt < until && x.ResolvedAt != null)
                .Select(x => new ResolvedComplaint(x.ComplaintType!.Name, x.CreatedAt, x.ResolvedAt!.Value)).ToListAsync(ct);

            var askedNeverBought = await db.Customers.AsNoTracking().CountAsync(c => c.IsActive
                && db.Inquiries.Any(i => i.CustomerId == c.CustomerId && (branchId == null || i.BranchId == branchId.Value) && i.CreatedAt >= start && i.CreatedAt < until)
                && !db.Purchases.Any(p => p.CustomerId == c.CustomerId && !p.IsVoided), ct);

            var overdueBefore = StoreClock.Now.AddDays(-settings.ComplaintTimeLimitDays);
            var pastLimit = await db.Complaints.AsNoTracking()
                .CountAsync(c => (branchId == null || c.BranchId == branchId.Value) && c.Status != ComplaintStatus.Resolved && c.CreatedAt < overdueBefore, ct);

            var today = StoreClock.Today;
            var duePast = await db.RetentionActions.AsNoTracking()
                .CountAsync(a => (branchId == null || a.BranchId == branchId.Value) && a.Status == RetentionStatus.Pending && a.DueDate < today, ct);

            return new RiskParts(rows, resolved, askedNeverBought, pastLimit, duePast);
        }

        // ---------- insight counts that need a graph's top entry ----------

        private static async Task<(string? Name, int N)> MostAskedAsync(TenantCrmDbContext db, DateTime start, DateTime until, int? categoryId,
            int? branchId, CancellationToken ct)
        {
            var asked = await db.Inquiries.AsNoTracking()
                .Where(i => (branchId == null || i.BranchId == branchId.Value) && i.CreatedAt >= start && i.CreatedAt < until && i.CategoryId == categoryId && i.ProductId != null)
                .GroupBy(i => i.Product!.ProductName).Select(x => new { Name = x.Key, N = x.Count() })
                .OrderByDescending(x => x.N).FirstOrDefaultAsync(ct);
            return asked == null ? (null, 0) : (asked.Name, asked.N);
        }

        private static Task<int> OpenInCategoryAsync(TenantCrmDbContext db, int? categoryId, TenantSetting settings, int? branchId, CancellationToken ct)
        {
            var stale = StoreClock.Now.AddDays(-settings.InquiryFollowUpDays);
            return db.Inquiries.AsNoTracking().CountAsync(i => (branchId == null || i.BranchId == branchId.Value) && i.CategoryId == categoryId && i.Status == InquiryStatus.Open && i.CreatedAt < stale, ct);
        }

        private static Task<int> PeopleAsync(TenantCrmDbContext db, DateTime start, DateTime until, int? typeId, int? branchId, CancellationToken ct) =>
            db.Complaints.AsNoTracking()
                .Where(c => (branchId == null || c.BranchId == branchId.Value) && c.CreatedAt >= start && c.CreatedAt < until && c.ComplaintTypeId == typeId)
                .Select(c => c.CustomerId).Distinct().CountAsync(ct);
    }
}
