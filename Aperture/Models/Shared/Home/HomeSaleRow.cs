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
    /// <summary>One of today's sales on Home.</summary>
    public sealed class HomeSaleRow
    {
        public string ReceiptNo { get; set; }
        public int CustomerId { get; set; }
        public string CustomerName { get; set; }
        public decimal Total { get; set; }
        public string Payment { get; set; }   // U3 register: "Cash", "GCash", "Card"
        public string Time { get; set; }      // "2:41 pm", or "" when the sale has no time of day
        public bool Voided { get; set; }      // muted, amount struck through
    }
}
