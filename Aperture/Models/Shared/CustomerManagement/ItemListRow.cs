namespace Aperture_CRM.Models.Rows
{
    /// <summary>One item in the Stock list: Item, Category, On hand, Status, Waiting ("—" for none). Item is the row's availability, for Count stock.</summary>
    public sealed class ItemListRow
    {
        public int ProductId { get; set; }
        public string ProductName { get; set; }
        public string CategoryName { get; set; }
        public int QuantityOnHand { get; set; }
        public string Status { get; set; }
        public string Waiting { get; set; }
        public string UnitPrice { get; set; }      // "₱12,990.00" (services too: they have a price)
        public string WaitAction { get; set; }     // "+ Waitlist"
        public string RestockAction { get; set; }  // "Request stock", or the On order state ("On order · ETA Dec 20")
        public AvailabilityView Item { get; set; }
    }
}
