namespace Aperture.domain.entities
{
    /// <summary>
    /// UC-04 customer transaction history. Append-only: a mistake is voided with a
    /// reason, never deleted, so the history stays complete.
    /// </summary>
    public class Purchase : ISyncTracked
    {
        // ----- sync (Revisions R1): see ISyncTracked -----
        public bool IsSynced { get; set; } = true;
        public System.DateTime? SyncedAt { get; set; }
        public System.Guid? ClientRowId { get; set; }

        public int PurchaseId { get; set; }

        public int BranchId { get; set; } = Branch.MainBranchId;

        public int CustomerId { get; set; }

        public string? ReceiptNo { get; set; }          // the store's receipt / OR number

        public int? ProductId { get; set; }            // null for services and unlisted items

        public string ItemName { get; set; } = string.Empty;

        public int CategoryId { get; set; }

        public short Quantity { get; set; } = 1;

        public decimal Amount { get; set; }            // total paid for this line

        public string PaymentMethod { get; set; } = PaymentMethods.Cash;

        public DateTime PurchaseDate { get; set; } = DateTime.Today;

        public bool IsVoided { get; set; }

        public string? VoidReason { get; set; }

        public string? VoidNote { get; set; }

        public string? SerialNo { get; set; }

        public DateTime? VoidedAt { get; set; }

        public string? VoidedBy { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.Now;

        public string CreatedBy { get; set; } = string.Empty;

        public string CreatedByName { get; set; } = string.Empty;

        public Customer? Customer { get; set; }

        public Product? Product { get; set; }

        public ProductCategory? Category { get; set; }
    }

    public static class PaymentMethods
    {
        public const string Cash = "Cash";
        public const string Card = "Card";
        public const string EWallet = "E-Wallet";
        public const string BankTransfer = "Bank Transfer";
        public static readonly string[] All = { Cash, Card, EWallet, BankTransfer };
    }

    public static class VoidReasons
    {
        public const string WrongItem = "Wrong item";
        public const string WrongAmount = "Wrong amount";
        public const string CustomerReturned = "Customer returned it";
        public const string DuplicateEntry = "Duplicate entry";
        public const string Other = "Other";
        public static readonly string[] All = { WrongItem, WrongAmount, CustomerReturned, DuplicateEntry, Other };
    }
}
