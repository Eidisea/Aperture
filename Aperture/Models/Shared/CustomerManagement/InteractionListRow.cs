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
    /// <summary>An Interactions list row: date, type, customer, a one-line summary, status and who logged it.</summary>
    public sealed class InteractionListRow
    {
        public string Kind { get; set; }
        public int Id { get; set; }
        public string Date { get; set; }
        public string Type { get; set; }
        public string CustomerName { get; set; }
        public string Summary { get; set; }
        public string Status { get; set; }
        public string LoggedBy { get; set; }
    }
}
