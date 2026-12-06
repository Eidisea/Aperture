namespace Aperture_CRM.Models.Rows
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
