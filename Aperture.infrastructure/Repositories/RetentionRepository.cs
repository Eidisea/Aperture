using Aperture.Domain.Entities;
using Aperture.Domain.Entities.Manager.ReportsAndAnalytics;
using Aperture.Domain.Interfaces;
using Aperture.Domain.Models.Common;
using Aperture.Domain.Models.Retention;
using Aperture.Domain.Rules;
using Aperture.Infrastructure.Data;
using Aperture.Infrastructure.Identity;
using Aperture.Infrastructure.Tenancy;
using Aperture.Infrastructure.Time;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using static Aperture.Infrastructure.Repositories.RepoHelpers;
using static Aperture.Infrastructure.Repositories.SharedQueryHelpers;

namespace Aperture.Infrastructure.Repositories
{
    public sealed class RetentionRepository : IRetentionRepository
    {
        private readonly ITenantDbContextFactory _factory;
        private readonly MasterCrmDbContext _master;
        private readonly UserManager<ApplicationUser> _users;

        public RetentionRepository(ITenantDbContextFactory factory, MasterCrmDbContext master, UserManager<ApplicationUser> users)
        {
            _factory = factory;
            _master = master;
            _users = users;
        }

        private static RetentionActionTypeDto ToDto(RetentionActionType x) => new(x.ActionTypeId, x.Name, x.Code, x.SortOrder, x.IsActive);

        public async Task<Paged<RetentionActionTypeDto>> ListActionTypesAsync(int companyId, string? q, bool includeInactive, int? page, int? size)
        {
            await using var db = await _factory.CreateAsync(companyId);
            var query = db.RetentionActionTypes.AsNoTracking().Where(x => includeInactive || x.IsActive);
            if (Clean(q) is string term) query = query.Where(x => x.Name.Contains(term));
            return await query.OrderBy(x => x.SortOrder).ThenBy(x => x.Name)
                .Select(x => new RetentionActionTypeDto(x.ActionTypeId, x.Name, x.Code, x.SortOrder, x.IsActive))
                .ToPagedAsync(page, size);
        }

        public async Task<RepoResult<RetentionActionTypeDto>> CreateActionTypeAsync(int companyId, string name, short sortOrder, bool isActive)
        {
            await using var db = await _factory.CreateAsync(companyId);
            if (await db.RetentionActionTypes.AsNoTracking().AnyAsync(x => x.Name == name))
                return RepoResult<RetentionActionTypeDto>.Fail(RepoErrors.Field("name", $"An action named '{name}' already exists.", 409));
            var row = new RetentionActionType { Name = name, SortOrder = sortOrder, IsActive = isActive };
            db.RetentionActionTypes.Add(row);
            await db.SaveChangesAsync();
            return RepoResult<RetentionActionTypeDto>.Ok(ToDto(row));
        }

        public async Task<RepoResult<RetentionActionTypeDto>> UpdateActionTypeAsync(int companyId, int id, string name, short sortOrder, bool isActive)
        {
            await using var db = await _factory.CreateAsync(companyId);
            var row = await db.RetentionActionTypes.FindAsync(id);
            if (row == null) return RepoResult<RetentionActionTypeDto>.Fail(RepoErrors.NotFound("The action type"));
            if (await db.RetentionActionTypes.AsNoTracking().AnyAsync(x => x.Name == name && x.ActionTypeId != id))
                return RepoResult<RetentionActionTypeDto>.Fail(RepoErrors.Field("name", $"An action named '{name}' already exists.", 409));
            if (row.Code != null && !isActive)
                return RepoResult<RetentionActionTypeDto>.Fail(RepoErrors.Field("isActive", $"'{row.Name}' is used by the program and can't be turned off. You can rename it."));
            row.Name = name; row.SortOrder = sortOrder; row.IsActive = isActive;
            await db.SaveChangesAsync();
            return RepoResult<RetentionActionTypeDto>.Ok(ToDto(row));
        }

        public async Task<List<Assignee>> ListAssigneesAsync(int companyId)
        {
            var people = await WithRole(_master,
                _master.Users.AsNoTracking().Where(x => x.CompanyId == companyId && x.IsActive).OrderBy(x => x.FullName).Take(200)).ToListAsync();
            var list = new List<Assignee>();
            foreach (var p in people)
            {
                var role = p.Role ?? "";
                if (role is AppRoles.Staff or AppRoles.Manager) list.Add(new Assignee(p.User.Id, p.User.FullName, role));
            }
            return list;
        }

