using Aperture.Domain.Entities;
using Aperture.Domain.Entities.AdminClient.StoreAdministration;
using Aperture.Domain.Entities.Manager.ReportsAndAnalytics;
using Aperture.Domain.Entities.Shared.ReportsAndAnalytics;
using Aperture.Domain.Interfaces;
using Aperture.Domain.Models.Retention;
using Aperture.Domain.Rules;
using Aperture.Infrastructure.Data;
using Aperture.Infrastructure.Tenancy;
using Aperture.Infrastructure.Time;
using Microsoft.EntityFrameworkCore;
using static Aperture.Infrastructure.Repositories.RepoHelpers;

namespace Aperture.Infrastructure.Repositories
{
    /// <summary>
    /// Phase D: Autonomous & semi-autonomous retention engine repository.
    /// Evaluates active AutoQueue and Autonomous rules in priority order against vw_CustomerRisk,
    /// enforces commercial guardrails (MinLifetimeValue, BlockIfOpenComplaint) and RA 10173 + daily-cap
    /// + Gmail kill-switches, and records an immutable RetentionAutomationRuns audit row per sweep.
    /// </summary>
    public sealed class RetentionAutomationRepository : IRetentionAutomationRepository
    {
        private readonly MasterCrmDbContext _master;
        private readonly ITenantDbContextFactory _factory;

        public RetentionAutomationRepository(MasterCrmDbContext master, ITenantDbContextFactory factory)
        {
            _master = master;
            _factory = factory;
        }

        public async Task<List<int>> GetActiveStandardOrPremiumCompanyIdsAsync(CancellationToken ct = default)
        {
            var today = StoreClock.Today;
            return await _master.Companies.AsNoTracking()
                .Where(c => c.Status == CompanyStatus.Active
                            && c.SubscriptionEnd >= today
                            && (c.PlanCode == PlanCodes.Standard || c.PlanCode == PlanCodes.Premium))
                .Select(c => c.CompanyId)
                .ToListAsync(ct);
        }

        public async Task<AutomationStatusDto> GetStatusAsync(int companyId, CancellationToken ct = default)
        {
            await using var db = await _factory.CreateAsync(companyId);
            var s = await GetSettingsAsync(db);
            var gmail = await db.GmailConnections.AsNoTracking()
                .Where(g => g.ConnectionId == GmailConnection.SingleRowId)
                .Select(g => g.Status)
                .FirstOrDefaultAsync(ct);
            var todayStart = StoreClock.Today;
            var sentToday = await db.EmailSends.AsNoTracking()
                .CountAsync(x => x.SentAt >= todayStart && (x.Status == EmailSendStatus.Sent || x.Status == EmailSendStatus.Sending), ct);
            var runs = await db.RetentionAutomationRuns.AsNoTracking()
                .OrderByDescending(r => r.StartedAt).ThenByDescending(r => r.RunId)
                .Take(20)
                .Select(r => new AutomationRunDto(
                    r.RunId, r.StartedAt, r.FinishedAt, r.TriggerKind, r.RulesEvaluated,
                    r.ActionsQueued, r.EmailsAutoSent, r.HoldoutsAssigned, r.SkippedCount, r.Status, r.Summary))
                .ToListAsync(ct);

            return new AutomationStatusDto(
                s.AutoRetentionEnabled, s.AutoRetentionRunHour,
                string.Equals(gmail, GmailStatus.Connected, StringComparison.OrdinalIgnoreCase),
                sentToday, s.PromoDailyCap, runs);
        }

