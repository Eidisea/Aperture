using System.Security.Claims;
using Aperture.Api.Services;

namespace Aperture.Api.Endpoints.Tenant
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

    public sealed class SaleRow
    {
        public string ReceiptNo { get; set; } = "";
        public DateTime PurchaseDate { get; set; }
        public int CustomerId { get; set; }
        public int BranchId { get; set; }
        public string CustomerName { get; set; } = "";
        public string ItemName { get; set; } = "";
        public string PaymentMethod { get; set; } = "";
        public string CreatedByName { get; set; } = "";
        public int PurchaseId { get; set; }
        public int LineCount { get; set; }
        public decimal Total { get; set; }
        public decimal RecordedTotal { get; set; }
        public bool Voided { get; set; }

        /// <summary>"Sensor cleaning + 2 more".</summary>
        public string Items => LineCount > 1 ? $"{ItemName} + {LineCount - 1} more" : ItemName;
        public string Status => Voided ? SaleStatus.Voided : SaleStatus.Recorded;
    }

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

    /// <summary>UC-04 Sales by receipt (thin route map delegating to SalesService).</summary>
    public static class SalesEndpoints
    {
        public static void MapSalesEndpoints(this RouteGroupBuilder tenant)
        {
            tenant.MapPost("/sales", (SaleSave body, SalesService svc, ClaimsPrincipal u) =>
                svc.SaveSaleAsync(body, u));

            tenant.MapGet("/sales", (string? q, int? customerId, DateTime? from, DateTime? to, string? payment, string? status,
                int? branchId, int? page, int? size, string? sortBy, string? sortDir,
                SalesService svc, ClaimsPrincipal u, CancellationToken ct) =>
                svc.ListAsync(q, customerId, from, to, payment, status, branchId, page, size, sortBy, sortDir, u, ct));

            tenant.MapGet("/sales/next-receipt", (DateTime? date, SalesService svc, ClaimsPrincipal u) =>
                svc.GetNextReceiptAsync(date, u));

            tenant.MapGet("/sales/{receiptNo}", (string receiptNo, SalesService svc, ClaimsPrincipal u) =>
                svc.GetDetailAsync(receiptNo, u));

            tenant.MapPost("/sales/{receiptNo}/void", (string receiptNo, VoidRequest body, SalesService svc, ClaimsPrincipal u) =>
                svc.VoidAsync(receiptNo, body, u));
        }
    }
}
