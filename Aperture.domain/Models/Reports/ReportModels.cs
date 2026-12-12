namespace Aperture.Domain.Models.Reports
{
    public sealed record AtRiskRow(string Customer, string Segment, decimal LifetimeValue, string? Reasons);

    public sealed record ActionRow(DateTime CreatedAt, string Customer, string Action, string BasedOn, string Justification,
        string AssignedTo, string Status, string? OutcomeNotes, DateTime? OutcomeAt);

    public sealed record KeyCount(string Key, int Count);

    public sealed record OpenComplaintRow(int ComplaintId, string Customer, string Type, string Priority, string Status, DateTime CreatedAt, string Details);

    public sealed record OperationalSaleRow(DateTime PurchaseDate, string ReceiptNo, string CustomerName, string Items,
        string PaymentMethod, decimal Total, decimal RecordedTotal, string Status, bool Voided);

    public sealed record OperationalReportData(
        string BranchLabel,
        List<KeyCount> Inquiries,
        List<KeyCount> InquiriesByChannel,
        List<KeyCount> Complaints,
        List<int> FeedbackRatings,
        List<OpenComplaintRow> OpenComplaints,
        List<OperationalSaleRow> Sales);

    public sealed record OperationalPreviewResponse(DateTime From, DateTime To, int Interactions, int Sales, int VoidedSales, decimal SalesTotal, int OpenComplaints);

    public sealed record BiReportData(string BranchLabel, int? ScopeBranch, List<AtRiskRow> AtRisk, List<ActionRow> Actions);

    public sealed record BiPreviewResponse(DateTime From, DateTime To, int Kpis, int Graphs, int AtRisk, int Lost, int Actions);
}
