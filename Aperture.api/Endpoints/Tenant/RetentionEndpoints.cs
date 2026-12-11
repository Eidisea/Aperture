using System.Security.Claims;
using Aperture.api.Auth;
using Aperture.api.Services;

namespace Aperture.api.Endpoints.Tenant
{
    public sealed record ActionTypeSave(string Name, short SortOrder, bool IsActive);
    public sealed record RetentionActionTypeDto(int ActionTypeId, string Name, string? Code, short SortOrder, bool IsActive);

    public sealed record ActionSave(int CustomerId, int ActionTypeId, string? InsightSource, string? Justification,
        string? AssignedToUserId, DateTime? DueDate);

    public sealed record OutcomeSave(string? Outcome, string? Notes);

    public sealed record Assignee(string UserId, string FullName, string Role);

    public sealed record RetentionActionView(int ActionId, int CustomerId, string CustomerName, int ActionTypeId, string ActionType,
        string InsightSource, string? RiskReasons, string Justification, string AssignedToUserId, string AssignedToName,
        DateTime DueDate, string Status, bool Overdue, string? OutcomeNotes, DateTime? OutcomeAt, string? OutcomeByName,
        string CreatedByName, DateTime CreatedAt);

    /// <summary>UC-07 Retention action types, actions and outcomes (thin route map delegating to RetentionService).</summary>
    public static class RetentionEndpoints
    {
        public static void MapRetentionEndpoints(this RouteGroupBuilder tenant)
        {
            tenant.MapGet("/retention/action-types", (string? q, bool? includeInactive, int? page, int? size, RetentionService svc, ClaimsPrincipal u) =>
                svc.ListActionTypesAsync(q, includeInactive, page, size, u));

            tenant.MapPost("/retention/action-types", (ActionTypeSave body, RetentionService svc, ClaimsPrincipal u) =>
                svc.CreateActionTypeAsync(body, u)).RequireAuthorization(Policies.AdminClient);

            tenant.MapPut("/retention/action-types/{id:int}", (int id, ActionTypeSave body, RetentionService svc, ClaimsPrincipal u) =>
                svc.UpdateActionTypeAsync(id, body, u)).RequireAuthorization(Policies.AdminClient);

            tenant.MapGet("/retention/assignees", (RetentionService svc, ClaimsPrincipal u) =>
                svc.AssigneesAsync(u)).RequireAuthorization(Policies.ManagerOrAdmin);

            tenant.MapGet("/retention/actions", (string? status, string? assigned, int? customerId, int? branchId,
                DateTime? outcomeFrom, DateTime? outcomeTo, string? q, int? page, int? size,
                string? sortBy, string? sortDir, RetentionService svc, ClaimsPrincipal u, CancellationToken ct) =>
                svc.ListActionsAsync(status, assigned, customerId, branchId, outcomeFrom, outcomeTo, q, page, size, sortBy, sortDir, u, ct));

            tenant.MapGet("/retention/actions/{id:int}", (int id, RetentionService svc, ClaimsPrincipal u) =>
                svc.GetActionAsync(id, u));

            tenant.MapPost("/retention/actions", (ActionSave body, RetentionService svc, ClaimsPrincipal u) =>
                svc.CreateActionAsync(body, u));

            tenant.MapPost("/retention/actions/{id:int}/outcome", (int id, OutcomeSave body, RetentionService svc, ClaimsPrincipal u) =>
                svc.RecordOutcomeAsync(id, body, u));
        }
    }
}
