using System.Security.Claims;
using Aperture.Api.Auth;
using Aperture.Domain.Entities;
using Aperture.Infrastructure.Time;
using static Aperture.Api.Services.TenantApi;

namespace Aperture.Api.Services
{
    /// <summary>UC-07 Retention action types, assignees, actions and outcomes; queries live in IRetentionRepository.</summary>
    public sealed class RetentionService
    {
        private static readonly string[] ActionSortKeys = { "createdAt", "dueDate", "customerName", "status", "outcomeAt" };

        private readonly IRetentionRepository _repo;

        public RetentionService(IRetentionRepository repo) => _repo = repo;

        private static IResult? Gate(ClaimsPrincipal u) =>
            u.IsStandardOrUp() ? null : Forbidden("Retention comes with the Standard and Premium plans.");

        public async Task<IResult> ListActionTypesAsync(string? q, bool? includeInactive, int? page, int? size, ClaimsPrincipal u)
        {
            if (Gate(u) is IResult no) return no;
            return Results.Ok(await _repo.ListActionTypesAsync(u.RequireCompanyId(), q, includeInactive == true, page, size));
        }

        public async Task<IResult> CreateActionTypeAsync(ActionTypeSave body, ClaimsPrincipal u)
        {
            if (Gate(u) is IResult no) return no;
            var name = Clean(body.Name);
            if (name == null || name.Length > 60) return FieldError("name", "Enter an action name (60 characters or fewer).");
            var res = await _repo.CreateActionTypeAsync(u.RequireCompanyId(), name, body.SortOrder, body.IsActive);
            return res.IsError ? ToErrorResult(res.Error!) : Results.Created($"/tenant/retention/action-types/{res.Value!.ActionTypeId}", res.Value);
        }

        public async Task<IResult> UpdateActionTypeAsync(int id, ActionTypeSave body, ClaimsPrincipal u)
        {
            if (Gate(u) is IResult no) return no;
            var name = Clean(body.Name);
            if (name == null || name.Length > 60) return FieldError("name", "Enter an action name (60 characters or fewer).");
            var res = await _repo.UpdateActionTypeAsync(u.RequireCompanyId(), id, name, body.SortOrder, body.IsActive);
            return res.IsError ? ToErrorResult(res.Error!) : Results.Ok(res.Value);
        }

        public async Task<IResult> AssigneesAsync(ClaimsPrincipal u)
        {
            if (Gate(u) is IResult no) return no;
            return Results.Ok(await _repo.ListAssigneesAsync(u.RequireCompanyId()));
        }

        public async Task<IResult> ListActionsAsync(string? status, string? assigned, int? customerId, int? branchId,
            DateTime? outcomeFrom, DateTime? outcomeTo, string? q, int? page, int? size,
            string? sortBy, string? sortDir, ClaimsPrincipal u, CancellationToken ct)
        {
            if (Gate(u) is IResult no) return no;
            if (!TryParseSort(sortBy, sortDir, ActionSortKeys, true, out var sort, out var sortErr)) return sortErr!;
            if (outcomeFrom != null && outcomeTo != null && outcomeFrom.Value.Date > outcomeTo.Value.Date)
                return FieldError("outcomeFrom", "The start date must be on or before the end date.");
            var res = await _repo.ListActionsAsync(u.RequireCompanyId(), u.Actor(), status, assigned, customerId, branchId,
                outcomeFrom, outcomeTo, q, page, size, sort, ct);
            return res.IsError ? ToErrorResult(res.Error!) : Results.Ok(res.Value);
        }

        public async Task<IResult> GetActionAsync(int id, ClaimsPrincipal u)
        {
            if (Gate(u) is IResult no) return no;
            var a = await _repo.GetActionAsync(u.RequireCompanyId(), u.Actor(), id);
            return a == null ? NotFound("The retention action") : Results.Ok(a);
        }

        /// <summary>Final round P7: why this customer, as frozen when the action was created.</summary>
        public async Task<IResult> GetActionEvidenceAsync(int id, ClaimsPrincipal u, CancellationToken ct)
        {
            if (Gate(u) is IResult no) return no;
            var e = await _repo.GetActionEvidenceAsync(u.RequireCompanyId(), u.Actor(), id, ct);
            return e == null ? NotFound("The retention action") : Results.Ok(e);
        }

        public async Task<IResult> CreateActionAsync(ActionSave body, ClaimsPrincipal u)
        {
            if (Gate(u) is IResult no) return no;
            if (!u.IsInRole(AppRoles.Manager)) return Forbidden("Only a manager logs retention actions.");
            var why = Clean(body.Justification);
            if (why == null || why.Length < 15) return FieldError("justification", "Write why this action fits this customer.");
            if (why.Length > 500) return FieldError("justification", "Keep it under 500 characters.");
            var source = Clean(body.InsightSource);
            if (source == null || !InsightSources.All.Contains(source)) return FieldError("insightSource", "Pick the KPI or graph this is based on.");
            if (body.DueDate == null) return FieldError("dueDate", "Pick a due date.");
            if (body.DueDate.Value.Date < StoreClock.Today) return FieldError("dueDate", "The due date can't be in the past.");

            var res = await _repo.CreateActionAsync(u.RequireCompanyId(), u.Actor(), body.CustomerId, body.ActionTypeId,
                source, why, body.AssignedToUserId, body.DueDate.Value);
            return res.IsError ? ToErrorResult(res.Error!) : Results.Created($"/tenant/retention/actions/{res.Value!.ActionId}", res.Value);
        }

        public async Task<IResult> RecordOutcomeAsync(int id, OutcomeSave body, ClaimsPrincipal u)
        {
            if (Gate(u) is IResult no) return no;
            if (u.IsInRole(AppRoles.AdminClient)) return Forbidden("The Admin Client reads retention actions only.");
            var outcome = Clean(body.Outcome);
            if (outcome == null || !RetentionStatus.Outcomes.Contains(outcome)) return FieldError("outcome", "Pick Retained, No response or Lost.");
            var notes = Clean(body.Notes);
            if (outcome == RetentionStatus.Lost && notes == null) return FieldError("notes", "Write what happened before marking this Lost.");
            if (notes is { Length: > 500 }) return FieldError("notes", "Keep the notes under 500 characters.");

            var res = await _repo.RecordOutcomeAsync(u.RequireCompanyId(), u.Actor(), id, outcome, notes);
            return res.IsError ? ToErrorResult(res.Error!) : Results.Ok(res.Value);
        }
    }
}