        public async Task<AutomationRunDto> RunTenantSweepAsync(
            int companyId,
            string triggerKind,
            int? scheduledHourCheck,
            Func<int, int, int, CancellationToken, Task<(bool Sent, bool Halted, string? HaltReason)>> autoDeliver,
            CancellationToken ct = default)
        {
            await using var db = await _factory.CreateAsync(companyId);
            var now = StoreClock.Now;
            var today = StoreClock.Today;
            var settings = await db.TenantSettings.AsNoTracking()
                .FirstOrDefaultAsync(x => x.SettingsId == TenantSetting.SingleRowId, ct) ?? new TenantSetting();

            // Scheduled guard: respect kill-switch, run hour, and once-per-store-day deduplication.
            if (triggerKind == AutomationTriggerKinds.Scheduled)
            {
                if (!settings.AutoRetentionEnabled)
                    return new AutomationRunDto(0, now, now, triggerKind, 0, 0, 0, 0, 0, AutomationRunStatuses.Halted, "AutoRetentionEnabled is off.");
                if (scheduledHourCheck.HasValue && scheduledHourCheck.Value != settings.AutoRetentionRunHour)
                    return new AutomationRunDto(0, now, now, triggerKind, 0, 0, 0, 0, 0, AutomationRunStatuses.Completed, "Outside scheduled run hour.");
                var ranToday = await db.RetentionAutomationRuns.AsNoTracking()
                    .AnyAsync(r => r.TriggerKind == AutomationTriggerKinds.Scheduled && r.StartedAt >= today, ct);
                if (ranToday)
                    return new AutomationRunDto(0, now, now, triggerKind, 0, 0, 0, 0, 0, AutomationRunStatuses.Completed, "Already ran today.");
            }

            var run = new RetentionAutomationRun
            {
                StartedAt = now,
                TriggerKind = triggerKind,
                Status = AutomationRunStatuses.Running
            };
            db.RetentionAutomationRuns.Add(run);
            await db.SaveChangesAsync(ct);

            try
            {
                var rules = await db.RetentionRules.AsNoTracking()
                    .Where(r => r.IsActive && (r.ExecutionMode == RuleExecutionModes.AutoQueue || r.ExecutionMode == RuleExecutionModes.Autonomous))
                    .OrderBy(r => r.Priority).ThenBy(r => r.RuleId)
                    .ToListAsync(ct);
                run.RulesEvaluated = rules.Count;

                if (rules.Count == 0)
                {
                    run.FinishedAt = StoreClock.Now;
                    run.Status = AutomationRunStatuses.Completed;
                    run.Summary = "No active rules configured for AutoQueue or Autonomous mode.";
                    await db.SaveChangesAsync(ct);
                    return ToDto(run);
                }

                // Pick an active store actor (AdminClient or Manager) for automated action attribution.
                var systemActor = await db.Users.AsNoTracking()
                    .Where(u => u.IsActive && (u.Role == AppRoles.AdminClient || u.Role == AppRoles.Manager))
                    .OrderBy(u => u.Role == AppRoles.AdminClient ? 0 : 1).ThenBy(u => u.UserId)
                    .FirstOrDefaultAsync(ct);
                if (systemActor == null)
                {
                    run.FinishedAt = StoreClock.Now;
                    run.Status = AutomationRunStatuses.Halted;
                    run.Summary = "No active AdminClient or Manager account available for action assignment.";
                    await db.SaveChangesAsync(ct);
                    return ToDto(run);
                }

                var emailOfferTypeId = await db.RetentionActionTypes.AsNoTracking()
                    .Where(t => t.Code == "EMAIL_OFFER" && t.IsActive)
                    .Select(t => (int?)t.ActionTypeId).FirstOrDefaultAsync(ct);
                var fallbackActionTypeId = await db.RetentionActionTypes.AsNoTracking()
                    .Where(t => t.IsActive).OrderBy(t => t.SortOrder).Select(t => (int?)t.ActionTypeId).FirstOrDefaultAsync(ct);
                var defaultTemplateId = await db.EmailTemplates.AsNoTracking()
                    .Where(t => t.IsActive).OrderBy(t => t.SortOrder).Select(t => (int?)t.TemplateId).FirstOrDefaultAsync(ct);

                var ruleIds = rules.Select(r => r.RuleId).ToList();
                var riskRows = await db.CustomerRisk.AsNoTracking()
                    .Where(r => r.MatchedRuleId != null && ruleIds.Contains(r.MatchedRuleId.Value))
                    .OrderByDescending(r => r.LifetimeValue)
                    .ToListAsync(ct);

                var custIds = riskRows.Select(r => r.CustomerId).Distinct().ToList();
                var customers = await db.Customers.AsNoTracking()
                    .Where(c => custIds.Contains(c.CustomerId) && c.IsActive)
                    .ToDictionaryAsync(c => c.CustomerId, ct);
                var pendingCustIds = new HashSet<int>(await db.RetentionActions.AsNoTracking()
                    .Where(a => custIds.Contains(a.CustomerId) && a.Status == RetentionStatus.Pending)
                    .Select(a => a.CustomerId).ToListAsync(ct));
                var openComplaintCustIds = new HashSet<int>(await db.Complaints.AsNoTracking()
                    .Where(c => custIds.Contains(c.CustomerId) && c.Status != ComplaintStatus.Resolved)
                    .Select(c => c.CustomerId).ToListAsync(ct));
                var lastActionByCust = await db.RetentionActions.AsNoTracking()
                    .Where(a => custIds.Contains(a.CustomerId))
                    .GroupBy(a => a.CustomerId)
                    .Select(g => new { CustomerId = g.Key, LastAt = g.Max(a => a.CreatedAt) })
                    .ToDictionaryAsync(x => x.CustomerId, x => x.LastAt, ct);
                var lastPromoByCust = await db.EmailSends.AsNoTracking()
                    .Where(s => custIds.Contains(s.CustomerId) && s.Status == EmailSendStatus.Sent)
                    .GroupBy(s => s.CustomerId)
                    .Select(g => new { CustomerId = g.Key, LastAt = g.Max(s => s.SentAt) })
                    .ToDictionaryAsync(x => x.CustomerId, x => x.LastAt, ct);

                var evidenceBatch = custIds.Count > 0 ? await PromotionEvidence.LoadAsync(db, custIds, ct) : null;
                var gmailStatus = await db.GmailConnections.AsNoTracking()
                    .Where(g => g.ConnectionId == GmailConnection.SingleRowId)
                    .Select(g => g.Status).FirstOrDefaultAsync(ct);
                var gmailConnected = string.Equals(gmailStatus, GmailStatus.Connected, StringComparison.OrdinalIgnoreCase);
                var sentToday = await db.EmailSends.AsNoTracking()
                    .CountAsync(x => x.SentAt >= today && (x.Status == EmailSendStatus.Sent || x.Status == EmailSendStatus.Sending), ct);

                var ruleById = rules.ToDictionary(r => r.RuleId);
                var halted = false;
                string? haltReason = null;

                foreach (var risk in riskRows)
                {
                    if (!customers.TryGetValue(risk.CustomerId, out var cust)) { run.SkippedCount++; continue; }
                    if (pendingCustIds.Contains(risk.CustomerId)) { run.SkippedCount++; continue; }
                    var rule = ruleById[risk.MatchedRuleId!.Value];

                    // Phase C commercial guardrails
                    if (rule.MinLifetimeValue.HasValue && risk.LifetimeValue < rule.MinLifetimeValue.Value)
                    {
                        run.SkippedCount++;
                        continue;
                    }
                    if (rule.BlockIfOpenComplaint && openComplaintCustIds.Contains(risk.CustomerId))
                    {
                        run.SkippedCount++;
                        continue;
                    }

                    // Cooldown check
                    var cooldownDays = rule.CooldownDays ?? settings.PromoCooldownDays;
                    if (lastActionByCust.TryGetValue(risk.CustomerId, out var lastAct) && lastAct >= today.AddDays(-cooldownDays))
                    {
                        run.SkippedCount++;
                        continue;
                    }

                    var actionTypeId = rule.ExecutionMode == RuleExecutionModes.Autonomous
                        ? (emailOfferTypeId ?? rule.RecommendedActionTypeId ?? fallbackActionTypeId)
                        : (rule.RecommendedActionTypeId ?? fallbackActionTypeId);
                    if (actionTypeId == null) { run.SkippedCount++; continue; }

                    if (rule.ExecutionMode == RuleExecutionModes.AutoQueue)
                    {
                        var action = CreateAction(cust, risk, rule, actionTypeId.Value, systemActor.UserId, today, now,
                            $"Auto-queued by rule \"{rule.Name}\": {rule.BusinessReason}");
                        db.RetentionActions.Add(action);
                        AttachReasonsAndEvidence(db, action, risk, evidenceBatch, settings);
                        pendingCustIds.Add(cust.CustomerId);
                        run.ActionsQueued++;
                        continue;
                    }

                    // Autonomous mode: enforce hard safety kill-switches before any send
                    if (halted) { run.SkippedCount++; continue; }
                    if (!settings.AutoRetentionEnabled && triggerKind == AutomationTriggerKinds.Scheduled)
                    {
                        halted = true; haltReason = "AutoRetentionEnabled kill-switch is off."; run.SkippedCount++; continue;
                    }
                    if (!gmailConnected)
                    {
                        halted = true; haltReason = "Halted autonomous sends: Gmail connection is not Connected."; run.SkippedCount++; continue;
                    }
                    if (sentToday >= settings.PromoDailyCap)
                    {
                        halted = true; haltReason = $"Halted autonomous sends: daily cap ({settings.PromoDailyCap}) reached."; run.SkippedCount++; continue;
                    }

                    var templateId = rule.AutoSendTemplateId ?? rule.DefaultTemplateId ?? defaultTemplateId;
                    if (templateId == null) { run.SkippedCount++; continue; }

                    // RA 10173 compliance gates before autonomous send or holdout assignment
                    var validAddr = !string.IsNullOrWhiteSpace(cust.EmailAddress) && cust.EmailAddress.Contains('@');
                    var promoCooldownOk = !lastPromoByCust.TryGetValue(cust.CustomerId, out var lastPromo) || lastPromo < today.AddDays(-cooldownDays);
                    if (!cust.EmailOptIn || cust.EmailOptOutAt != null || !validAddr || !promoCooldownOk)
                    {
                        run.SkippedCount++;
                        continue;
                    }

                    // Deterministic holdout roll when PromoHoldoutPercent > 0
                    if (settings.PromoHoldoutPercent > 0 && IsHoldoutBucket(cust.CustomerId, run.RunId, settings.PromoHoldoutPercent))
                    {
                        db.PromotionHoldouts.Add(new PromotionHoldout
                        {
                            CustomerId = cust.CustomerId,
                            TemplateId = templateId.Value,
                            RuleId = rule.RuleId,
                            HeldOutAt = now,
                            HeldOutByUserId = systemActor.UserId,
                            Segment = risk.Segment,
                            LifetimeValue = risk.LifetimeValue,
                            ConversionWindowDays = (short)settings.PromoConversionWindowDays
                        });
                        pendingCustIds.Add(cust.CustomerId);
                        run.HoldoutsAssigned++;
                        continue;
                    }

                    // Queue action & deliver autonomously via callback
                    var autoAction = CreateAction(cust, risk, rule, actionTypeId.Value, systemActor.UserId, today, now,
                        $"Autonomous offer by rule \"{rule.Name}\": {rule.BusinessReason}");
                    db.RetentionActions.Add(autoAction);
                    AttachReasonsAndEvidence(db, autoAction, risk, evidenceBatch, settings);
                    await db.SaveChangesAsync(ct);
                    pendingCustIds.Add(cust.CustomerId);

                    var (sent, stopNow, stopReason) = await autoDeliver(companyId, autoAction.ActionId, templateId.Value, ct);
                    if (sent)
                    {
                        run.EmailsAutoSent++;
                        sentToday++;
                    }
                    else
                    {
                        run.SkippedCount++;
                    }
                    if (stopNow)
                    {
                        halted = true;
                        haltReason = stopReason ?? "Autonomous delivery halted by safety guard.";
                    }
                }

                run.FinishedAt = StoreClock.Now;
                run.Status = halted ? AutomationRunStatuses.Halted : AutomationRunStatuses.Completed;
                run.Summary = halted
                    ? $"{haltReason} Queued={run.ActionsQueued}, Sent={run.EmailsAutoSent}, Holdouts={run.HoldoutsAssigned}, Skipped={run.SkippedCount}."
                    : $"Evaluated {run.RulesEvaluated} rule(s): Queued={run.ActionsQueued}, AutoSent={run.EmailsAutoSent}, Holdouts={run.HoldoutsAssigned}, Skipped={run.SkippedCount}.";
                await db.SaveChangesAsync(ct);
                return ToDto(run);
            }
            catch (Exception ex)
            {
                run.FinishedAt = StoreClock.Now;
                run.Status = AutomationRunStatuses.Failed;
                var msg = ex.Message;
                run.Summary = msg.Length > 480 ? msg[..480] : msg;
                await db.SaveChangesAsync(ct);
                return ToDto(run);
            }
        }

