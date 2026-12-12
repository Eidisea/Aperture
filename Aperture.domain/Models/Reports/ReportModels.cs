namespace Aperture.Domain.Models.Reports
{
    public sealed record AtRiskRow(string Customer, string Segment, decimal LifetimeValue, string? Reasons);

    public sealed record ActionRow(DateTime CreatedAt, string Customer, string Action, string BasedOn, string Justification,
        string AssignedTo, string Status, string? OutcomeNotes, DateTime? OutcomeAt);
}
