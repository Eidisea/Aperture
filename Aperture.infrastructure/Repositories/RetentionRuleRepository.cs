using System.Text.Json;
using Aperture.Domain.Entities;
using Aperture.Domain.Entities.AdminClient.StoreAdministration;
using Aperture.Domain.Interfaces;
using Aperture.Domain.Models.Common;
using Aperture.Domain.Models.Retention;
using Aperture.Domain.Rules;
using Aperture.Infrastructure.Data;
using Aperture.Infrastructure.Tenancy;
using Aperture.Infrastructure.Time;
using Microsoft.EntityFrameworkCore;

namespace Aperture.Infrastructure.Repositories
{
    /// <summary>
    /// Final round P6 (note 2): store retention rules. vw_CustomerRisk reads them on every query, so a saved change shows
    /// in the At risk list, counts, reports and graphs at once. Each change writes a RetentionRuleAudits row in the same save.
    /// </summary>
    public sealed class RetentionRuleRepository : IRetentionRuleRepository
    {
        private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
        private readonly ITenantDbContextFactory _factory;

        public RetentionRuleRepository(ITenantDbContextFactory factory) => _factory = factory;

        public async Task<List<RetentionRuleDto>> ListAsync(int companyId, CancellationToken ct = default)
        {
            await using var db = await _factory.CreateAsync(companyId);
            return await LoadAsync(db, null, ct);
        }

        public async Task<RepoResult<RetentionRuleDto>> CreateAsync(int companyId, Actor actor, RetentionRuleSave body, CancellationToken ct = default)
        {
            await using var db = await _factory.CreateAsync(companyId);
            if (await CheckLinksAsync(db, body, ct) is RepoError linkErr) return RepoResult<RetentionRuleDto>.Fail(linkErr);
            var name = body.Name!.Trim();
            if (await db.RetentionRules.AnyAsync(r => r.Name == name, ct))
                return RepoResult<RetentionRuleDto>.Fail(RepoErrors.Field("name", $"A rule named \"{name}\" already exists.", 409));

            var priority = body.Priority ?? (short)Math.Min(9999, ((await db.RetentionRules.MaxAsync(r => (short?)r.Priority, ct)) ?? 0) + 10);
            var rule = new RetentionRule
            {
                Name = name, Description = Clean(body.Description), BusinessReason = body.BusinessReason!.Trim(), Priority = priority,
                IsActive = body.IsActive ?? true, TargetSegment = body.TargetSegment!, ReasonKind = null,
                RecommendedActionTypeId = body.RecommendedActionTypeId, DefaultTemplateId = body.DefaultTemplateId,
                CooldownDays = body.CooldownDays, MinLifetimeValue = body.MinLifetimeValue,
                BlockIfOpenComplaint = body.BlockIfOpenComplaint ?? true,
                ExecutionMode = string.IsNullOrWhiteSpace(body.ExecutionMode) ? RuleExecutionModes.Manual : body.ExecutionMode.Trim(),
                AutoSendTemplateId = body.AutoSendTemplateId,
                IsSystemDefault = false, CreatedAt = StoreClock.Now,
                UpdatedAt = StoreClock.Now, UpdatedByUserId = actor.UserId,
                Conditions = body.Conditions!.Select(ToEntity).ToList()
            };
            db.RetentionRules.Add(rule);
            db.RetentionRuleAudits.Add(new RetentionRuleAudit
            {
                Rule = rule, Action = RuleAuditActions.Created, ChangedByUserId = actor.UserId, ChangedAt = StoreClock.Now,
                AfterJson = Snapshot(rule)
            });
            try { await db.SaveChangesAsync(ct); }
            catch (DbUpdateException)
            {
                return RepoResult<RetentionRuleDto>.Fail(RepoErrors.Field("name", $"A rule named \"{name}\" already exists.", 409));
            }
            return RepoResult<RetentionRuleDto>.Ok((await LoadAsync(db, rule.RuleId, ct)).Single());
        }

