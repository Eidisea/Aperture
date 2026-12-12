namespace Aperture.Domain.Models.Stock
{
    public sealed record StockCount(int ProductId, int QuantityOnHand);

    public sealed record AvailabilityView(int ProductId, string ProductCode, string ProductName, int? CategoryId,
        string? CategoryName, string Kind, int QuantityOnHand, string Availability, int WaitingCustomers);

    public sealed record WaitingCustomer(int InquiryId, int CustomerId, string CustomerName, string? ContactNumber,
        string? EmailAddress, string Subject, DateTime CreatedAt, string? WaitlistStatus);

    public sealed record WaitlistChange(string Status);

    /// <summary>Add item (Manager): name, category and, for a product, the starting count. No price, no reorder level.</summary>
    public sealed record ItemSave(string? Name, int? CategoryId, int? StartingCount);

    public sealed record LastCount(DateTime CountedAt, string CountedByName, int CountedQty);

    public sealed record ItemDetail(int ProductId, string ProductCode, string ProductName, int? CategoryId, string? CategoryName,
        string Kind, int QuantityOnHand, string Availability, int WaitingCustomers, LastCount? LastCount);

    /// <summary>One line of an item's stock history: Count (or Start), Sale, or Void (stock put back).</summary>
    public sealed record StockMove(DateTime At, string Kind, int Quantity, int? PreviousQty, string? ReceiptNo, string? CustomerName, string? ByName);

    public sealed record WaitlistUpdatedResponse(int InquiryId, string? WaitlistStatus, DateTime? WaitlistUpdatedAt, string InquiryStatus);
    public sealed record StockCountResponse(int ProductId, int QuantityOnHand, string Availability, List<WaitingCustomer> WaitingCustomers);
    public sealed record ItemCreatedResponse(int ProductId, string ProductCode, string ProductName, string Kind);
}
