namespace Aperture_CRM.Models.Rows
{
    /// <summary>A Customers list row: the summary plus "Today" / "Nov 2" for the last sale.</summary>
    public sealed class CustomerListRow
    {
        public int CustomerId { get; set; }
        public string CustomerName { get; set; }
        public string ContactNumber { get; set; }
        public string Status { get; set; }
        public string Segment { get; set; }
        public string LastSale { get; set; }
        public decimal LifetimeValue { get; set; }
    }
}