        public async Task<RepoResult<Paged<RetentionActionView>>> ListActionsAsync(
            int companyId, Actor actor, string? status, string? assigned, int? customerId, int? branchId,
            DateTime? outcomeFrom, DateTime? outcomeTo, string? q, int? page, int? size, SortRequest sort, CancellationToken ct = default)
        {
            await using var db = await _factory.CreateAsync(companyId);
            var (scopeBranch, scopeErr) = await ResolveBranchScopeAsync(db, actor, branchId, ct);
            if (scopeErr != null) return RepoResult<Paged<RetentionActionView>>.Fail(scopeErr);
            var me = actor.UserId;
            var query = db.RetentionActions.AsNoTracking().AsQueryable();
            if (scopeBranch != null) query = query.Where(a => a.BranchId == scopeBranch.Value);
            var mine = actor.Role == AppRoles.Staff || string.Equals(Clean(assigned), "mine", StringComparison.OrdinalIgnoreCase);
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
            return RepoResult<Paged<RetentionActionView>>.Ok(await RetentionViews(ordered, StoreClock.Today).ToPagedAsync(page, size, ct));
        }

        public async Task<RetentionActionView?> GetActionAsync(int companyId, Actor actor, int id)
        {
            await using var db = await _factory.CreateAsync(companyId);
            var a = await RetentionViews(db.RetentionActions.AsNoTracking().Where(x => x.ActionId == id), StoreClock.Today).FirstOrDefaultAsync();
            if (a == null || (actor.Role == AppRoles.Staff && a.AssignedToUserId != actor.UserId)) return null;
            return a;
        }

        public async Task<ActionEvidenceView?> GetActionEvidenceAsync(int companyId, Actor actor, int id, CancellationToken ct = default)
        {
            await using var db = await _factory.CreateAsync(companyId);
            return await ActionEvidenceAsync(db, actor, id, ct);
        }

        /// <summary>Final round P7: the action's frozen evidence. Staff see only actions assigned to them (privacy, RA 10173).</summary>
        internal static async Task<ActionEvidenceView?> ActionEvidenceAsync(TenantCrmDbContext db, Actor actor, int id, CancellationToken ct)
        {
            var a = await db.RetentionActions.AsNoTracking().Where(x => x.ActionId == id)
                .Select(x => new { x.ActionId, x.CustomerId, x.Customer!.CustomerName, x.CreatedAt, x.InsightSource, x.TriggeredRuleId, x.RiskReasons, x.AssignedToUserId })
                .FirstOrDefaultAsync(ct);
            if (a == null || (actor.Role == AppRoles.Staff && a.AssignedToUserId != actor.UserId)) return null;
            var rule = a.TriggeredRuleId == null ? null : await db.RetentionRules.AsNoTracking().Where(r => r.RuleId == a.TriggeredRuleId)
                .Select(r => new { r.Name, r.BusinessReason }).FirstOrDefaultAsync(ct);
            var codes = await db.RetentionActionReasons.AsNoTracking().Where(r => r.ActionId == id).OrderBy(r => r.ReasonId)
                .Select(r => r.Reason!.Code).ToListAsync(ct);
            var items = await db.RetentionActionEvidence.AsNoTracking().Where(e => e.ActionId == id).OrderBy(e => e.EvidenceId)
                .Select(e => new ActionEvidenceItem(e.EvidenceType, e.Metric, e.Operator, e.ObservedValue, e.Threshold, e.ThresholdSetting, e.RuleId,
                    e.SourceTable, e.SourceId, e.Summary, e.RecordedAt)).ToListAsync(ct);
            return new ActionEvidenceView(a.ActionId, a.CustomerId, a.CustomerName, a.CreatedAt, a.InsightSource, a.TriggeredRuleId, rule?.Name,
                rule?.BusinessReason, a.RiskReasons, codes, items);
        }

