using Aperture.Api.Auth;
using Aperture.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Aperture.Api.Controllers.AdminClient.StoreAdministration
{
    /// <summary>
    /// Final round P6 (note 2): the store's retention rules. Managers and admins read them (they explain the At risk list);
    /// only the Admin Client changes them, and every change is audited.
    /// </summary>
    [Route("tenant/retention/rules")]
    [Authorize(Policy = Policies.ManagerOrAdmin)]
    public sealed class RetentionRulesController : Aperture.Api.Controllers.Tenant.TenantControllerBase
    {
        private readonly RetentionRuleService _rules;

        public RetentionRulesController(RetentionRuleService rules) => _rules = rules;

        [HttpGet]
        public Task<IResult> List(CancellationToken ct) => _rules.ListAsync(User, ct);

        [HttpGet("audits")]
        public Task<IResult> Audits([FromQuery] int? ruleId, [FromQuery] int? take, CancellationToken ct) =>
            _rules.AuditsAsync(ruleId, take, User, ct);

        [HttpPost]
        [Authorize(Policy = Policies.AdminClient)]
        public Task<IResult> Create([FromBody] RetentionRuleSave? body, CancellationToken ct) => _rules.CreateAsync(body, User, ct);

        [HttpPut("reorder")]
        [Authorize(Policy = Policies.AdminClient)]
        public Task<IResult> Reorder([FromBody] RuleReorder? body, CancellationToken ct) => _rules.ReorderAsync(body, User, ct);

        [HttpPut("{id:int}")]
        [Authorize(Policy = Policies.AdminClient)]
        public Task<IResult> Update(int id, [FromBody] RetentionRuleSave? body, CancellationToken ct) => _rules.UpdateAsync(id, body, User, ct);

        [HttpPut("{id:int}/active")]
        [Authorize(Policy = Policies.AdminClient)]
        public Task<IResult> SetActive(int id, [FromBody] RuleActiveSave? body, CancellationToken ct) => _rules.SetActiveAsync(id, body, User, ct);
    }
}
