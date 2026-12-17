using Aperture_CRM.Models.AdminClient.StoreAdministration;
using Aperture_CRM.Models.Manager.ReportsAndAnalytics;
using Aperture_CRM.Models.Shared.Auth;
using Aperture_CRM.Models.Shared.Common;
using Aperture_CRM.Models.Shared.CustomerManagement;
using Aperture_CRM.Models.Shared.FollowUps;
using Aperture_CRM.Models.Shared.Home;
using Aperture_CRM.Models.Shared.MessageStaff;
using Aperture_CRM.Models.Shared.ReportsAndAnalytics;
using Aperture_CRM.Models.Shared.Sync;
namespace Aperture_CRM.Models.SuperAdmin.PlatformAdministration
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
