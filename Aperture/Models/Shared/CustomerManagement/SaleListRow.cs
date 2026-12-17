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
    /// <summary>One receipt in the Sales list. ReceiptNo is null for a sale saved offline that hasn't uploaded (Revisions R1).</summary>
    public sealed class SaleListRow
    {
        public string ReceiptNo { get; set; }
        public string Date { get; set; }
        public string OrNumber { get; set; }
        public string CustomerName { get; set; }
        public string Items { get; set; }
        public string Payment { get; set; }
        public decimal Total { get; set; }
        public string Status { get; set; }
    }
}
