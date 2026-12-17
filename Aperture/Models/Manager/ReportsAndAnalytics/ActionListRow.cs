using Aperture_CRM.Models.AdminClient.StoreAdministration;
using Aperture_CRM.Models.Shared.Auth;
using Aperture_CRM.Models.Shared.Common;
using Aperture_CRM.Models.Shared.CustomerManagement;
using Aperture_CRM.Models.Shared.FollowUps;
using Aperture_CRM.Models.Shared.Home;
using Aperture_CRM.Models.Shared.MessageStaff;
using Aperture_CRM.Models.Shared.ReportsAndAnalytics;
using Aperture_CRM.Models.Shared.Sync;
using Aperture_CRM.Models.SuperAdmin.PlatformAdministration;
namespace Aperture_CRM.Models.Manager.ReportsAndAnalytics
{
    /// <summary>One retention action in Retention → Actions: Date, Customer, Action, Based on, Assigned to, Due ("· overdue"), Status.</summary>
    public sealed class ActionListRow
    {
        public int ActionId { get; set; }
        public string Date { get; set; }
        public string CustomerName { get; set; }
        public string Action { get; set; }
        public string BasedOn { get; set; }
        public string AssignedTo { get; set; }
        public string Due { get; set; }
        public string Status { get; set; }
    }
}
