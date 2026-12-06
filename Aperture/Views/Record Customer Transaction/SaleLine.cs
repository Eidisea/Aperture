using System.Windows.Forms;
using Aperture_CRM.Models;
using Aperture_CRM.Models.Rows;
using Aperture_CRM.Views.Shared.Components;

namespace Aperture_CRM.Views.Record_Customer_Transaction
{
    /// <summary>
    /// The controls of one item line in Record sale (item picker, quantity, amount, remove). Lines repeat, so the panel
    /// builds them in code; Input is what the line holds, for RecordCustomerTransactionController's rules.
    /// </summary>
    internal sealed class SaleLine
    {
        public Panel Row;
        public ComboBox Item;
        public TextBox Qty;
        public TextBox Amount;
        public Button Remove;

        public AvailabilityView Picked => (SearchPicker.Picked(Item)?.Value) as AvailabilityView;

        public SaleLineInput Input => new SaleLineInput { Item = Picked, Quantity = Qty.Text, Amount = Amount.Text };
    }
}
