namespace Aperture.Domain.Entities
{
    /// <summary>
    /// Sale receipt header (D1): holds receipt-level attributes once (Branch, Customer, ReceiptNo, PurchaseDate,
    /// PaymentMethod, CreatedBy) while dbo.Purchases holds the individual line items referencing ReceiptId.
    /// </summary>
    public class Receipt
    {
        public int ReceiptId { get; set; }
        public int BranchId { get; set; } = Branch.MainBranchId;
        public int CustomerId { get; set; }
        public string ReceiptNo { get; set; } = string.Empty;
        public DateTime PurchaseDate { get; set; }
        public string PaymentMethod { get; set; } = PaymentMethods.Cash;
        public DateTime CreatedAt { get; set; }
        public string CreatedBy { get; set; } = string.Empty;
        public Guid? ClientRowId { get; set; }
        public DateTime? SyncedAt { get; set; }

        public Branch? Branch { get; set; }
        public Customer? Customer { get; set; }
        public TenantUser? CreatedByUser { get; set; }
        public List<Purchase> Lines { get; set; } = new();
    }
}
