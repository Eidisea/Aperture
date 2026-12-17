using System;
using System.Collections.Generic;
using Aperture_CRM.Models.AdminClient.StoreAdministration;
using Aperture_CRM.Models.Manager.ReportsAndAnalytics;
using Aperture_CRM.Models.Shared.Auth;
using Aperture_CRM.Models.Shared.Common;
using Aperture_CRM.Models.Shared.MessageStaff;
using Aperture_CRM.Models.SuperAdmin.PlatformAdministration;

namespace Aperture_CRM.Models.Shared.ReportsAndAnalytics
{
    /// <summary>GET /tenant/bi/summary (Lab 2, Phase 13): the 7 KPIs and the data of the 6 graphs.</summary>
    public sealed class BiSummary
    {
        public string Store { get; set; }
        public DateTime From { get; set; }
        public DateTime To { get; set; }
        public DateTime PreviousFrom { get; set; }
        public DateTime PreviousTo { get; set; }
        public List<BiKpi> Kpis { get; set; } = new List<BiKpi>();
        public BiGraphs Graphs { get; set; } = new BiGraphs();
    }

    /// <summary>GET /tenant/reports/bi/preview (Lab 2, Phase 14): what the BI PDF will contain.</summary>
    public sealed class BiReportPreview
    {
        public DateTime From { get; set; }
        public DateTime To { get; set; }
        public int Kpis { get; set; }
        public int Graphs { get; set; }
        public int AtRisk { get; set; }
        public int Lost { get; set; }
        public int Actions { get; set; }
    }

    public sealed class BiKpi
    {
        public string Name { get; set; }
        public string Unit { get; set; }          // count, percent, rating
        public decimal? Value { get; set; }
        public decimal? Previous { get; set; }
        public int? Numerator { get; set; }
        public int? Denominator { get; set; }
        public bool AsOfToday { get; set; }
        public string Definition { get; set; }
        /// <summary>The previous period's denominator; under 30 the change isn't shown (Phase 7, Task 7.2).</summary>
        public int? PreviousBase { get; set; }
        public bool ChangeShown { get; set; } = true;
        public MetricEvidenceView Evidence { get; set; }
    }

    /// <summary>Final round P7 / Phase E: semantic metric catalog entry served on every KPI & graph.</summary>
    public sealed class MetricDefinitionView
    {
        public string Key { get; set; }
        public string Name { get; set; }
        public string Kind { get; set; }
        public string Question { get; set; }
        public string WhyChosen { get; set; }
        public string Decision { get; set; }
        public string Reading { get; set; }
        public string Formula { get; set; }
        public List<string> Sources { get; set; } = new List<string>();
        public List<string> Filters { get; set; } = new List<string>();
        public string Grain { get; set; }
        public int MinSample { get; set; }
        public string Method { get; set; }
    }

    public sealed class ExclusionCountView
    {
        public string Reason { get; set; }
        public int Count { get; set; }
    }

    public sealed class MetricEvidenceView
    {
        public MetricDefinitionView Definition { get; set; }
        public DateTime From { get; set; }
        public DateTime To { get; set; }
        public DateTime ReadAt { get; set; }
        public int? Counted { get; set; }
        public List<ExclusionCountView> Excluded { get; set; } = new List<ExclusionCountView>();
        public bool LowSample { get; set; }
        public string SampleNote { get; set; }
        public string RecordsRoute { get; set; }
    }

