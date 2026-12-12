namespace Aperture.Domain.Models.Home
{
    /// <summary>Home's numbers that are plain counts (scoped by branch when set), plus the anchor branch name.</summary>
    public sealed record HomeCounts(int OpenComplaints, int WaitingForStock, int NewThisMonth, int NewLastMonth, string? BranchName = null);
}