        private static bool IsHoldoutBucket(int customerId, int runId, byte holdoutPercent)
        {
            var bucket = Math.Abs((customerId * 397) ^ (runId * 31)) % 100;
            return bucket < holdoutPercent;
        }

        private static RetentionAction CreateAction(Customer cust, CustomerRisk risk, RetentionRule rule, int actionTypeId,
            string actorUserId, DateTime today, DateTime now, string justification)
        {
            var j = justification.Length > 500 ? justification[..500] : justification;
            return new RetentionAction
            {
                CustomerId = cust.CustomerId,
                BranchId = cust.BranchId,
                ActionTypeId = actionTypeId,
                InsightSource = "At-risk customers",
                RiskReasons = risk.Reasons,
                TriggeredRuleId = rule.RuleId,
                Justification = j,
                AssignedToUserId = actorUserId,
                DueDate = today.AddDays(7),
                Status = RetentionStatus.Pending,
                CreatedByUserId = actorUserId,
                CreatedAt = now
            };
        }

        private static void AttachReasonsAndEvidence(
            TenantCrmDbContext db, RetentionAction action, CustomerRisk risk,
            PromotionEvidence.Batch? batch, TenantSetting settings)
        {
            foreach (var (reasonId, summary) in RiskReasonParser.Parse(risk.Reasons))
            {
                db.RetentionActionReasons.Add(new RetentionActionReason
                {
                    Action = action,
                    ReasonId = reasonId,
                    ObservedSummary = summary
                });
            }
            if (batch != null)
            {
                var evRows = PromotionEvidence.For(batch, risk.CustomerId, action, settings);
                if (evRows.Count > 0) db.RetentionActionEvidence.AddRange(evRows);
            }
        }

        private static AutomationRunDto ToDto(RetentionAutomationRun r) => new(
            r.RunId, r.StartedAt, r.FinishedAt, r.TriggerKind, r.RulesEvaluated,
            r.ActionsQueued, r.EmailsAutoSent, r.HoldoutsAssigned, r.SkippedCount, r.Status, r.Summary);
    }
}
