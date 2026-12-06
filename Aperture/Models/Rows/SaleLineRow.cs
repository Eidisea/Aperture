namespace Aperture_CRM.Models.Rows
{
    /// <summary>One item line in the sale panel: "XF 23mm · service", "× 2", the amount.</summary>
    public sealed class SaleLineRow
    {
        public string ItemName { get; set; }
        public string Quantity { get; set; }
        public decimal Amount { get; set; }
    }
}
