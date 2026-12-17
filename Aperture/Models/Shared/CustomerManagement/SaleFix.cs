using System;
using System.Collections.Generic;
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
    /// <summary>A sale saved offline that the server refused, put back into Record sale for Sync issues → Fix (Revisions R1).</summary>
    public sealed class SaleFix
    {
        public PickItem Customer { get; set; }
        public string ReceiptNo { get; set; }
        public DateTime? Date { get; set; }
        public string PaymentLabel { get; set; }
        public List<SaleLineInput> Lines { get; set; } = new List<SaleLineInput>();
        public string LastError { get; set; }
    }
}
