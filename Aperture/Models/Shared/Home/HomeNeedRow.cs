using Aperture_CRM.Models.AdminClient.StoreAdministration;
using Aperture_CRM.Models.Manager.ReportsAndAnalytics;
using Aperture_CRM.Models.Shared.Auth;
using Aperture_CRM.Models.Shared.Common;
using Aperture_CRM.Models.Shared.CustomerManagement;
using Aperture_CRM.Models.Shared.FollowUps;
using Aperture_CRM.Models.Shared.MessageStaff;
using Aperture_CRM.Models.Shared.ReportsAndAnalytics;
using Aperture_CRM.Models.Shared.Sync;
using Aperture_CRM.Models.SuperAdmin.PlatformAdministration;
namespace Aperture_CRM.Models.Shared.Home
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
