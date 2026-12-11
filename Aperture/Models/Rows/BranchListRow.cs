namespace Aperture_CRM.Models.Rows
{
    /// <summary>A row of the Branches tab (Users &amp; Branches, Premium).</summary>
    public sealed class BranchListRow
    {
        public string BranchName { get; set; }
        public string Address { get; set; }
        public int Users { get; set; }
        public string Status { get; set; }
        public BranchView Branch { get; set; }
    }
}
