namespace Aperture.Domain.Entities
{
    /// <summary>Read-only projection of dbo.vw_ItemAvailability (D17, LAB-REQUIREMENTS.md §3.1).</summary>
    public class ItemAvailabilityView
    {
        public int ProductId { get; set; }
        public string ProductCode { get; set; } = string.Empty;
        public string ProductName { get; set; } = string.Empty;
        public int? CategoryId { get; set; }
        public string? CategoryName { get; set; }
        public string? CategoryKind { get; set; }
        public int BranchId { get; set; }
        public string BranchName { get; set; } = string.Empty;
        public decimal QuantityOnHand { get; set; }
        public string StockStatus { get; set; } = string.Empty;
        public int WaitingCount { get; set; }
        public DateTime? LastUpdatedAt { get; set; }
    }
}
