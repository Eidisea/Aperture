namespace Aperture.Domain.Models.Bi
{
    /// <summary>One KPI tile: the value in the period and in the previous period of the same length, with the counts behind both.</summary>
    public sealed record Kpi(string Name, string Unit, decimal? Value, decimal? Previous, int? Numerator, int? Denominator,
        int? PreviousNumerator, int? PreviousDenominator, bool AsOfToday, string Definition,
        int? PreviousBase = null, bool ChangeShown = true,
        // final round P7 (additive): the catalog entry and this run's facts
        MetricEvidence? Evidence = null);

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
        decimal Min = 0, decimal? Max = null);

    /// <summary>What a graph shows, how to read it, and the rule-based insight with 1 to 3 suggestions (Revisions R3).</summary>
    public sealed record GraphNote(int Number, string Title, string Description, string HowToRead, string Insight, IReadOnlyList<string> Suggestions,
        string ChartType = "", MetricEvidence? Evidence = null);

    /// <summary>Graph 6's dots (Revisions R5): one customer At risk or Lost today.</summary>
    public sealed record RiskPoint(int CustomerId, string Name, int DaysSinceLast, decimal LifetimeValue, string Segment, decimal CycleDays);

    /// <summary>The dashboard in one call: 7 KPIs and the data of the 6 graphs, with their notes.</summary>
    public sealed record BiSummary(string Store, DateTime From, DateTime To, DateTime PreviousFrom, DateTime PreviousTo,
        IReadOnlyList<Kpi> Kpis, BiGraphs Graphs);

    public sealed record BiGraphs(
        IReadOnlyList<MonthSplit> ReturningVsNew,
        IReadOnlyList<LabelCount> InquiryTopics,
        IReadOnlyList<LabelCount> ComplaintTypes,
        IReadOnlyList<OutcomeRow> RetentionOutcomes,
        IReadOnlyList<MonthAverage> ResolutionSpeed,
        int ComplaintTimeLimitDays,
        IReadOnlyList<BandRow> ValueAtRisk,
        IReadOnlyList<RiskPoint> ValuePoints,
        IReadOnlyList<string> Titles,
        IReadOnlyList<GraphNote> Notes);

    /// <summary>One row behind a graph's number: a receipt, an inquiry, a complaint, a retention action or a customer.</summary>
    public sealed record BiRecord(int Id, string? Ref, DateTime? Date, int? CustomerId, string? CustomerName, string Detail, decimal? Value, string? Status);

    /// <summary>GET /bi/graphs/{n}/records (Revisions R3): the rows behind one point, bar or slice.</summary>
    public sealed record BiRecordsPage(int Graph, string Key, string Label, string Kind, string SourceText, int Total, IReadOnlyList<BiRecord> Items);

    public sealed record ReceiptRow(string ReceiptNo, DateTime Date, int CustomerId, bool IsNew);

    public sealed record BiRiskEntry(int CustomerId, string Name, int DaysSinceLast, decimal LifetimeValue, string Segment, decimal CycleDays,
        bool HasPendingAction);

    public sealed record ResolvedComplaint(string TypeName, DateTime CreatedAt, DateTime ResolvedAt);

    public sealed record BiFacts(
        int AskedNeverBought,
        int AtRiskNow,
        string? MostAskedItem,
        int MostAskedCount,
        int OpenInTopCategory,
        int PeopleInTopType,
        int PastLimit,
        int DuePast,
        IReadOnlyList<ResolvedComplaint> Resolved,
        IReadOnlyList<BiRiskEntry> Risk);

    public sealed record BiKpiCounts(
        int Rep, int Buyers, int PrevRep, int PrevBuyers,
        int Conv, int Inq, int PrevConv, int PrevInq,
        int Res, int Cmp, int PrevRes, int PrevCmp,
        int RSum, int RCount, int PrSum, int PrCount,
        int Ret, int Outc, int PrevRet, int PrevOutc);

    public sealed record BiLoadedData(
        BiKpiCounts KpiCounts,
        List<MonthSplit> ReturningVsNew,
        List<LabelCount> InquiryTopics,
        List<LabelCount> ComplaintTypes,
        List<OutcomeRow> RetentionOutcomes,
        List<MonthAverage> ResolutionSpeed,
        List<BandRow> ValueAtRisk,
        List<RiskPoint> ValuePoints,
        int ActiveNow,
        int AtRiskNow,
        Aperture.Domain.Entities.TenantSetting Settings,
        BiFacts Facts,
        BiExclusions? Exclusions = null);
}
