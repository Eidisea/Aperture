namespace Aperture.domain.entities
{
    /// <summary>Store branch (tenant database). Every store starts with Branch 1, "Main Branch".</summary>
    public class Branch
    {
        public const int MainBranchId = 1;

        public int BranchId { get; set; }

        public string BranchName { get; set; } = string.Empty;

        public string? Address { get; set; }

        public bool IsActive { get; set; } = true;
    }
}
