namespace Aperture_CRM.Models.Rows
{
    /// <summary>One of today's sales on Home.</summary>
    public sealed class HomeSaleRow
    {
        public string ReceiptNo { get; set; }
        public int CustomerId { get; set; }
        public string CustomerName { get; set; }
        public decimal Total { get; set; }
    }
}
