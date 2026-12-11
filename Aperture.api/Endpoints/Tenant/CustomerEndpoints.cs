using System.Security.Claims;
using Aperture.api.Auth;
using Aperture.api.Services;

namespace Aperture.api.Endpoints.Tenant
{
    public sealed record CustomerSave(
        string CustomerName, string? ContactNumber, string? EmailAddress, string? Address,
        Dictionary<int, string?>? FieldValues, bool? EmailOptIn = null);

    public sealed record CustomerSummary(
        int CustomerId, string CustomerCode, string CustomerName, string? ContactNumber, string? EmailAddress,
        bool IsActive, int PurchaseCount, decimal LifetimeValue, DateTime? LastPurchaseDate, string? Segment,
        string Status, int SalesCount, int BranchId = 1, string? BranchName = null);

    /// <summary>One sale line in a customer's detail (its Purchases list, and the totals worked out from it).</summary>
    public sealed record PurchaseView(int PurchaseId, int CustomerId, string CustomerName, string? ReceiptNo, int? ProductId,
        string ItemName, int CategoryId, string CategoryName, short Quantity, decimal Amount, string PaymentMethod,
        DateTime PurchaseDate, bool IsVoided, string? VoidReason, DateTime? VoidedAt, string CreatedByName);

    /// <summary>One person in the offline copy (GET /tenant/customers/picks).</summary>
    public sealed record CustomerPick(int CustomerId, string CustomerName, string? ContactNumber, string? EmailAddress, string Status);

    public static class PersonStatus
    {
        public const string Contact = "Contact";
        public const string Customer = "Customer";
        public const string Inactive = "Inactive";
    }

    public sealed record MobileMatch(int CustomerId, string CustomerCode, string CustomerName, string? ContactNumber,
        string? EmailAddress, bool IsActive, string Status);

    /// <summary>One entry of a customer's timeline. Ref is the receipt number for a sale, otherwise the record id.</summary>
    public sealed record HistoryEntry(string Kind, string Ref, DateTime At, string Title, string Detail, string Status,
        decimal? Amount, string By);

    public static class HistoryKinds
    {
        public const string Sale = "Sale", Inquiry = "Inquiry", Waitlist = "Waitlist", Complaint = "Complaint", Feedback = "Feedback",
            Retention = "Retention";
        public static readonly string[] All = { Sale, Inquiry, Waitlist, Complaint, Feedback, Retention };
    }

    public static class CustomerSegments
    {
        public const string Inactive = "Inactive";
    }

    public sealed record FieldValueDto(int FieldId, string Label, string FieldType, string? Choices, bool IsActive, string? Value);

    /// <summary>UC-03 customer profiles (thin route map delegating to CustomerService).</summary>
    public static class CustomerEndpoints
    {
        public static void MapCustomerEndpoints(this RouteGroupBuilder tenant)
        {
            tenant.MapGet("/customers", (string? q, string? search, string? segment, string? status, bool? includeInactive,
                DateTime? addedFrom, DateTime? addedTo, DateTime? repeatFrom, DateTime? repeatTo, bool? detailsMissing,
                int? branchId, int? page, int? size, string? sortBy, string? sortDir,
                CustomerService svc, ClaimsPrincipal u, CancellationToken ct) =>
                svc.ListAsync(q, search, segment, status, includeInactive, addedFrom, addedTo, repeatFrom, repeatTo,
                    detailsMissing, branchId, page, size, sortBy, sortDir, u, ct));

            tenant.MapGet("/customers/picks", (CustomerService svc, ClaimsPrincipal u, CancellationToken ct) =>
                svc.PicksAsync(u, ct));

            tenant.MapGet("/customers/by-mobile/{n}", (string n, CustomerService svc, ClaimsPrincipal u) =>
                svc.ByMobileAsync(n, u));

            tenant.MapGet("/customers/{id:int}/history", (int id, string? kind, string? q, int? branchId, int? page, int? size,
                CustomerService svc, ClaimsPrincipal u, CancellationToken ct) =>
                svc.HistoryAsync(id, kind, q, branchId, page, size, u, ct));

            tenant.MapGet("/customers/{id:int}", (int id, CustomerService svc, ClaimsPrincipal u, CancellationToken ct) =>
                svc.GetDetailAsync(id, u, ct));

            tenant.MapPost("/customers", (CustomerSave body, CustomerService svc, ClaimsPrincipal u) =>
                svc.SaveCustomerAsync(body, u));

            tenant.MapPut("/customers/{id:int}", (int id, CustomerSave body, CustomerService svc, ClaimsPrincipal u) =>
                svc.UpdateAsync(id, body, u));

            tenant.MapPost("/customers/{id:int}/deactivate", (int id, CustomerService svc, ClaimsPrincipal u) =>
                svc.SetActiveAsync(id, false, u)).RequireAuthorization(Policies.ManagerOrAdmin);

            tenant.MapPost("/customers/{id:int}/reactivate", (int id, CustomerService svc, ClaimsPrincipal u) =>
                svc.SetActiveAsync(id, true, u)).RequireAuthorization(Policies.ManagerOrAdmin);
        }
    }
}
