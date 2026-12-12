namespace Aperture.Domain.Models.Home
{
    /// <summary>Home's numbers that are plain counts (scoped by branch when set), plus the anchor branch name.</summary>
    public sealed record HomeCounts(int OpenComplaints, int WaitingForStock, int NewThisMonth, int NewLastMonth, string? BranchName = null);

    public sealed record HomeNumbers(
        decimal SalesThisMonth, decimal SalesLastMonth,
        int NewThisMonth, int NewLastMonth,
        int OpenComplaints, int WaitingForStock);

    public sealed record HomeTodaySales(
        List<Aperture.Domain.Models.Sales.SaleSummary> Items, int Total, decimal TotalAmount);

    public sealed record HomeResponse(
        HomeNumbers? Numbers,
        Aperture.Domain.Models.FollowUps.FollowUpPage? Needs,
        HomeTodaySales? TodaySales,
        Aperture.Domain.Models.FollowUps.FollowUpPage Counts,
        int? BranchId,
        string BranchName);
}
