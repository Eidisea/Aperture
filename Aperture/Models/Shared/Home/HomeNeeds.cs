using System.Collections.Generic;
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
    /// <summary>Home's "Needs you today" card: the rows shown, how many there are in all, and the sort and "more" lines.</summary>
    public sealed class HomeNeeds
    {
        public List<HomeNeedRow> Rows { get; set; }
        public int Total { get; set; }
        public string Sort { get; set; }
        public string More { get; set; }
    }
}
