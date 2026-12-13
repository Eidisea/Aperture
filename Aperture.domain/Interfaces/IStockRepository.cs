using Aperture.Domain.Models.Common;
using Aperture.Domain.Models.Stock;

namespace Aperture.Domain.Interfaces
{
    public interface IStockRepository
    {
        Task<RepoResult<Paged<AvailabilityView>>> ListAvailabilityAsync(
            int companyId, Actor actor, string? q, string? search, string? availability, int? productId,
            bool? includeServices, int? branchId, int? page, int? size, SortRequest sort, CancellationToken ct = default);

        Task<RepoResult<Paged<WaitingCustomer>>> ListWaitlistAsync(
            int companyId, Actor actor, int productId, string? q, string? status, int? branchId, int? page, int? size, CancellationToken ct = default);

        Task<RepoResult<WaitlistUpdatedResponse>> UpdateWaitlistStatusAsync(int companyId, Actor actor, int inquiryId, string newStatus);

        Task<RepoResult<StockCountResponse>> RecordStockCountAsync(int companyId, Actor actor, StockCount body);

        Task<RepoResult<RestockView>> RequestRestockAsync(int companyId, Actor actor, int productId, RestockRequestBody body);
        Task<RepoResult<RestockView>> CancelRestockAsync(int companyId, Actor actor, int productId);
        Task<RepoResult<NotifyWaitingResponse>> NotifyWaitingAsync(int companyId, Actor actor, int productId);
        Task<ItemDetail?> GetItemAsync(int companyId, Actor actor, int id, CancellationToken ct = default);

        Task<RepoResult<Paged<StockMove>>> GetItemHistoryAsync(int companyId, Actor actor, int id, int? page, int? size, CancellationToken ct = default);

        Task<RepoResult<ItemCreatedResponse>> CreateItemAsync(int companyId, Actor actor, string name, int categoryId, int? startingCount);
    }
}
