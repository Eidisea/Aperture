namespace Aperture.Domain.Models.Bi
{
    /// <summary>
    /// Final round P7 (notes 4 and 7): one entry of the metric catalog. It defines a KPI or graph once: the question, why it
    /// was chosen, the decision it supports, the formula, sources, filters, grain, minimum sample and the named method.
    /// The dashboard, the drill-through and both PDF reports read the same entry, so they cannot disagree.
    /// </summary>
    public sealed record MetricDefinition(
        string Key,
        string Name,
        string Kind,
        string Question,
        string WhyChosen,
        string Decision,
        string Reading,
        string Formula,
        IReadOnlyList<string> Sources,
        IReadOnlyList<string> Filters,
        string Grain,
        int MinSample,
        string Method);

    /// <summary>Rows a measure deliberately leaves out, and why.</summary>
    public sealed record ExclusionCount(string Reason, int Count);

    /// <summary>
    /// The catalog entry plus this run's facts: period, when the data was read, rows counted, rows left out and why,
    /// whether the sample is too small to trust, and the route that lists the rows.
    /// </summary>
    public sealed record MetricEvidence(
        MetricDefinition Definition,
        DateTime From,
        DateTime To,
        DateTime ReadAt,
        int? Counted,
        IReadOnlyList<ExclusionCount> Excluded,
        bool LowSample,
        string? SampleNote,
        string RecordsRoute);

    /// <summary>Counts of rows the dashboard leaves out on purpose, read once per summary.</summary>
    public sealed record BiExclusions(int VoidedLines, int InactiveCustomers, int CustomersWithoutPurchase, int PendingActions,
        int OpenInquiries, int UnresolvedComplaints, int PromoSent = 0, int PromoConverted = 0, int ConversionWindowDays = 30);
}
