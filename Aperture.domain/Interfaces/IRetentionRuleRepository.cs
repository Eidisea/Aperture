using Aperture.Domain.Models.Common;
using Aperture.Domain.Models.Retention;

namespace Aperture.Domain.Interfaces
{
    /// <summary>Final round P6 (note 2): the store's retention rules and their audit trail. Every change writes an audit row.</summary>
    public interface IRetentionRuleRepository
    {
        Task<List<RetentionRuleDto>> ListAsync(int companyId, CancellationToken ct = default);
        Task<RepoResult<RetentionRuleDto>> CreateAsync(int companyId, Actor actor, RetentionRuleSave body, CancellationToken ct = default);
        Task<RepoResult<RetentionRuleDto>> UpdateAsync(int companyId, Actor actor, int id, RetentionRuleSave body, CancellationToken ct = default);
        Task<RepoResult<List<RetentionRuleDto>>> ReorderAsync(int companyId, Actor actor, IReadOnlyList<int> ruleIds, CancellationToken ct = default);
        Task<RepoResult<RetentionRuleDto>> SetActiveAsync(int companyId, Actor actor, int id, bool isActive, CancellationToken ct = default);
        Task<List<RetentionRuleAuditDto>> AuditsAsync(int companyId, int? ruleId, int take, CancellationToken ct = default);
    }
}
