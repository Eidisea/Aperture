namespace Aperture.domain.entities
{
    /// <summary>Store-defined list (UC-11): what the store sells, products or services.</summary>
    public class ProductCategory
    {
        public int CategoryId { get; set; }

        public string Name { get; set; } = string.Empty;

        public string Kind { get; set; } = CategoryKinds.Product;   // Product or Service

        public short SortOrder { get; set; }

        public bool IsActive { get; set; } = true;
    }

    public static class CategoryKinds
    {
        public const string Product = "Product";
        public const string Service = "Service";
        public static readonly string[] All = { Product, Service };
    }
}
