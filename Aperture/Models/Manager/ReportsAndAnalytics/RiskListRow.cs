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
    /// <summary>One customer in Retention → At risk. LogAction is the row's button: Log action, or Open action when one is Pending.</summary>
    public sealed class RiskListRow
    {
        public int CustomerId { get; set; }
        public string CustomerName { get; set; }
        public string Segment { get; set; }
        public decimal LifetimeValue { get; set; }
        public string LastSale { get; set; }
        public string Why { get; set; }
        public string PendingStatus { get; set; }
        public string LogAction { get; set; }
        public RiskRow Risk { get; set; }
    }
}
