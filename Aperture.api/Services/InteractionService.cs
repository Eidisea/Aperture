using System.Security.Claims;
using Aperture.Api.Auth;
using Aperture.Domain.Entities;
using Aperture.Domain.Models.Interactions;
using static Aperture.Api.Services.TenantApi;
using StatusChangeRequest = Aperture.Domain.Models.Interactions.StatusChange;

namespace Aperture.Api.Services
{
    /// <summary>
    /// UC-02 inquiries, complaints, feedback, combined interaction history, inquiry board and status transitions.
    /// Validation and sort rules live here; EF queries and writes live in IInteractionRepository.
    /// </summary>
    public sealed class InteractionService
    {
        private static readonly string[] InquirySortKeys = { "createdAt", "customerName", "status", "channel", "subject" };
        private static readonly string[] InteractionSortKeys = { "createdAt", "customerName", "kind", "status", "priority", "rating" };
        private static readonly string[] ComplaintSortKeys = { "createdAt", "customerName", "priority", "status", "resolvedAt", "openFirst" };
        private static readonly string[] FeedbackSortKeys = { "createdAt", "customerName", "rating" };

        private readonly IInteractionRepository _repo;

        public InteractionService(IInteractionRepository repo) => _repo = repo;

        public async Task<IResult> SaveInquiryAsync(InquirySave body, ClaimsPrincipal u, SyncStamp? sync = null)
        {
            var res = await _repo.CreateInquiryAsync(u.RequireCompanyId(), u.Actor(), body, sync);
            return res.IsError ? ToErrorResult(res.Error!) : Results.Created($"/tenant/inquiries/{res.Value!.InquiryId}", res.Value);
        }

        public async Task<IResult> SaveComplaintAsync(ComplaintSave body, ClaimsPrincipal u, SyncStamp? sync = null)
        {
            var res = await _repo.CreateComplaintAsync(u.RequireCompanyId(), u.Actor(), body, sync);
            return res.IsError ? ToErrorResult(res.Error!) : Results.Created($"/tenant/complaints/{res.Value!.ComplaintId}", res.Value);
        }

        public async Task<IResult> SaveFeedbackAsync(FeedbackSave body, ClaimsPrincipal u, SyncStamp? sync = null)
        {
            var res = await _repo.CreateFeedbackAsync(u.RequireCompanyId(), u.Actor(), body, sync);
            return res.IsError ? ToErrorResult(res.Error!) : Results.Created($"/tenant/feedback/{res.Value!.FeedbackId}", res.Value);
        }

        public async Task<IResult> ListInquiriesAsync(string? q, int? customerId, string? status, DateTime? from, DateTime? to,
            int? branchId, int? page, int? size, string? sortBy, string? sortDir, ClaimsPrincipal u, CancellationToken ct)
        {
            if (!TryParseSort(sortBy, sortDir, InquirySortKeys, true, out var sort, out var sortErr)) return sortErr!;
            if (from != null && to != null && from.Value.Date > to.Value.Date)
                return FieldError("from", "The start date must be on or before the end date.");
            var res = await _repo.ListInquiriesAsync(u.RequireCompanyId(), u.Actor(), q, customerId, status, from, to, branchId, page, size, sort, ct);
            return res.IsError ? ToErrorResult(res.Error!) : Results.Ok(res.Value);
        }

        public async Task<IResult> BoardAsync(int? branchId, DateTime? from, DateTime? to, string? q, int? limit,
            ClaimsPrincipal u, CancellationToken ct)
        {
            if (from != null && to != null && from.Value.Date > to.Value.Date)
                return BadRequest("The start date must be on or before the end date.");
            var cap = Math.Clamp(limit ?? 15, 1, 50);
            var res = await _repo.GetBoardAsync(u.RequireCompanyId(), u.Actor(), branchId, from, to, q, cap, ct);
            return res.IsError ? ToErrorResult(res.Error!) : Results.Ok(res.Value);
        }

        public async Task<IResult> ListInteractionsAsync(string? q, string? type, string? status, int? customerId, int? branchId,
            DateTime? from, DateTime? to, bool? overdueOnly, int? categoryId, string? complaintType, int? page, int? size,
            string? sortBy, string? sortDir, ClaimsPrincipal u, CancellationToken ct)
        {
            if (!TryParseSort(sortBy, sortDir, InteractionSortKeys, true, out var sort, out var sortErr)) return sortErr!;
            var res = await _repo.ListInteractionsAsync(u.RequireCompanyId(), u.Actor(), q, type, status, customerId, branchId,
                from, to, overdueOnly, categoryId, complaintType, page, size, sort, ct);
            return res.IsError ? ToErrorResult(res.Error!) : Results.Ok(res.Value);
        }

