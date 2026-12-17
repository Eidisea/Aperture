namespace Aperture_CRM.Models.Rows
{
    /// <summary>A row of Tenants &amp; Subscriptions (Super Admin).</summary>
    public sealed class TenantListRow
    {
        public string CompanyName { get; set; }
        public string Code { get; set; }
        public string Plan { get; set; }
        public string Status { get; set; }
        public string Ends { get; set; }
        public string DaysLeft { get; set; }
        public int Users { get; set; }
        public TenantSummary Tenant { get; set; }
    }

    /// <summary>A row of the Overview's plan breakdown.</summary>
    public sealed class PlanRow
    {
        public string Plan { get; set; }
        public string Fee { get; set; }
        public int Tenants { get; set; }
        public int Active { get; set; }
        public string Revenue { get; set; }
        public string PlanCode { get; set; }
    }
}
