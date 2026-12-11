using System.Windows.Forms;
using Aperture_CRM.Models;
using Aperture_CRM.Models.Rows;
using Aperture_CRM.Views.Shared.Components;

namespace Aperture_CRM.Views.Record_Customer_Transaction
{
    /// <summary>
    /// The controls of one item line in Record sale (item picker, quantity, amount, remove, and a serial number under a product). Lines repeat, so the panel
    /// builds them in code; Input is what the line holds, for RecordCustomerTransactionController's rules.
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
