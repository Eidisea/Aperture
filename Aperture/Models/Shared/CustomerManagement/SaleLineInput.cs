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
    /// <summary>One line of Record sale as typed: the item picked (null when none), the quantity and amount as text.</summary>
    public sealed class SaleLineInput
    {
        public AvailabilityView Item { get; set; }
        public string Quantity { get; set; }
        public string Amount { get; set; }
        /// <summary>Optional, product lines only (≤ 40).</summary>
        public string SerialNo { get; set; }
    }
}
