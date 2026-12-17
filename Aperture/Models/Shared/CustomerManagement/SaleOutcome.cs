using Aperture_CRM.Models.AdminClient.StoreAdministration;
using Aperture_CRM.Models.Manager.ReportsAndAnalytics;
using Aperture_CRM.Models.Shared.Auth;
using Aperture_CRM.Models.Shared.Common;
using Aperture_CRM.Models.Shared.FollowUps;
using Aperture_CRM.Models.Shared.Home;
using Aperture_CRM.Models.Shared.MessageStaff;
using Aperture_CRM.Models.Shared.ReportsAndAnalytics;
using Aperture_CRM.Models.Shared.Sync;
using Aperture_CRM.Models.SuperAdmin.PlatformAdministration;
namespace Aperture_CRM.Models.Shared.CustomerManagement
{
    /// <summary>What saving a sale did: saved online, kept on this computer (Queued), or sent again from Sync issues (Resent).</summary>
    public sealed class SaleOutcome
    {
        public string Message { get; set; }
        public bool Queued { get; set; }
        public bool Resent { get; set; }
    }
}
