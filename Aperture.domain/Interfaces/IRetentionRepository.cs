using Aperture.Domain.Models.Common;
using Aperture.Domain.Models.Retention;

namespace Aperture.Domain.Interfaces
{
    public interface IRetentionRepository
    {
        Task<Paged<RetentionActionTypeDto>> ListActionTypesAsync(int companyId, string? q, bool includeInactive, int? page, int? size);
        Task<RepoResult<RetentionActionTypeDto>> CreateActionTypeAsync(int companyId, string name, short sortOrder, bool isActive);
        Task<RepoResult<RetentionActionTypeDto>> UpdateActionTypeAsync(int companyId, int id, string name, short sortOrder, bool isActive);

        Task<List<Assignee>> ListAssigneesAsync(int companyId);

        Task<RepoResult<Paged<RetentionActionView>>> ListActionsAsync(
            int companyId, Actor actor, string? status, string? assigned, int? customerId, int? branchId,
            DateTime? outcomeFrom, DateTime? outcomeTo, string? q, int? page, int? size, SortRequest sort, CancellationToken ct = default);

        Task<RetentionActionView?> GetActionAsync(int companyId, Actor actor, int id);
        /// <summary>Final round P7: the evidence frozen with the action; null when not found or not visible to the actor.</summary>
        Task<ActionEvidenceView?> GetActionEvidenceAsync(int companyId, Actor actor, int id, CancellationToken ct = default);

        Task<RepoResult<RetentionActionView>> CreateActionAsync(
            int companyId, Actor actor, int customerId, int actionTypeId, string insightSource,
            string justification, string? assignedToUserId, DateTime dueDate);

        Task<RepoResult<RetentionActionView>> RecordOutcomeAsync(
            int companyId, Actor actor, int id, string outcome, string? notes);
    }
}
