using System.Globalization;
using System.Security.Claims;
using Aperture.Api.Auth;
using static Aperture.Api.Services.TenantApi;

namespace Aperture.Api.Services
{
    /// <summary>
    /// UC-06 BI summary &amp; drill-down: pure KPI/insight/band rules here; parallel 3-context queries live in IBiRepository.
    /// </summary>
    public sealed class BiService
    {
        public static readonly string[] ChartTypes = Aperture.Charts.BiChartKit.Types;

        public static readonly string[] GraphTitles =
        {
            "Are we keeping the customers we win?", "What are customers asking about?", "Where do we let customers down?",
            "Which retention actions work?", "Are complaints handled fast enough?", "How much customer value is at risk?"
        };

        public const decimal NoCeiling = 1_000_000_000_000m;
        public const int MinPreviousBase = 30;

        public static readonly (string Key, string Label, decimal Min, decimal Max)[] Bands =
        {
            ("b1", "₱150k and up", 150000m, NoCeiling), ("b2", "₱75k to 150k", 75000m, 150000m),
            ("b3", "₱30k to 75k", 30000m, 75000m), ("b4", "Under ₱30k", 0m, 30000m)
        };

        public static readonly CultureInfo En = CultureInfo.InvariantCulture;
        public static string MonthKey(DateTime d) => d.ToString("yyyy-MM", En);

        public static (DateTime Start, DateTime End, IResult? Error) Period(DateTime? from, DateTime? to) =>
            DateRangeMonths(from, to, 12);

        public static List<Aperture.Charts.Slice> TopicSlices(IReadOnlyList<LabelCount> topics) =>
            Aperture.Charts.BiChartKit.GroupSlices(topics.Select(t => t.Id == null ? "none" : t.Id.Value.ToString(En)).ToList(),
                topics.Select(t => t.Label).ToList(), topics.Select(t => (double)t.Count).ToList());

        private readonly IBiRepository _repo;
        private readonly IBranchRepository _branches;

        public BiService(IBiRepository repo, IBranchRepository branches)
        {
            _repo = repo;
            _branches = branches;
        }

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
                if (branchId.Value <= 0 || !await _branches.ExistsAsync(u.RequireCompanyId(), branchId.Value, ct))
                    return FieldError("branchId", "The selected branch was not found.");
                scopeBranch = branchId.Value;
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

            static (List<int> Ids, bool IncludeNone, List<string> Names)? ResolveOther(IReadOnlyList<LabelCount> topics)
            {
                var other = TopicSlices(topics).FirstOrDefault(s => s.IsOther);
                if (other == null) return null;
                var ids = other.Members.Where(m => m != "none").Select(int.Parse).ToList();
                var none = other.Members.Contains("none");
                var names = topics.Where(t => other.Members.Contains(t.Id == null ? "none" : t.Id.Value.ToString(En))).Select(t => t.Label).ToList();
                return (ids, none, names);
            }

            var res = await _repo.GetGraphRecordsAsync(u.RequireCompanyId(), u.Actor(), n, key ?? "", start, end,
                branchId, page, size, Bands, NoCeiling, ResolveOther, ct);
            if (res.IsError) return ToErrorResult(res.Error!);
            return res.Value == null ? BadRequest($"Graph {n} has no part called '{key}'.") : Results.Ok(res.Value);
        }

        public Task<BiSummary> BuildAsync(ClaimsPrincipal user, DateTime start, DateTime end, int? branchId = null, CancellationToken ct = default) =>
            BuildAsync(user.RequireCompanyId(), user.GetCompanyName(), start, end, branchId, ct);

        public async Task<BiSummary> BuildAsync(int companyId, string store, DateTime start, DateTime end, int? branchId = null, CancellationToken ct = default)
        {
            var days = (end - start).Days + 1;
            var prevEnd = start.AddDays(-1);
            var prevStart = prevEnd.AddDays(-(days - 1));

            var loaded = (await _repo.LoadBiSummaryDataAsync(companyId, start, end, branchId, Bands, NoCeiling, ct)).Value!;
            var graphs = new BiGraphs(loaded.ReturningVsNew, loaded.InquiryTopics, loaded.ComplaintTypes, loaded.RetentionOutcomes,
                loaded.ResolutionSpeed, loaded.Settings.ComplaintTimeLimitDays, loaded.ValueAtRisk, loaded.ValuePoints,
                GraphTitles, Array.Empty<GraphNote>());
            var notes = BiInsights.Notes(graphs, loaded.Settings, loaded.Facts)
                .Select(n => n with { ChartType = ChartTypes[n.Number - 1] }).ToList();
            var kpis = Kpis(loaded.KpiCounts, loaded.ActiveNow, loaded.AtRiskNow);
            return new BiSummary(store, start, end, prevStart, prevEnd, kpis, graphs with { Notes = notes });
        }

        private static List<Kpi> Kpis(BiKpiCounts k, int activeNow, int atRiskNow)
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
    }
}
