using System.Security.Claims;
using Aperture.api.Auth;
using Aperture.domain.entities;
using Aperture.infrastructure.data;
using Aperture.infrastructure.identity;
using Aperture.infrastructure.services;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using static Aperture.api.Endpoints.Tenant.TenantApi;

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

    /// <summary>
    /// UC-07 Retention (Lab 2, Phase 12): action types (a store list), retention actions and their outcomes.
    /// Standard and up only. Manager: logs actions and records outcomes. Staff: sees and records outcomes only on actions
    /// assigned to them. Admin Client: reads, and keeps the action types list.
    /// </summary>
    public static class RetentionEndpoints
    {
        /// <summary>Retention actions due: pending, assigned to the user, due within this many days or past (plan Phase 12).</summary>
        public const int DueSoonDays = 2;

        public static IQueryable<RetentionActionView> Views(IQueryable<RetentionAction> q, DateTime today) =>
            q.Select(a => new RetentionActionView(a.ActionId, a.CustomerId, a.Customer!.CustomerName, a.ActionTypeId, a.ActionType!.Name,
                a.InsightSource, a.RiskReasons, a.Justification, a.AssignedToUserId, a.AssignedToName, a.DueDate, a.Status,
                a.Status == RetentionStatus.Pending && a.DueDate < today, a.OutcomeNotes, a.OutcomeAt, a.OutcomeByName,
                a.CreatedByName, a.CreatedAt));

        private static IResult Field(string message, string field, int status = 400) =>
            FieldError(field, message, status);

        private static readonly string[] ActionSortKeys = { "createdAt", "dueDate", "customerName", "status", "outcomeAt" };

        private static RetentionActionTypeDto ToDto(RetentionActionType x) => new(x.ActionTypeId, x.Name, x.Code, x.SortOrder, x.IsActive);

        private static IResult? Gate(ClaimsPrincipal u) =>
            u.IsStandardOrUp() ? null : Forbidden("Retention comes with the Standard and Premium plans.");

        public static void MapRetentionEndpoints(this RouteGroupBuilder tenant)
        {
            // ---------- action types: a store list (Store settings → Retention actions) ----------
            tenant.MapGet("/retention/action-types", async (string? q, bool? includeInactive, int? page, int? size, ITenantDbContextFactory f, ClaimsPrincipal u) =>
            {
                if (Gate(u) is IResult no) return no;
                await using var db = await f.OpenAsync(u);
                var query = db.RetentionActionTypes.AsNoTracking().Where(x => includeInactive == true || x.IsActive);
                if (Clean(q) is string term) query = query.Where(x => x.Name.Contains(term));
                return Results.Ok(await query.OrderBy(x => x.SortOrder).ThenBy(x => x.Name)
                    .Select(x => new RetentionActionTypeDto(x.ActionTypeId, x.Name, x.Code, x.SortOrder, x.IsActive))
                    .ToPagedAsync(page, size));
            });

            tenant.MapPost("/retention/action-types", async (ActionTypeSave body, ITenantDbContextFactory f, ClaimsPrincipal u) =>
            {
                if (Gate(u) is IResult no) return no;
                var name = Clean(body.Name);
                if (name == null || name.Length > 60) return BadRequest("Enter an action name (60 characters or fewer).");
                await using var db = await f.OpenAsync(u);
                if (await db.RetentionActionTypes.AsNoTracking().AnyAsync(x => x.Name == name)) return Conflict($"An action named '{name}' already exists.");
                var row = new RetentionActionType { Name = name, SortOrder = body.SortOrder, IsActive = body.IsActive };
                db.RetentionActionTypes.Add(row);
                await db.SaveChangesAsync();
                return Results.Created($"/tenant/retention/action-types/{row.ActionTypeId}", ToDto(row));
            }).RequireAuthorization(Policies.AdminClient);

            tenant.MapPut("/retention/action-types/{id:int}", async (int id, ActionTypeSave body, ITenantDbContextFactory f, ClaimsPrincipal u) =>
            {
                if (Gate(u) is IResult no) return no;
                var name = Clean(body.Name);
                if (name == null || name.Length > 60) return BadRequest("Enter an action name (60 characters or fewer).");
                await using var db = await f.OpenAsync(u);
                var row = await db.RetentionActionTypes.FindAsync(id);
                if (row == null) return NotFound("The action type");
                if (await db.RetentionActionTypes.AsNoTracking().AnyAsync(x => x.Name == name && x.ActionTypeId != id)) return Conflict($"An action named '{name}' already exists.");
                if (row.Code != null && !body.IsActive) return BadRequest($"'{row.Name}' is used by the program and can't be turned off. You can rename it.");
                row.Name = name; row.SortOrder = body.SortOrder; row.IsActive = body.IsActive;
                await db.SaveChangesAsync();
                return Results.Ok(ToDto(row));
            }).RequireAuthorization(Policies.AdminClient);

            // ---------- who an action can be assigned to: the store's active Staff and Managers ----------
            tenant.MapGet("/retention/assignees", async (MasterCrmDbContext master, ClaimsPrincipal u) =>
            {
                if (Gate(u) is IResult no) return no;
                var companyId = u.RequireCompanyId();
                // the people and their roles in one statement (PERF-10)
                var people = await UserEndpoints.WithRole(master,
                    master.Users.AsNoTracking().Where(x => x.CompanyId == companyId && x.IsActive).OrderBy(x => x.FullName).Take(200)).ToListAsync();
                var list = new List<Assignee>();
                foreach (var p in people)
                {
                    var role = p.Role ?? "";
                    if (role is AppRoles.Staff or AppRoles.Manager) list.Add(new Assignee(p.User.Id, p.User.FullName, role));
                }
                return Results.Ok(list);
            }).RequireAuthorization(Policies.ManagerOrAdmin);

            // ---------- actions ----------
            // status: Pending, Retained, No response, Lost (empty: all). assigned: mine or everyone (Staff: always mine).
            // outcomeFrom / outcomeTo (task 7.1): actions given a non-Pending outcome in [outcomeFrom, outcomeTo] inclusive.
            tenant.MapGet("/retention/actions", async (string? status, string? assigned, int? customerId, int? branchId,
                DateTime? outcomeFrom, DateTime? outcomeTo, string? q, int? page, int? size,
                string? sortBy, string? sortDir, ITenantDbContextFactory f, ClaimsPrincipal u, CancellationToken ct) =>
            {
                if (Gate(u) is IResult no) return no;
                if (!TryParseSort(sortBy, sortDir, ActionSortKeys, true, out var sort, out var sortErr)) return sortErr!;
                if (outcomeFrom != null && outcomeTo != null && outcomeFrom.Value.Date > outcomeTo.Value.Date)
                    return FieldError("outcomeFrom", "The start date must be on or before the end date.");
                await using var db = await f.OpenAsync(u);
                var (scopeBranch, scopeErr) = await ResolveBranchScopeAsync(db, u, branchId, ct);
                if (scopeErr != null) return scopeErr;
                var me = u.GetUserId();
                var query = db.RetentionActions.AsNoTracking().AsQueryable();
                if (scopeBranch != null) query = query.Where(a => a.BranchId == scopeBranch.Value);
                var mine = u.IsInRole(AppRoles.Staff) || string.Equals(Clean(assigned), "mine", StringComparison.OrdinalIgnoreCase);
                if (mine) query = query.Where(a => a.AssignedToUserId == me);
                if (Clean(status) is string st) query = query.Where(a => a.Status == st);
                if (outcomeFrom != null || outcomeTo != null)
                {
                    query = query.Where(a => a.Status != RetentionStatus.Pending && a.OutcomeAt != null);
                    if (outcomeFrom != null) query = query.Where(a => a.OutcomeAt >= outcomeFrom.Value.Date);
                    if (outcomeTo != null) { var end = outcomeTo.Value.Date.AddDays(1); query = query.Where(a => a.OutcomeAt < end); }
                }
                if (customerId != null) query = query.Where(a => a.CustomerId == customerId);
                if (Clean(q) is string term)
                    query = query.Where(a => a.Customer!.CustomerName.Contains(term) || a.ActionType!.Name.Contains(term) || a.Justification.Contains(term));
                var ordered = sort.Key switch
                {
                    "dueDate" => sort.Descending ? query.OrderByDescending(a => a.DueDate).ThenByDescending(a => a.ActionId) : query.OrderBy(a => a.DueDate).ThenBy(a => a.ActionId),
                    "customerName" => sort.Descending ? query.OrderByDescending(a => a.Customer!.CustomerName).ThenByDescending(a => a.ActionId) : query.OrderBy(a => a.Customer!.CustomerName).ThenBy(a => a.ActionId),
                    "status" => sort.Descending ? query.OrderByDescending(a => a.Status).ThenByDescending(a => a.CreatedAt) : query.OrderBy(a => a.Status).ThenByDescending(a => a.CreatedAt),
                    "outcomeAt" => sort.Descending ? query.OrderByDescending(a => a.OutcomeAt).ThenByDescending(a => a.ActionId) : query.OrderBy(a => a.OutcomeAt).ThenBy(a => a.ActionId),
                    "createdAt" => sort.Descending ? query.OrderByDescending(a => a.CreatedAt).ThenByDescending(a => a.ActionId) : query.OrderBy(a => a.CreatedAt).ThenBy(a => a.ActionId),
                    _ => sort.Descending ? query.OrderByDescending(a => a.CreatedAt).ThenByDescending(a => a.ActionId) : query.OrderBy(a => a.CreatedAt).ThenBy(a => a.ActionId)
                };
                return Results.Ok(await Views(ordered, StoreClock.Today).ToPagedAsync(page, size));
            });

            tenant.MapGet("/retention/actions/{id:int}", async (int id, ITenantDbContextFactory f, ClaimsPrincipal u) =>
            {
                if (Gate(u) is IResult no) return no;
                await using var db = await f.OpenAsync(u);
                var a = await Views(db.RetentionActions.AsNoTracking().Where(x => x.ActionId == id), StoreClock.Today).FirstOrDefaultAsync();
                if (a == null || (u.IsInRole(AppRoles.Staff) && a.AssignedToUserId != u.GetUserId())) return NotFound("The retention action");
                return Results.Ok(a);
            });

            // Log action (Manager): the reasons are copied from the risk view now and never recomputed.
            tenant.MapPost("/retention/actions", async (ActionSave body, ITenantDbContextFactory f, UserManager<ApplicationUser> um, ClaimsPrincipal u) =>
            {
                if (Gate(u) is IResult no) return no;
                if (!u.IsInRole(AppRoles.Manager)) return Forbidden("Only a manager logs retention actions.");
                var why = Clean(body.Justification);
                if (why == null || why.Length < 15) return Field("Write why this action fits this customer.", "justification");
                if (why.Length > 500) return Field("Keep it under 500 characters.", "justification");
                var source = Clean(body.InsightSource);
                if (source == null || !InsightSources.All.Contains(source)) return Field("Pick the KPI or graph this is based on.", "insightSource");
                if (body.DueDate == null) return Field("Pick a due date.", "dueDate");
                if (body.DueDate.Value.Date < StoreClock.Today) return Field("The due date can't be in the past.", "dueDate");

                await using var db = await f.OpenAsync(u);
                var customer = await db.Customers.FirstOrDefaultAsync(c => c.CustomerId == body.CustomerId && c.IsActive);
                if (customer == null) return NotFound("The customer");
                var type = await db.RetentionActionTypes.FirstOrDefaultAsync(t => t.ActionTypeId == body.ActionTypeId && t.IsActive);
                if (type == null) return Field("Pick an action.", "actionTypeId");
                if (type.Code == ActionTypeCodes.EmailOffer)   // phase 8: an email offer is logged by sending it (At risk › Email offer)
                    return Field("Send an email offer from At risk › Email offer, so the email goes with it.", "actionTypeId");
                var assignee = Clean(body.AssignedToUserId) is string aid ? await um.FindByIdAsync(aid) : null;
                if (assignee == null || assignee.CompanyId != u.RequireCompanyId() || !assignee.IsActive) return Field("Pick who will do it.", "assignedToUserId");
                var role = (await um.GetRolesAsync(assignee)).FirstOrDefault();
                if (role is not (AppRoles.Staff or AppRoles.Manager)) return Field("Assign it to Staff or a Manager.", "assignedToUserId");
                if (await db.RetentionActions.AnyAsync(a => a.CustomerId == customer.CustomerId && a.Status == RetentionStatus.Pending))
                    return Field($"{customer.CustomerName} already has a pending action. Record its outcome first.", "customerId", 409);

                var reasons = await db.CustomerRisk.AsNoTracking().Where(r => r.CustomerId == customer.CustomerId).Select(r => r.Reasons).FirstOrDefaultAsync();
                var actor = u.Actor();
                var row = new RetentionAction
                {
                    CustomerId = customer.CustomerId, ActionTypeId = type.ActionTypeId, InsightSource = source, RiskReasons = reasons,
                    Justification = why, AssignedToUserId = assignee.Id, AssignedToName = assignee.FullName, DueDate = body.DueDate.Value.Date,
                    Status = RetentionStatus.Pending, CreatedByUserId = actor.UserId, CreatedByName = actor.Name, CreatedAt = StoreClock.Now,
                    BranchId = actor.BranchId
                };
                db.RetentionActions.Add(row);
                try { await db.SaveChangesAsync(); }
                catch (DbUpdateException)   // two managers at once: the one-pending index refuses the second
                {
                    return Field($"{customer.CustomerName} already has a pending action. Record its outcome first.", "customerId", 409);
                }
                var view = await Views(db.RetentionActions.AsNoTracking().Where(x => x.ActionId == row.ActionId), StoreClock.Today).FirstAsync();
                return Results.Created($"/tenant/retention/actions/{row.ActionId}", view);
            });

            // Record outcome: Retained, No response or Lost (notes required for Lost). Manager, or the Staff it is assigned to.
            tenant.MapPost("/retention/actions/{id:int}/outcome", async (int id, OutcomeSave body, ITenantDbContextFactory f, ClaimsPrincipal u) =>
            {
                if (Gate(u) is IResult no) return no;
                if (u.IsInRole(AppRoles.AdminClient)) return Forbidden("The Admin Client reads retention actions only.");
                var outcome = Clean(body.Outcome);
                if (outcome == null || !RetentionStatus.Outcomes.Contains(outcome)) return Field("Pick Retained, No response or Lost.", "outcome");
                var notes = Clean(body.Notes);
                if (outcome == RetentionStatus.Lost && notes == null) return Field("Write what happened before marking this Lost.", "notes");
                if (notes is { Length: > 500 }) return Field("Keep the notes under 500 characters.", "notes");
                await using var db = await f.OpenAsync(u);
                var row = await db.RetentionActions.FirstOrDefaultAsync(a => a.ActionId == id);
                var actor = u.Actor();
                if (row == null || (u.IsInRole(AppRoles.Staff) && row.AssignedToUserId != actor.UserId)) return NotFound("The retention action");
                if (row.Status != RetentionStatus.Pending) return Conflict($"This action already has its outcome: {row.Status}.");
                row.Status = outcome;
                row.OutcomeNotes = notes;
                row.OutcomeAt = StoreClock.Now;
                row.OutcomeByName = actor.Name;
                await db.SaveChangesAsync();
                return Results.Ok(await Views(db.RetentionActions.AsNoTracking().Where(x => x.ActionId == id), StoreClock.Today).FirstAsync());
            });
        }

        /// <summary>Pending actions assigned to the user, due within DueSoonDays or past (Follow-ups, the sidebar badge).</summary>
        public static IQueryable<RetentionAction> DueFor(TenantCrmDbContext db, string userId) =>
            db.RetentionActions.AsNoTracking().Where(a => a.Status == RetentionStatus.Pending && a.AssignedToUserId == userId
                && a.DueDate <= StoreClock.Today.AddDays(DueSoonDays));
    }
}
