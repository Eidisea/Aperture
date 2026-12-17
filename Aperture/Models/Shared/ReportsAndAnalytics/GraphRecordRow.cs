using Aperture_CRM.Models.AdminClient.StoreAdministration;
using Aperture_CRM.Models.Manager.ReportsAndAnalytics;
using Aperture_CRM.Models.Shared.Auth;
using Aperture_CRM.Models.Shared.Common;
using Aperture_CRM.Models.Shared.CustomerManagement;
using Aperture_CRM.Models.Shared.FollowUps;
using Aperture_CRM.Models.Shared.Home;
using Aperture_CRM.Models.Shared.MessageStaff;
using Aperture_CRM.Models.Shared.Sync;
using Aperture_CRM.Models.SuperAdmin.PlatformAdministration;
namespace Aperture_CRM.Models.Shared.ReportsAndAnalytics
{
    /// <summary>
    /// One record behind a graph's number (Revisions R3). The graph detail panel shows the columns its kind needs (a sale's
    /// OR number and total, a complaint's days, a customer's lifetime value); Source opens the record's own panel.
    /// </summary>
    public sealed class GraphRecordRow
    {
        public BiRecord Source { get; set; }
        public string Date { get; set; }
        public string Ref { get; set; }
        public string Customer { get; set; }
        public string Detail { get; set; }
        public decimal? Amount { get; set; }
        public string Days { get; set; }
        public string Status { get; set; }
    }
}
