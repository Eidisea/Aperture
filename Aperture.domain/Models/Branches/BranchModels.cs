namespace Aperture.Domain.Models.Branches
{
    public sealed record BranchSave(string? BranchName, string? Address, bool IsActive = true);

    public sealed record BranchView(int BranchId, string BranchName, string? Address, bool IsActive, int UserCount, bool IsMain);
}
