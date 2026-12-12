using Aperture.Domain.Models.Common;
using Aperture.Domain.Models.Sales;

namespace Aperture.Domain.Interfaces
{
    public interface ISalesRepository
    {
        Task<RepoResult<SalesListResponse>> ListAsync(
            int companyId, Actor actor, string? q, int? customerId, DateTime? from, DateTime? to,
            string? payment, string? status, int? branchId, int? page, int? size, SortRequest sort, CancellationToken ct = default);

        Task<NextReceiptResponse> GetNextReceiptAsync(int companyId, int year);

        Task<SaleDetail?> GetDetailAsync(int companyId, string receiptNo);

        Task<RepoResult<SaleDetail>> VoidAsync(int companyId, Actor actor, string receiptNo, string reason, string? voidNote);

        Task<RepoResult<SaleSaved>> RecordSaleAsync(int companyId, Actor actor, SaleSave body, SyncStamp? sync = null);
    }
}