    /// <summary>The final six graphs (Revisions R2), each with its note (Revisions R3).</summary>
    public sealed class BiGraphs
    {
        public List<BiMonthSplit> ReturningVsNew { get; set; } = new List<BiMonthSplit>();      // Graph 1
        public List<BiLabelCount> InquiryTopics { get; set; } = new List<BiLabelCount>();       // Graph 2
        public List<BiLabelCount> ComplaintTypes { get; set; } = new List<BiLabelCount>();      // Graph 3
        public List<BiOutcomeRow> RetentionOutcomes { get; set; } = new List<BiOutcomeRow>();   // Graph 4
        public List<BiMonthAverage> ResolutionSpeed { get; set; } = new List<BiMonthAverage>(); // Graph 5
        public int ComplaintTimeLimitDays { get; set; }
        public List<BiBandRow> ValueAtRisk { get; set; } = new List<BiBandRow>();               // Graph 6, today: the bands
        public List<BiRiskPoint> ValuePoints { get; set; } = new List<BiRiskPoint>();           // Graph 6, today: one dot per customer (R5)
        public List<string> Titles { get; set; } = new List<string>();
        public List<BiGraphNote> Notes { get; set; } = new List<BiGraphNote>();
    }

    /// <summary>Graph 1: receipts in one month from new customers (their first-ever receipt) and returning ones.</summary>
    public sealed class BiMonthSplit
    {
        public string Month { get; set; }   // yyyy-MM
        public int New { get; set; }
        public int Returning { get; set; }
        public int Total => New + Returning;
    }

    public sealed class BiLabelCount
    {
        public string Label { get; set; }
        public int Count { get; set; }
        public int? Id { get; set; }
    }

    /// <summary>Graph 4: the outcomes recorded in the period for one action type.</summary>
    public sealed class BiOutcomeRow
    {
        public int ActionTypeId { get; set; }
        public string Label { get; set; }
        public int Retained { get; set; }
        public int NoResponse { get; set; }
        public int Lost { get; set; }
        public int Total => Retained + NoResponse + Lost;
    }

    public sealed class BiMonthAverage
    {
        public string Month { get; set; }
        public decimal? Average { get; set; }
        public int Count { get; set; }
    }

    /// <summary>Graph 6: customers At risk or Lost today in one lifetime-value band.</summary>
    public sealed class BiBandRow
    {
        public string Key { get; set; }   // b1 (top) to b4
        public string Label { get; set; }
        public int Customers { get; set; }
        public decimal Value { get; set; }
        public int AtRisk { get; set; }
        public int Lost { get; set; }
        public decimal Min { get; set; }      // Revisions R5: the band's range (no Max for the top band)
        public decimal? Max { get; set; }
    }

    /// <summary>Revisions R3: what a graph shows, how to read it, the rule-based insight and 1 to 3 suggestions.</summary>
    public sealed class BiGraphNote
    {
        public int Number { get; set; }
        public string Title { get; set; }
        public string Description { get; set; }
        public string HowToRead { get; set; }
        public string Insight { get; set; }
        public List<string> Suggestions { get; set; } = new List<string>();
        public string ChartType { get; set; }   // Revisions R5: stackedArea, doughnut, hbar, heatmap, line or scatter
        public MetricEvidenceView Evidence { get; set; }
    }

    /// <summary>Graph 6's dot (Revisions R5): one customer At risk or Lost today.</summary>
    public sealed class BiRiskPoint
    {
        public int CustomerId { get; set; }
        public string Name { get; set; }
        public int DaysSinceLast { get; set; }
        public decimal LifetimeValue { get; set; }
        public string Segment { get; set; }
        public decimal CycleDays { get; set; }   // how often they usually buy
    }

    /// <summary>GET /tenant/bi/graphs/{n}/records: the rows behind one point or bar; Total equals the graph's number.</summary>
    public sealed class BiRecordsPage
    {
        public int Graph { get; set; }
        public string Key { get; set; }
        public string Label { get; set; }
        public string Kind { get; set; }         // sale, inquiry, complaint, action, customer
        public string SourceText { get; set; }
        public int Total { get; set; }
        public List<BiRecord> Items { get; set; } = new List<BiRecord>();
    }

    public sealed class BiRecord
    {
        public int Id { get; set; }
        public string Ref { get; set; }          // receipt no, product, priority, action type or type name
        public DateTime? Date { get; set; }
        public int? CustomerId { get; set; }
        public string CustomerName { get; set; }
        public string Detail { get; set; }
        public decimal? Value { get; set; }      // sale total, days to resolve, or lifetime value
        public string Status { get; set; }
    }
}
