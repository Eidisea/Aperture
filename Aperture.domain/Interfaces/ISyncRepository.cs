using Aperture.Domain.Models.Common;
using Aperture.Domain.Models.Sync;

namespace Aperture.Domain.Interfaces
{
    public interface ISyncRepository
    {
        Task<SyncBatchResponse> SyncBatchAsync(int companyId, Actor actor, bool isStandardOrUp, List<SyncItem> ordered);
    }
}
