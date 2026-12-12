namespace Aperture.Domain.Entities
{
    public class Inventory
    {
        public int InventoryId { get; set; }

        public int ProductId { get; set; }

        public decimal QuantityOnHand { get; set; }

        public decimal ReorderLevel { get; set; }

        public DateTime LastUpdatedAt { get; set; } = DateTime.UtcNow;

        public int BranchId { get; set; } = Branch.MainBranchId;

        public Product? Product { get; set; }
    }
}
