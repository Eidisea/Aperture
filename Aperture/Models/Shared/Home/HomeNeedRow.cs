namespace Aperture_CRM.Models.Rows
{
    /// <summary>One row of Home's "Needs you today": who, what, its status, and the one action.</summary>
    public sealed class HomeNeedRow
    {
        public string CustomerName { get; set; }
        public string What { get; set; }
        public string Status { get; set; }
        public string Kind { get; set; }      // colors the pill ("complaint": Open is red)
        public string Action { get; set; }
        public int CustomerId { get; set; }
        public int RecordId { get; set; }
        public string Type { get; set; }      // complaint, ready, inquiry, setup-categories, setup-staff, user
    }
}
