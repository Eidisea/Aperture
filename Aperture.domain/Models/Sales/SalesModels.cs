namespace Aperture.Domain.Models.Sales
{
    public sealed record SaleLineSave(int ProductId, short Quantity, decimal Amount, string? SerialNo = null);

    /// <summary>One receipt: the customer, an optional receipt number, the date, the payment and its lines.</summary>
    public sealed record SaleSave(int CustomerId, string? ReceiptNo, DateTime? SaleDate, string PaymentMethod, List<SaleLineSave> Lines);

    /// <summary>Void a receipt: reason must come from VoidReasons.All; optional note (200 chars max).</summary>
    public sealed record VoidRequest(string Reason, string? VoidNote = null);

    public sealed record SaleSummary(string ReceiptNo, DateTime SaleDate, int CustomerId, string CustomerName, string Items,
        int LineCount, string PaymentMethod, decimal Total, string Status, string RecordedBy);

    /// <summary>An item on a sale being saved: its name, category and the category's kind (Service lines skip stock).</summary>
    public sealed record SaleItem(int ProductId, string ProductName, int? CategoryId, string? Kind);

    /// <summary>A list's sale count and recorded amount.</summary>
    public sealed record SaleTotals(int Count, decimal Amount);

    public sealed record SaleLineView(int PurchaseId, int? ProductId, string ItemName, string CategoryName, string Kind,
        short Quantity, decimal Amount, bool IsVoided, string? SerialNo = null);

    public sealed record SaleDetail(string ReceiptNo, DateTime SaleDate, int CustomerId, string CustomerName, string? ContactNumber,
        string PaymentMethod, decimal Total, string Status, string RecordedBy, DateTime RecordedAt,
        string? VoidReason, DateTime? VoidedAt, List<SaleLineView> Lines, string? VoidNote = null);

    public sealed record SaleSaved(string ReceiptNo, decimal Total, int Lines, int WaitlistClosed, string Message);

    public static class SaleStatus
    {
        public const string Recorded = "Recorded";
        public const string Voided = "Voided";
    }

    public sealed record SalesListResponse(List<SaleSummary> Items, int Total, decimal TotalAmount);
    public sealed record NextReceiptResponse(string ReceiptNo);
}
