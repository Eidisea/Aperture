using Aperture_CRM.Models.Manager.ReportsAndAnalytics;
using Aperture_CRM.Models.Shared.Auth;
using Aperture_CRM.Models.Shared.Common;
using Aperture_CRM.Models.Shared.CustomerManagement;
using Aperture_CRM.Models.Shared.FollowUps;
using Aperture_CRM.Models.Shared.Home;
using Aperture_CRM.Models.Shared.MessageStaff;
using Aperture_CRM.Models.Shared.ReportsAndAnalytics;
using Aperture_CRM.Models.Shared.Sync;
using Aperture_CRM.Models.SuperAdmin.PlatformAdministration;
namespace Aperture_CRM.Models.AdminClient.StoreAdministration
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
