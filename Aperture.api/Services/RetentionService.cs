using System.Security.Claims;
using Aperture.Api.Auth;
using Aperture.Api.Endpoints.Tenant;
using Aperture.Domain.Entities;
using Aperture.Infrastructure.Data;
using Aperture.Infrastructure.Identity;
using Aperture.Infrastructure.Tenancy;
using Aperture.Infrastructure.Time;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using static Aperture.Api.Endpoints.Tenant.TenantApi;

namespace Aperture.Api.Services
{
    /// <summary>
    /// UC-07 Retention action types, assignees, actions and outcomes (extracted from RetentionEndpoints in Phase 8).
    /// </summary>
    public sealed class RetentionService
    {
        public const int DueSoonDays = 2;
        private static readonly string[] ActionSortKeys = { "createdAt", "dueDate", "customerName", "status", "outcomeAt" };

        private readonly ITenantDbContextFactory _factory;
        private readonly MasterCrmDbContext _master;
        private readonly UserManager<ApplicationUser> _users;

        public RetentionService(ITenantDbContextFactory factory, MasterCrmDbContext master, UserManager<ApplicationUser> users)
        {
            _factory = factory;
            _master = master;
            _users = users;
        }

        public static IQueryable<RetentionActionView> Views(IQueryable<RetentionAction> q, DateTime today) =>
            q.Select(a => new RetentionActionView(a.ActionId, a.CustomerId, a.Customer!.CustomerName, a.ActionTypeId, a.ActionType!.Name,
                a.InsightSource, a.RiskReasons, a.Justification, a.AssignedToUserId, a.AssignedToName, a.DueDate, a.Status,
                a.Status == RetentionStatus.Pending && a.DueDate < today, a.OutcomeNotes, a.OutcomeAt, a.OutcomeByName,
                a.CreatedByName, a.CreatedAt));

        /// <summary>Pending actions assigned to the user, due within DueSoonDays or past (Follow-ups, the sidebar badge).</summary>
        public static IQueryable<RetentionAction> DueFor(TenantCrmDbContext db, string userId) =>
            db.RetentionActions.AsNoTracking().Where(a => a.Status == RetentionStatus.Pending && a.AssignedToUserId == userId
                && a.DueDate <= StoreClock.Today.AddDays(DueSoonDays));

        private static RetentionActionTypeDto ToDto(RetentionActionType x) => new(x.ActionTypeId, x.Name, x.Code, x.SortOrder, x.IsActive);

        private static IResult? Gate(ClaimsPrincipal u) =>
            u.IsStandardOrUp() ? null : Forbidden("Retention comes with the Standard and Premium plans.");

        public async Task<IResult> ListActionTypesAsync(string? q, bool? includeInactive, int? page, int? size, ClaimsPrincipal u)
        {
            if (Gate(u) is IResult no) return no;
            await using var db = await _factory.OpenAsync(u);
            var query = db.RetentionActionTypes.AsNoTracking().Where(x => includeInactive == true || x.IsActive);
            if (Clean(q) is string term) query = query.Where(x => x.Name.Contains(term));
            return Results.Ok(await query.OrderBy(x => x.SortOrder).ThenBy(x => x.Name)
                .Select(x => new RetentionActionTypeDto(x.ActionTypeId, x.Name, x.Code, x.SortOrder, x.IsActive))
                .ToPagedAsync(page, size));
        }

        public async Task<IResult> CreateActionTypeAsync(ActionTypeSave body, ClaimsPrincipal u)
        {
            if (Gate(u) is IResult no) return no;
            var name = Clean(body.Name);
            if (name == null || name.Length > 60) return FieldError("name", "Enter an action name (60 characters or fewer).");
            await using var db = await _factory.OpenAsync(u);
            if (await db.RetentionActionTypes.AsNoTracking().AnyAsync(x => x.Name == name)) return FieldError("name", $"An action named '{name}' already exists.", 409);
            var row = new RetentionActionType { Name = name, SortOrder = body.SortOrder, IsActive = body.IsActive };
            db.RetentionActionTypes.Add(row);
            await db.SaveChangesAsync();
            return Results.Created($"/tenant/retention/action-types/{row.ActionTypeId}", ToDto(row));
        }