        public async Task<IResult> UpdateInquiryStatusAsync(int id, StatusChangeRequest body, ClaimsPrincipal u)
        {
            if (!InquiryStatus.All.Contains(body.Status)) return BadRequest("Unknown inquiry status.");
            var res = await _repo.UpdateInquiryStatusAsync(u.RequireCompanyId(), u.Actor(), id, body);
            return res.IsError ? ToErrorResult(res.Error!) : Results.Ok(res.Value);
        }

        public async Task<IResult> ListComplaintsAsync(string? q, int? customerId, bool? openOnly, DateTime? from, DateTime? to,
            string? sort, int? branchId, int? page, int? size, string? sortBy, string? sortDir, ClaimsPrincipal u, CancellationToken ct)
        {
            var effectiveSortBy = sortBy;
            var effectiveSortDir = sortDir;
            if (Clean(sort) is string sortAlias)
            {
                if (sortAlias.Equals("openFirst", StringComparison.OrdinalIgnoreCase))
                {
                    effectiveSortBy ??= "openFirst";
                    effectiveSortDir ??= "desc";
                }
                else return FieldError("sort", "Unknown sort option. Allowed: openFirst.");
            }
            if (!TryParseSort(effectiveSortBy, effectiveSortDir, ComplaintSortKeys, true, out var sortReq, out var sortErr)) return sortErr!;
            if (from != null && to != null && from.Value.Date > to.Value.Date)
                return FieldError("from", "The start date must be on or before the end date.");
            var res = await _repo.ListComplaintsAsync(u.RequireCompanyId(), u.Actor(), q, customerId, openOnly, from, to, branchId, page, size, sortReq, ct);
            return res.IsError ? ToErrorResult(res.Error!) : Results.Ok(res.Value);
        }

        public async Task<IResult> GetComplaintAsync(int id, ClaimsPrincipal u)
        {
            var row = await _repo.GetComplaintAsync(u.RequireCompanyId(), id);
            return row == null ? NotFound("The complaint") : Results.Ok(row);
        }

        public async Task<IResult> GetInquiryAsync(int id, ClaimsPrincipal u)
        {
            var row = await _repo.GetInquiryAsync(u.RequireCompanyId(), id);
            return row == null ? NotFound("The inquiry") : Results.Ok(row);
        }

        public async Task<IResult> UpdateComplaintStatusAsync(int id, StatusChangeRequest body, ClaimsPrincipal u)
        {
            if (!ComplaintStatus.All.Contains(body.Status)) return BadRequest("Status must be Open, In Progress or Resolved.");
            var res = await _repo.UpdateComplaintStatusAsync(u.RequireCompanyId(), u.Actor(), id, body);
            return res.IsError ? ToErrorResult(res.Error!) : Results.Ok(res.Value);
        }

        public async Task<IResult> ListFeedbackAsync(string? q, int? customerId, DateTime? from, DateTime? to, string? sort,
            int? branchId, int? page, int? size, string? sortBy, string? sortDir, ClaimsPrincipal u, CancellationToken ct)
        {
            var effectiveSortBy = sortBy;
            var effectiveSortDir = sortDir;
            if (Clean(sort) is string sortAlias)
            {
                if (sortAlias.Equals("ratingAsc", StringComparison.OrdinalIgnoreCase))
                {
                    effectiveSortBy ??= "rating";
                    effectiveSortDir ??= "asc";
                }
                else return FieldError("sort", "Unknown sort option. Allowed: ratingAsc.");
            }
            if (!TryParseSort(effectiveSortBy, effectiveSortDir, FeedbackSortKeys, true, out var sortReq, out var sortErr)) return sortErr!;
            if (from != null && to != null && from.Value.Date > to.Value.Date)
                return FieldError("from", "The start date must be on or before the end date.");
            var res = await _repo.ListFeedbackAsync(u.RequireCompanyId(), u.Actor(), q, customerId, from, to, branchId, page, size, sortReq, ct);
            return res.IsError ? ToErrorResult(res.Error!) : Results.Ok(res.Value);
        }

        public async Task<IResult> GetFeedbackAsync(int id, ClaimsPrincipal u)
        {
            var row = await _repo.GetFeedbackAsync(u.RequireCompanyId(), id);
            return row == null ? NotFound("The feedback") : Results.Ok(row);
        }

        public async Task<IResult> StatusChangesAsync(string kind, int id, ClaimsPrincipal u)
        {
            var k = string.Equals(kind, "complaint", StringComparison.OrdinalIgnoreCase) ? StatusChangeKinds.Complaint
                : string.Equals(kind, "inquiry", StringComparison.OrdinalIgnoreCase) ? StatusChangeKinds.Inquiry : null;
            if (k == null) return BadRequest("kind must be inquiry or complaint.");
            return Results.Ok(await _repo.ListStatusChangesAsync(u.RequireCompanyId(), k, id));
        }
    }
}
