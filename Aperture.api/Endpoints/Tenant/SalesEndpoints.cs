using System.Security.Claims;
using Aperture.Api.Services;

namespace Aperture.Api.Endpoints.Tenant
{
    internal sealed class SaleRow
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