        public async Task<RepoResult<RetentionActionView>> CreateActionAsync(
            int companyId, Actor actor, int customerId, int actionTypeId, string insightSource,
            string justification, string? assignedToUserId, DateTime dueDate)
        {
            await using var db = await _factory.CreateAsync(companyId);
            var customer = await db.Customers.FirstOrDefaultAsync(c => c.CustomerId == customerId && c.IsActive);
            if (customer == null) return RepoResult<RetentionActionView>.Fail(RepoErrors.NotFound("The customer"));
            var type = await db.RetentionActionTypes.FirstOrDefaultAsync(t => t.ActionTypeId == actionTypeId && t.IsActive);
            if (type == null) return RepoResult<RetentionActionView>.Fail(RepoErrors.Field("actionTypeId", "Pick an action."));
            if (type.Code == ActionTypeCodes.EmailOffer)
                return RepoResult<RetentionActionView>.Fail(RepoErrors.Field("actionTypeId", "Send an email offer from At risk › Email offer, so the email goes with it."));
            var assignee = Clean(assignedToUserId) is string aid ? await _users.FindByIdAsync(aid) : null;
            if (assignee == null || assignee.CompanyId != companyId || !assignee.IsActive)
                return RepoResult<RetentionActionView>.Fail(RepoErrors.Field("assignedToUserId", "Pick who will do it."));
            var role = (await _users.GetRolesAsync(assignee)).FirstOrDefault();
            if (role is not (AppRoles.Staff or AppRoles.Manager))
                return RepoResult<RetentionActionView>.Fail(RepoErrors.Field("assignedToUserId", "Assign it to Staff or a Manager."));
            if (await db.RetentionActions.AnyAsync(a => a.CustomerId == customer.CustomerId && a.Status == RetentionStatus.Pending))
                return RepoResult<RetentionActionView>.Fail(RepoErrors.Field("customerId", $"{customer.CustomerName} already has a pending action. Record its outcome first.", 409));

            var risk = await db.CustomerRisk.AsNoTracking().Where(r => r.CustomerId == customer.CustomerId).Select(r => new { r.Reasons, r.Segment, r.MatchedRuleId }).FirstOrDefaultAsync();
            var reasons = risk?.Reasons;
            var row = new RetentionAction
            {
                CustomerId = customer.CustomerId, ActionTypeId = type.ActionTypeId, InsightSource = insightSource, RiskReasons = reasons,
                Justification = justification, AssignedToUserId = assignee.Id, DueDate = dueDate.Date,
                Status = RetentionStatus.Pending, CreatedByUserId = actor.UserId, CreatedAt = StoreClock.Now,
                BranchId = actor.BranchId, TriggeredRuleId = risk?.MatchedRuleId
            };
            db.RetentionActions.Add(row);
            foreach (var (reasonId, summary) in RiskReasonParser.Parse(reasons, risk?.Segment))
                db.RetentionActionReasons.Add(new RetentionActionReason { Action = row, ReasonId = reasonId, ObservedSummary = summary });
            // final round P7: freeze the rule conditions and values behind this action
            var evidence = await PromotionEvidence.LoadAsync(db, new[] { customer.CustomerId });
            db.RetentionActionEvidence.AddRange(PromotionEvidence.For(evidence, customer.CustomerId, row, await GetSettingsAsync(db)));
            try { await db.SaveChangesAsync(); }
            catch (DbUpdateException)
            {
                return RepoResult<RetentionActionView>.Fail(RepoErrors.Field("customerId", $"{customer.CustomerName} already has a pending action. Record its outcome first.", 409));
            }
            await MessagingRepository.NotifyAssignedRetentionActionAsync(db, row.ActionId, customer.CustomerId, customer.CustomerName, assignee.Id, actor);
            var view = await RetentionViews(db.RetentionActions.AsNoTracking().Where(x => x.ActionId == row.ActionId), StoreClock.Today).FirstAsync();
            return RepoResult<RetentionActionView>.Ok(view);
        }

        public async Task<RepoResult<RetentionActionView>> RecordOutcomeAsync(int companyId, Actor actor, int id, string outcome, string? notes)
        {
            await using var db = await _factory.CreateAsync(companyId);
            var row = await db.RetentionActions.FirstOrDefaultAsync(a => a.ActionId == id);
            if (row == null || (actor.Role == AppRoles.Staff && row.AssignedToUserId != actor.UserId))
                return RepoResult<RetentionActionView>.Fail(RepoErrors.NotFound("The retention action"));
            if (row.Status != RetentionStatus.Pending)
                return RepoResult<RetentionActionView>.Fail(RepoErrors.Conflict($"This action already has its outcome: {row.Status}."));
            row.Status = outcome;
            row.OutcomeNotes = notes;
            row.OutcomeAt = StoreClock.Now;
            row.OutcomeByUserId = actor.UserId;
            await db.SaveChangesAsync();
            return RepoResult<RetentionActionView>.Ok(await RetentionViews(db.RetentionActions.AsNoTracking().Where(x => x.ActionId == id), StoreClock.Today).FirstAsync());
        }
    }
}