        public async Task<IResult> UpdateActionTypeAsync(int id, ActionTypeSave body, ClaimsPrincipal u)
        {
            if (Gate(u) is IResult no) return no;
            var name = Clean(body.Name);
            if (name == null || name.Length > 60) return FieldError("name", "Enter an action name (60 characters or fewer).");
            await using var db = await _factory.OpenAsync(u);
            var row = await db.RetentionActionTypes.FindAsync(id);
            if (row == null) return NotFound("The action type");
            if (await db.RetentionActionTypes.AsNoTracking().AnyAsync(x => x.Name == name && x.ActionTypeId != id))
                return FieldError("name", $"An action named '{name}' already exists.", 409);
            if (row.Code != null && !body.IsActive)
                return FieldError("isActive", $"'{row.Name}' is used by the program and can't be turned off. You can rename it.");
            row.Name = name; row.SortOrder = body.SortOrder; row.IsActive = body.IsActive;
            await db.SaveChangesAsync();
            return Results.Ok(ToDto(row));
        }

        public async Task<IResult> AssigneesAsync(ClaimsPrincipal u)
        {
            if (Gate(u) is IResult no) return no;
            var companyId = u.RequireCompanyId();
            var people = await UserEndpoints.WithRole(_master,
                _master.Users.AsNoTracking().Where(x => x.CompanyId == companyId && x.IsActive).OrderBy(x => x.FullName).Take(200)).ToListAsync();
            var list = new List<Assignee>();
            foreach (var p in people)
            {
                var role = p.Role ?? "";
                if (role is AppRoles.Staff or AppRoles.Manager) list.Add(new Assignee(p.User.Id, p.User.FullName, role));
            }
            return Results.Ok(list);
        }

        public async Task<IResult> ListActionsAsync(string? status, string? assigned, int? customerId, int? branchId,
            DateTime? outcomeFrom, DateTime? outcomeTo, string? q, int? page, int? size,
            string? sortBy, string? sortDir, ClaimsPrincipal u, CancellationToken ct)
        {
            if (Gate(u) is IResult no) return no;
            if (!TryParseSort(sortBy, sortDir, ActionSortKeys, true, out var sort, out var sortErr)) return sortErr!;
            if (outcomeFrom != null && outcomeTo != null && outcomeFrom.Value.Date > outcomeTo.Value.Date)
                return FieldError("outcomeFrom", "The start date must be on or before the end date.");
            await using var db = await _factory.OpenAsync(u);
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
            return Results.Ok(await Views(ordered, StoreClock.Today).ToPagedAsync(page, size, ct));
        }

        public async Task<IResult> GetActionAsync(int id, ClaimsPrincipal u)
        {
            if (Gate(u) is IResult no) return no;
            await using var db = await _factory.OpenAsync(u);
            var a = await Views(db.RetentionActions.AsNoTracking().Where(x => x.ActionId == id), StoreClock.Today).FirstOrDefaultAsync();
            if (a == null || (u.IsInRole(AppRoles.Staff) && a.AssignedToUserId != u.GetUserId())) return NotFound("The retention action");
            return Results.Ok(a);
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

            await using var db = await _factory.OpenAsync(u);
            var customer = await db.Customers.FirstOrDefaultAsync(c => c.CustomerId == body.CustomerId && c.IsActive);
            if (customer == null) return NotFound("The customer");
            var type = await db.RetentionActionTypes.FirstOrDefaultAsync(t => t.ActionTypeId == body.ActionTypeId && t.IsActive);
            if (type == null) return FieldError("actionTypeId", "Pick an action.");
            if (type.Code == ActionTypeCodes.EmailOffer)
                return FieldError("actionTypeId", "Send an email offer from At risk › Email offer, so the email goes with it.");
            var assignee = Clean(body.AssignedToUserId) is string aid ? await _users.FindByIdAsync(aid) : null;
            if (assignee == null || assignee.CompanyId != u.RequireCompanyId() || !assignee.IsActive) return FieldError("assignedToUserId", "Pick who will do it.");
            var role = (await _users.GetRolesAsync(assignee)).FirstOrDefault();
            if (role is not (AppRoles.Staff or AppRoles.Manager)) return FieldError("assignedToUserId", "Assign it to Staff or a Manager.");
            if (await db.RetentionActions.AnyAsync(a => a.CustomerId == customer.CustomerId && a.Status == RetentionStatus.Pending))
                return FieldError("customerId", $"{customer.CustomerName} already has a pending action. Record its outcome first.", 409);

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
            catch (DbUpdateException)
            {
                return FieldError("customerId", $"{customer.CustomerName} already has a pending action. Record its outcome first.", 409);
            }
            var view = await Views(db.RetentionActions.AsNoTracking().Where(x => x.ActionId == row.ActionId), StoreClock.Today).FirstAsync();
            return Results.Created($"/tenant/retention/actions/{row.ActionId}", view);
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
            await using var db = await _factory.OpenAsync(u);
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
        }
    }
}
