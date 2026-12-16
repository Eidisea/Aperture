using Aperture.Api.Auth;
using Aperture.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Aperture.Api.Controllers.Tenant
{
    /// <summary>UC-07 / UC-11: retention action types, assignees, actions list/detail/create, and outcome recording.</summary>
    [Route("tenant/retention")]
    public sealed class RetentionController : TenantControllerBase
    {
        private readonly RetentionService _retention;

        public RetentionController(RetentionService retention) => _retention = retention;

        [HttpGet("action-types")]
        public Task<IResult> ListActionTypes([FromQuery] string? q, [FromQuery] bool? includeInactive, [FromQuery] int? page, [FromQuery] int? size) =>
            _retention.ListActionTypesAsync(q, includeInactive, page, size, User);

        [HttpPost("action-types")]
        [Authorize(Policy = Policies.AdminClient)]
        public Task<IResult> CreateActionType([FromBody] ActionTypeSave body) =>
            _retention.CreateActionTypeAsync(body, User);

        [HttpPut("action-types/{id:int}")]
        [Authorize(Policy = Policies.AdminClient)]
        public Task<IResult> UpdateActionType(int id, [FromBody] ActionTypeSave body) =>
            _retention.UpdateActionTypeAsync(id, body, User);

        [HttpGet("assignees")]
        [Authorize(Policy = Policies.ManagerOrAdmin)]
        public Task<IResult> Assignees() =>
            _retention.AssigneesAsync(User);

        [HttpGet("actions")]
        public Task<IResult> ListActions(
            [FromQuery] string? status, [FromQuery] string? assigned, [FromQuery] int? customerId, [FromQuery] int? branchId,
            [FromQuery] DateTime? outcomeFrom, [FromQuery] DateTime? outcomeTo, [FromQuery] string? q,
            [FromQuery] int? page, [FromQuery] int? size, [FromQuery] string? sortBy, [FromQuery] string? sortDir,
            CancellationToken ct) =>
            _retention.ListActionsAsync(status, assigned, customerId, branchId, outcomeFrom, outcomeTo, q, page, size, sortBy, sortDir, User, ct);

        [HttpGet("actions/{id:int}")]
        public Task<IResult> GetAction(int id) =>
            _retention.GetActionAsync(id, User);

        /// <summary>Final round P7 (notes 6 and 7): the evidence frozen with the action. Staff see only their own actions.</summary>
        [HttpGet("actions/{id:int}/evidence")]
        public Task<IResult> GetActionEvidence(int id, CancellationToken ct) =>
            _retention.GetActionEvidenceAsync(id, User, ct);

        [HttpPost("actions")]
        public Task<IResult> CreateAction([FromBody] ActionSave body) =>
            _retention.CreateActionAsync(body, User);

        [HttpPost("actions/{id:int}/outcome")]
        public Task<IResult> RecordOutcome(int id, [FromBody] OutcomeSave body) =>
            _retention.RecordOutcomeAsync(id, body, User);
    }
}
