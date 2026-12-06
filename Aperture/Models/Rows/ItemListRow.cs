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
        public AvailabilityView Item { get; set; }
    }
}