        public async Task<RepoResult<RetentionRuleDto>> UpdateAsync(int companyId, Actor actor, int id, RetentionRuleSave body, CancellationToken ct = default)
        {
            await using var db = await _factory.CreateAsync(companyId);
            var rule = await db.RetentionRules.Include(r => r.Conditions).FirstOrDefaultAsync(r => r.RuleId == id, ct);
            if (rule == null) return RepoResult<RetentionRuleDto>.Fail(RepoErrors.NotFound("The retention rule"));
            if (await CheckLinksAsync(db, body, ct) is RepoError linkErr) return RepoResult<RetentionRuleDto>.Fail(linkErr);
            var name = body.Name!.Trim();
            if (await db.RetentionRules.AnyAsync(r => r.Name == name && r.RuleId != id, ct))
                return RepoResult<RetentionRuleDto>.Fail(RepoErrors.Field("name", $"A rule named \"{name}\" already exists.", 409));

            var before = Snapshot(rule);
            rule.Name = name;
            rule.Description = Clean(body.Description);
            rule.BusinessReason = body.BusinessReason!.Trim();
            if (body.Priority is short p) rule.Priority = p;
            if (body.IsActive is bool a) rule.IsActive = a;
            rule.TargetSegment = body.TargetSegment!;
            rule.RecommendedActionTypeId = body.RecommendedActionTypeId;
            rule.DefaultTemplateId = body.DefaultTemplateId;
            rule.CooldownDays = body.CooldownDays;
            rule.MinLifetimeValue = body.MinLifetimeValue;
            if (body.BlockIfOpenComplaint is bool boc) rule.BlockIfOpenComplaint = boc;
            if (!string.IsNullOrWhiteSpace(body.ExecutionMode)) rule.ExecutionMode = body.ExecutionMode.Trim();
            rule.AutoSendTemplateId = body.AutoSendTemplateId;
            rule.UpdatedAt = StoreClock.Now;
            rule.UpdatedByUserId = actor.UserId;
            db.RetentionRuleConditions.RemoveRange(rule.Conditions);
            rule.Conditions = body.Conditions!.Select(ToEntity).ToList();
            db.RetentionRuleAudits.Add(new RetentionRuleAudit
            {
                RuleId = rule.RuleId, Action = RuleAuditActions.Updated, ChangedByUserId = actor.UserId, ChangedAt = StoreClock.Now,
                BeforeJson = before, AfterJson = Snapshot(rule)
            });
            try { await db.SaveChangesAsync(ct); }
            catch (DbUpdateException)
            {
                return RepoResult<RetentionRuleDto>.Fail(RepoErrors.Field("name", $"A rule named \"{name}\" already exists.", 409));
            }
            return RepoResult<RetentionRuleDto>.Ok((await LoadAsync(db, rule.RuleId, ct)).Single());
        }

        public async Task<RepoResult<List<RetentionRuleDto>>> ReorderAsync(int companyId, Actor actor, IReadOnlyList<int> ruleIds, CancellationToken ct = default)
        {
            await using var db = await _factory.CreateAsync(companyId);
            var rules = await db.RetentionRules.ToListAsync(ct);
            if (rules.Count != ruleIds.Count || rules.Any(r => !ruleIds.Contains(r.RuleId)))
                return RepoResult<List<RetentionRuleDto>>.Fail(RepoErrors.Field("ruleIds", "Send every rule exactly once, in the new order."));
            var before = JsonSerializer.Serialize(rules.OrderBy(r => r.Priority).Select(r => new { r.RuleId, r.Priority }), Json);
            for (var i = 0; i < ruleIds.Count; i++)
            {
                var r = rules.First(x => x.RuleId == ruleIds[i]);
                r.Priority = (short)((i + 1) * 10);
                r.UpdatedAt = StoreClock.Now;
                r.UpdatedByUserId = actor.UserId;
            }
            db.RetentionRuleAudits.Add(new RetentionRuleAudit
            {
                RuleId = null, Action = RuleAuditActions.Reordered, ChangedByUserId = actor.UserId, ChangedAt = StoreClock.Now,
                BeforeJson = before,
                AfterJson = JsonSerializer.Serialize(rules.OrderBy(r => r.Priority).Select(r => new { r.RuleId, r.Priority }), Json)
            });
            await db.SaveChangesAsync(ct);
            return RepoResult<List<RetentionRuleDto>>.Ok(await LoadAsync(db, null, ct));
        }

        public async Task<RepoResult<RetentionRuleDto>> SetActiveAsync(int companyId, Actor actor, int id, bool isActive, CancellationToken ct = default)
        {
            await using var db = await _factory.CreateAsync(companyId);
            var rule = await db.RetentionRules.Include(r => r.Conditions).FirstOrDefaultAsync(r => r.RuleId == id, ct);
            if (rule == null) return RepoResult<RetentionRuleDto>.Fail(RepoErrors.NotFound("The retention rule"));
            if (rule.IsActive != isActive)
            {
                var before = Snapshot(rule);
                rule.IsActive = isActive;
                rule.UpdatedAt = StoreClock.Now;
                rule.UpdatedByUserId = actor.UserId;
                db.RetentionRuleAudits.Add(new RetentionRuleAudit
                {
                    RuleId = rule.RuleId, Action = RuleAuditActions.Toggled, ChangedByUserId = actor.UserId, ChangedAt = StoreClock.Now,
                    BeforeJson = before, AfterJson = Snapshot(rule)
                });
                await db.SaveChangesAsync(ct);
            }
            return RepoResult<RetentionRuleDto>.Ok((await LoadAsync(db, rule.RuleId, ct)).Single());
        }

        public async Task<List<RetentionRuleAuditDto>> AuditsAsync(int companyId, int? ruleId, int take, CancellationToken ct = default)
        {
            await using var db = await _factory.CreateAsync(companyId);
            return await db.RetentionRuleAudits.AsNoTracking()
                .Where(a => ruleId == null || a.RuleId == ruleId)
                .OrderByDescending(a => a.ChangedAt).ThenByDescending(a => a.AuditId)
                .Take(take)
                .Select(a => new RetentionRuleAuditDto(a.AuditId, a.RuleId, a.Rule != null ? a.Rule.Name : null, a.Action,
                    a.ChangedByUser != null ? a.ChangedByUser.FullName : a.ChangedByUserId, a.ChangedAt, a.BeforeJson, a.AfterJson))
                .ToListAsync(ct);
        }

