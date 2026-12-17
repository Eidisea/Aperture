namespace Aperture_CRM.Models.Rows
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
