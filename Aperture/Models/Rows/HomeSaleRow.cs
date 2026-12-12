namespace Aperture_CRM.Models.Rows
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