        private static async Task<RepoError?> CheckLinksAsync(TenantCrmDbContext db, RetentionRuleSave body, CancellationToken ct)
        {
            if (body.RecommendedActionTypeId is int typeId && !await db.RetentionActionTypes.AnyAsync(t => t.ActionTypeId == typeId && t.IsActive, ct))
                return RepoErrors.Field("recommendedActionTypeId", "Pick an active retention action.");
            if (body.DefaultTemplateId is int templateId && !await db.EmailTemplates.AnyAsync(t => t.TemplateId == templateId, ct))
                return RepoErrors.Field("defaultTemplateId", "Pick an email template that exists.");
            if (body.AutoSendTemplateId is int autoTid && !await db.EmailTemplates.AnyAsync(t => t.TemplateId == autoTid, ct))
                return RepoErrors.Field("autoSendTemplateId", "Pick an auto-send email template that exists.");
            return null;
        }

        private static async Task<List<RetentionRuleDto>> LoadAsync(TenantCrmDbContext db, int? id, CancellationToken ct)
        {
            var rules = await db.RetentionRules.AsNoTracking()
                .Where(r => id == null || r.RuleId == id)
                .OrderBy(r => r.Priority).ThenBy(r => r.RuleId)
                .Select(r => new
                {
                    r.RuleId, r.Name, r.Description, r.BusinessReason, r.Priority, r.IsActive, r.TargetSegment, r.ReasonKind,
                    r.RecommendedActionTypeId, ActionType = r.RecommendedActionType != null ? r.RecommendedActionType.Name : null,
                    r.DefaultTemplateId, Template = r.DefaultTemplate != null ? r.DefaultTemplate.Name : null,
                    r.CooldownDays, r.IsSystemDefault, r.CreatedAt, r.UpdatedAt,
                    r.MinLifetimeValue, r.BlockIfOpenComplaint, r.ExecutionMode,
                    r.AutoSendTemplateId, AutoTemplate = r.AutoSendTemplate != null ? r.AutoSendTemplate.Name : null,
                    UpdatedBy = r.UpdatedByUser != null ? r.UpdatedByUser.FullName : null,
                    Conditions = r.Conditions.OrderBy(c => c.LogicalGroup).ThenBy(c => c.ConditionId)
                        .Select(c => new RuleConditionDto(c.LogicalGroup, c.Metric, c.Operator, c.ThresholdValue, c.CompareToSetting)).ToList()
                })
                .AsSplitQuery()
                .ToListAsync(ct);
            // how many customers each rule decides right now (the winning rule per customer in vw_CustomerRisk)
            var matched = await db.CustomerRisk.AsNoTracking().Where(x => x.MatchedRuleId != null)
                .GroupBy(x => x.MatchedRuleId!.Value).Select(g => new { g.Key, Count = g.Count() })
                .ToDictionaryAsync(x => x.Key, x => x.Count, ct);
            return rules.Select(r => new RetentionRuleDto(r.RuleId, r.Name, r.Description, r.BusinessReason, r.Priority, r.IsActive,
                r.TargetSegment, r.ReasonKind, r.RecommendedActionTypeId, r.ActionType, r.DefaultTemplateId, r.Template, r.CooldownDays,
                r.IsSystemDefault, r.Conditions, matched.TryGetValue(r.RuleId, out var n) ? n : 0, r.CreatedAt, r.UpdatedAt, r.UpdatedBy,
                r.MinLifetimeValue, r.BlockIfOpenComplaint, r.ExecutionMode, r.AutoSendTemplateId, r.AutoTemplate)).ToList();
        }

        private static RetentionRuleCondition ToEntity(RuleConditionDto c) => new()
        {
            LogicalGroup = c.LogicalGroup, Metric = c.Metric, Operator = c.Operator,
            ThresholdValue = c.CompareToSetting == null ? c.ThresholdValue : null,
            CompareToSetting = c.CompareToSetting
        };

        private static string Snapshot(RetentionRule r) => JsonSerializer.Serialize(new
        {
            r.Name, r.Description, r.BusinessReason, r.Priority, r.IsActive, r.TargetSegment, r.ReasonKind,
            r.RecommendedActionTypeId, r.DefaultTemplateId, r.CooldownDays,
            r.MinLifetimeValue, r.BlockIfOpenComplaint, r.ExecutionMode, r.AutoSendTemplateId,
            Conditions = r.Conditions.OrderBy(c => c.LogicalGroup)
                .Select(c => new { c.LogicalGroup, c.Metric, c.Operator, c.ThresholdValue, c.CompareToSetting })
        }, Json);

        private static string? Clean(string? v) => string.IsNullOrWhiteSpace(v) ? null : v.Trim();
    }
}
