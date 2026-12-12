namespace Aperture.Domain.Entities
{
    /// <summary>
    /// Tenant-scoped directory of store staff (D2, LAB-REQUIREMENTS.md §6), mapped to dbo.Users.
    /// Mirrors MasterCrm.AspNetUsers for this company so every staff reference inside the tenant database
    /// has a real foreign key without breaking cross-database tenant isolation.
    /// </summary>
    public class TenantUser
    {
        public string UserId { get; set; } = string.Empty;
        public string Username { get; set; } = string.Empty;
        public string FullName { get; set; } = string.Empty;
        public string Role { get; set; } = string.Empty;
        public int BranchId { get; set; } = Branch.MainBranchId;
        public bool IsActive { get; set; } = true;
        public DateTime CreatedAt { get; set; }

        public Branch? Branch { get; set; }
    }
}
