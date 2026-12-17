using Aperture_CRM.Services.Offline;
using Aperture_CRM.Models.AdminClient.StoreAdministration;
using Aperture_CRM.Models.Manager.ReportsAndAnalytics;
using Aperture_CRM.Models.Shared.Auth;
using Aperture_CRM.Models.Shared.Common;
using Aperture_CRM.Models.Shared.CustomerManagement;
using Aperture_CRM.Models.Shared.FollowUps;
using Aperture_CRM.Models.Shared.Home;
using Aperture_CRM.Models.Shared.MessageStaff;
using Aperture_CRM.Models.Shared.ReportsAndAnalytics;
using Aperture_CRM.Models.SuperAdmin.PlatformAdministration;

namespace Aperture_CRM.Models.Shared.Sync
{
    /// <summary>One record saved offline in Sync issues: when, what, the server's reason, and its Fix and Discard buttons.</summary>
    public sealed class SyncIssueRow
    {
        public OfflineRow Source { get; set; }
        public string Saved { get; set; }
        public string What { get; set; }
        public string Problem { get; set; }
        public string Fix { get; set; }
        public string Discard { get; set; }
    }
}
