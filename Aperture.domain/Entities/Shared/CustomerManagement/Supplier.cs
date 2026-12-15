using Aperture.Domain.Entities;

namespace Aperture.Domain.Entities.Shared.CustomerManagement
{
    /// <summary>Camera gear and accessory supplier for stocked catalog items (Note 1, Decision D1=B).</summary>
    public sealed class Supplier
    {
        public int SupplierId { get; set; }
        public string SupplierCode { get; set; } = string.Empty;
        public string SupplierName { get; set; } = string.Empty;
        public string? ContactPerson { get; set; }
        public string? ContactNumber { get; set; }
        public string? EmailAddress { get; set; }
        public bool IsActive { get; set; } = true;
        public DateTime CreatedAt { get; set; }

        public ICollection<ProductSupplier> ProductSuppliers { get; set; } = new List<ProductSupplier>();
    }

    /// <summary>Many-to-many junction linking catalog products to their suppliers (Note 1, Decision D1=B).</summary>
    public sealed class ProductSupplier
    {
        public int ProductId { get; set; }
        public int SupplierId { get; set; }
        public bool IsPreferred { get; set; }
        public string? SupplierProductCode { get; set; }
        public decimal? LastCost { get; set; }

        public Product? Product { get; set; }
        public Supplier? Supplier { get; set; }
    }
}
