using System.Security.Claims;
using System.Text.Json.Serialization;
using Aperture.Api.Services;

namespace Aperture.Api.Endpoints.Tenant
{
    public sealed record InquirySave(int CustomerId, int? CategoryId, int? ProductId, string Subject, string Channel, string? Status);
    public sealed record StatusChange(string Status, string? ResolutionNotes, string? ConvertedReceiptNo = null);
    /// <summary>ReceiptNo is optional: the sale the complaint is about (it must be one of this customer's receipts). Priority defaults to Medium.</summary>
    public sealed record ComplaintSave(int CustomerId, int ComplaintTypeId, string? Priority, string Details, string? ReceiptNo = null);
    public sealed record FeedbackSave(int CustomerId, byte Rating, string? Comment);

    public sealed record InquiryView(int InquiryId, int CustomerId, string CustomerName, int? CategoryId, string? CategoryName,
        int? ProductId, string? ProductName, string Subject, string Channel, string Status, DateTime CreatedAt, string CreatedByName, string? WaitlistStatus,
        [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? ConvertedReceiptNo = null);

    public sealed record ComplaintView(int ComplaintId, int CustomerId, string CustomerName, int ComplaintTypeId, string ComplaintTypeName,
        string Priority, string Details, string Status, string? ResolutionNotes, DateTime CreatedAt, string CreatedByName,
        DateTime? ResolvedAt, string? ResolvedByName, string? ReceiptNo);

    /// <summary>One row of the combined interaction history (UI Guide P2).</summary>
    public sealed record InteractionRow(string Kind, int Id, int CustomerId, string CustomerName, string Details,
        string Topic, string Status, string Priority, DateTime CreatedAt, string CreatedByName, byte Rating);

    public sealed record StatusChangeView(string? FromStatus, string ToStatus, string? Notes, DateTime ChangedAt, string ChangedByName);

    public sealed record FeedbackView(int FeedbackId, int CustomerId, string CustomerName, byte Rating, string? Comment,
        DateTime CreatedAt, string CreatedByName);

    public sealed record InquiryBoardCard(int InquiryId, int CustomerId, string CustomerName, string Subject, string Channel,
        string? CategoryName, string? ProductName, DateTime CreatedAt, string CreatedByName, int BranchId);

    public sealed record InquiryBoardColumn(string Status, int Total, IReadOnlyList<InquiryBoardCard> Items);

    public sealed record InquiryBoardResponse(int? BranchId, DateTime? From, DateTime? To, int Total,
        IReadOnlyList<InquiryBoardColumn> Columns);

    /// <summary>UC-02 interaction log: inquiries, complaints and feedback (thin route map delegating to InteractionService).</summary>
    public static class InteractionEndpoints
    {
        public static void MapInteractionEndpoints(this RouteGroupBuilder tenant)
        {
            tenant.MapGet("/inquiries", (string? q, int? customerId, string? status, DateTime? from, DateTime? to,
                int? branchId, int? page, int? size, string? sortBy, string? sortDir,
                InteractionService svc, ClaimsPrincipal u, CancellationToken ct) =>
                svc.ListInquiriesAsync(q, customerId, status, from, to, branchId, page, size, sortBy, sortDir, u, ct));

            tenant.MapGet("/inquiries/board", (int? branchId, DateTime? from, DateTime? to, string? q, int? limit,
                InteractionService svc, ClaimsPrincipal u, CancellationToken ct) =>
                svc.BoardAsync(branchId, from, to, q, limit, u, ct));

            tenant.MapGet("/interactions", (string? q, string? type, string? status, int? customerId, int? branchId, DateTime? from, DateTime? to,
                bool? overdueOnly, int? categoryId, string? complaintType, int? page, int? size,
                string? sortBy, string? sortDir, InteractionService svc, ClaimsPrincipal u, CancellationToken ct) =>
                svc.ListInteractionsAsync(q, type, status, customerId, branchId, from, to, overdueOnly, categoryId, complaintType, page, size, sortBy, sortDir, u, ct));

            tenant.MapPost("/inquiries", (InquirySave body, InteractionService svc, ClaimsPrincipal u) =>
                svc.SaveInquiryAsync(body, u));

            tenant.MapPut("/inquiries/{id:int}/status", (int id, StatusChange body, InteractionService svc, ClaimsPrincipal u) =>
                svc.UpdateInquiryStatusAsync(id, body, u));

            tenant.MapGet("/complaints", (string? q, int? customerId, bool? openOnly, DateTime? from, DateTime? to,
                string? sort, int? branchId, int? page, int? size, string? sortBy, string? sortDir,
                InteractionService svc, ClaimsPrincipal u, CancellationToken ct) =>
                svc.ListComplaintsAsync(q, customerId, openOnly, from, to, sort, branchId, page, size, sortBy, sortDir, u, ct));

            tenant.MapGet("/complaints/{id:int}", (int id, InteractionService svc, ClaimsPrincipal u) =>
                svc.GetComplaintAsync(id, u));

            tenant.MapGet("/inquiries/{id:int}", (int id, InteractionService svc, ClaimsPrincipal u) =>
                svc.GetInquiryAsync(id, u));

            tenant.MapPost("/complaints", (ComplaintSave body, InteractionService svc, ClaimsPrincipal u) =>
                svc.SaveComplaintAsync(body, u));

            tenant.MapPut("/complaints/{id:int}/status", (int id, StatusChange body, InteractionService svc, ClaimsPrincipal u) =>
                svc.UpdateComplaintStatusAsync(id, body, u));

            tenant.MapGet("/feedback", (string? q, int? customerId, DateTime? from, DateTime? to, string? sort,
                int? branchId, int? page, int? size, string? sortBy, string? sortDir,
                InteractionService svc, ClaimsPrincipal u, CancellationToken ct) =>
                svc.ListFeedbackAsync(q, customerId, from, to, sort, branchId, page, size, sortBy, sortDir, u, ct));

            tenant.MapGet("/feedback/{id:int}", (int id, InteractionService svc, ClaimsPrincipal u) =>
                svc.GetFeedbackAsync(id, u));

            tenant.MapGet("/interactions/{kind}/{id:int}/changes", (string kind, int id, InteractionService svc, ClaimsPrincipal u) =>
                svc.StatusChangesAsync(kind, id, u));

            tenant.MapPost("/feedback", (FeedbackSave body, InteractionService svc, ClaimsPrincipal u) =>
                svc.SaveFeedbackAsync(body, u));
        }
    }
}
