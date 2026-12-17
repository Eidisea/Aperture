using System.Security.Claims;
using Aperture.Api.Auth;
using Aperture.Domain.Entities;
using Aperture.Domain.Entities.AdminClient.StoreAdministration;
using static Aperture.Api.Services.TenantApi;

namespace Aperture.Api.Services
{
    /// <summary>Final round P6 (note 2): retention rules. Validation lives here; persistence and the audit trail in IRetentionRuleRepository.</summary>
    public sealed class RetentionRuleService
    {
        private const int MaxConditions = 10;
        private readonly IRetentionRuleRepository _repo;

        public RetentionRuleService(IRetentionRuleRepository repo) => _repo = repo;

        public async Task<IResult> ListAsync(ClaimsPrincipal u, CancellationToken ct) =>
            Results.Ok(await _repo.ListAsync(u.RequireCompanyId(), ct));

        public async Task<IResult> CreateAsync(RetentionRuleSave? body, ClaimsPrincipal u, CancellationToken ct)
        {
            if (Validate(body) is IResult bad) return bad;
            var res = await _repo.CreateAsync(u.RequireCompanyId(), u.Actor(), body!, ct);
            return res.IsError ? ToErrorResult(res.Error!) : Results.Ok(res.Value);
        }

        public async Task<IResult> UpdateAsync(int id, RetentionRuleSave? body, ClaimsPrincipal u, CancellationToken ct)
        {
            if (Validate(body) is IResult bad) return bad;
            var res = await _repo.UpdateAsync(u.RequireCompanyId(), u.Actor(), id, body!, ct);
            return res.IsError ? ToErrorResult(res.Error!) : Results.Ok(res.Value);
        }

        public async Task<IResult> ReorderAsync(RuleReorder? body, ClaimsPrincipal u, CancellationToken ct)
        {
            var ids = body?.RuleIds;
            if (ids == null || ids.Count == 0) return FieldError("ruleIds", "Send the rule ids in the new order.");
            if (ids.Distinct().Count() != ids.Count) return FieldError("ruleIds", "Each rule can appear only once.");
            if (ids.Count > 999) return FieldError("ruleIds", "Too many rules.");
            var res = await _repo.ReorderAsync(u.RequireCompanyId(), u.Actor(), ids, ct);
            return res.IsError ? ToErrorResult(res.Error!) : Results.Ok(res.Value);
        }

        public async Task<IResult> SetActiveAsync(int id, RuleActiveSave? body, ClaimsPrincipal u, CancellationToken ct)
        {
            if (body?.IsActive is not bool active) return FieldError("isActive", "Say whether the rule is on (true) or off (false).");
            var res = await _repo.SetActiveAsync(u.RequireCompanyId(), u.Actor(), id, active, ct);
            return res.IsError ? ToErrorResult(res.Error!) : Results.Ok(res.Value);
        }

        public async Task<IResult> AuditsAsync(int? ruleId, int? take, ClaimsPrincipal u, CancellationToken ct)
        {
            var n = take ?? 100;
            if (n < 1 || n > 500) return FieldError("take", "Between 1 and 500 entries.");
            return Results.Ok(await _repo.AuditsAsync(u.RequireCompanyId(), ruleId, n, ct));
        }

        private static IResult? Validate(RetentionRuleSave? b)
        {
            if (b == null) return BadRequest("Send the rule.");
            var name = Clean(b.Name);
            if (name == null) return FieldError("name", "Give the rule a name.");
            if (name.Length > 80) return FieldError("name", "Name: up to 80 characters.");
            if (Clean(b.Description) is string d && d.Length > 300) return FieldError("description", "Description: up to 300 characters.");
            var reason = Clean(b.BusinessReason);
            if (reason == null || reason.Length < 15) return FieldError("businessReason", "Say why the store watches for this (15 characters or more).");
            if (reason.Length > 500) return FieldError("businessReason", "Business reason: up to 500 characters.");
            if (b.Priority is short p && (p < 1 || p > 9999)) return FieldError("priority", "Priority: between 1 and 9,999.");
            if (b.TargetSegment is not (RiskSegments.AtRisk or RiskSegments.Lost))
                return FieldError("targetSegment", "Pick At risk or Lost.");
            if (b.CooldownDays is int cd && (cd < 0 || cd > 365)) return FieldError("cooldownDays", "Cooldown: between 0 and 365 days.");
            if (b.MinLifetimeValue is decimal ltv && (ltv < 0 || ltv > 100_000_000m)) return FieldError("minLifetimeValue", "Minimum lifetime value must be 0 or higher.");
            if (!string.IsNullOrWhiteSpace(b.ExecutionMode) && !RuleExecutionModes.All.Contains(b.ExecutionMode.Trim()))
                return FieldError("executionMode", $"Pick an execution mode: {string.Join(", ", RuleExecutionModes.All)}.");
            if (b.Conditions == null || b.Conditions.Count == 0) return FieldError("conditions", "Add at least one condition.");
            if (b.Conditions.Count > MaxConditions) return FieldError("conditions", $"Up to {MaxConditions} conditions.");
            for (var i = 0; i < b.Conditions.Count; i++)
            {
                var c = b.Conditions[i];
                var key = $"conditions[{i}]";
                if (c == null) return FieldError(key, "Fill in the condition.");
                if (c.LogicalGroup < 1 || c.LogicalGroup > 9) return FieldError($"{key}.logicalGroup", "Group: between 1 and 9.");
                if (!RuleMetrics.All.Contains(c.Metric)) return FieldError($"{key}.metric", $"Pick a measure: {string.Join(", ", RuleMetrics.All)}.");
                if (!RuleOperators.All.Contains(c.Operator)) return FieldError($"{key}.operator", $"Pick a comparison: {string.Join(", ", RuleOperators.All)}.");
                if (c.CompareToSetting != null && !RuleSettings.All.Contains(c.CompareToSetting))
                    return FieldError($"{key}.compareToSetting", $"Pick a store setting: {string.Join(", ", RuleSettings.All)}.");
                if (c.CompareToSetting == null && c.ThresholdValue == null)
                    return FieldError($"{key}.thresholdValue", "Give a value, or pick a store setting to compare with.");
                if (c.ThresholdValue is decimal v && (v < -1_000_000_000m || v > 1_000_000_000m))
                    return FieldError($"{key}.thresholdValue", "The value is out of range.");
            }
            return null;
        }
    }
}
