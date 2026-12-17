namespace Aperture_CRM.Models.Rows
{
    /// <summary>One customer in Retention → At risk. LogAction is the row's button: Log action, or Open action when one is Pending.</summary>
    public sealed class RiskListRow
    {
        public int CustomerId { get; set; }
        public string CustomerName { get; set; }
        public string Segment { get; set; }
        public decimal LifetimeValue { get; set; }
        public string LastSale { get; set; }
        public string Why { get; set; }
        public string PendingStatus { get; set; }
        public string LogAction { get; set; }
        public RiskRow Risk { get; set; }
    }
}
