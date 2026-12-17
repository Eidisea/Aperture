using System.Windows.Forms;
using Aperture_CRM.Views.Shared.Components;
using Aperture_CRM.Models.AdminClient.StoreAdministration;
using Aperture_CRM.Models.Manager.ReportsAndAnalytics;
using Aperture_CRM.Models.Shared.Auth;
using Aperture_CRM.Models.Shared.Common;
using Aperture_CRM.Models.Shared.CustomerManagement;
using Aperture_CRM.Models.Shared.FollowUps;
using Aperture_CRM.Models.Shared.Home;
using Aperture_CRM.Models.Shared.MessageStaff;
using Aperture_CRM.Models.Shared.ReportsAndAnalytics;
using Aperture_CRM.Models.Shared.Sync;
using Aperture_CRM.Models.SuperAdmin.PlatformAdministration;

namespace Aperture_CRM.Views.Shared.CustomerManagement.RecordCustomerTransaction
{
    /// <summary>
    /// The controls of one item line in Record sale (item picker, quantity, amount, remove, and a serial number under a product). Lines repeat, so the panel
    /// builds them in code; Input is what the line holds, for RecordCustomerTransactionClient's rules.
    /// </summary>
    internal sealed class SaleLine
    {
        public Panel Row;
        public ComboBox Item;
        public TextBox Qty;
        public TextBox Amount;
        public TextBox Serial;   // product lines only (Phase 7): shown under the item once a product is picked
        public Button Remove;
        public bool SerialShown;   // Visible reads false while the panel is still hidden: this is the line's own state

        public AvailabilityView Picked => (SearchPicker.Picked(Item)?.Value) as AvailabilityView;

        public SaleLineInput Input => new SaleLineInput { Item = Picked, Quantity = Qty.Text, Amount = Amount.Text, SerialNo = SerialShown ? Serial.Text : null };
    }
}
