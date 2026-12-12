using Aperture.Domain.Models.Common;
using Aperture.Domain.Models.Interactions;

namespace Aperture.Domain.Interfaces
{
    public interface IInteractionRepository
    {
        Task<RepoResult<InquiryView?>> CreateInquiryAsync(int companyId, Actor actor, InquirySave body, SyncStamp? sync = null);
        Task<RepoResult<ComplaintView?>> CreateComplaintAsync(int companyId, Actor actor, ComplaintSave body, SyncStamp? sync = null);
        Task<RepoResult<FeedbackView?>> CreateFeedbackAsync(int companyId, Actor actor, FeedbackSave body, SyncStamp? sync = null);

        Task<RepoResult<Paged<InquiryView>>> ListInquiriesAsync(
            int companyId, Actor actor, string? q, int? customerId, string? status, DateTime? from, DateTime? to,
            int? branchId, int? page, int? size, SortRequest sort, CancellationToken ct = default);

        Task<RepoResult<InquiryBoardResponse>> GetBoardAsync(
            int companyId, Actor actor, int? branchId, DateTime? from, DateTime? to, string? q, int cap, CancellationToken ct = default);

        Task<RepoResult<Paged<InteractionRow>>> ListInteractionsAsync(
            int companyId, Actor actor, string? q, string? type, string? status, int? customerId, int? branchId,
            DateTime? from, DateTime? to, bool? overdueOnly, int? categoryId, string? complaintType,
            int? page, int? size, SortRequest sort, CancellationToken ct = default);

        Task<RepoResult<InquiryView>> UpdateInquiryStatusAsync(int companyId, Actor actor, int id, StatusChange body);

        Task<RepoResult<Paged<ComplaintView>>> ListComplaintsAsync(
            int companyId, Actor actor, string? q, int? customerId, bool? openOnly, DateTime? from, DateTime? to,
            int? branchId, int? page, int? size, SortRequest sort, CancellationToken ct = default);

        Task<ComplaintView?> GetComplaintAsync(int companyId, int id);
        Task<InquiryView?> GetInquiryAsync(int companyId, int id);

        Task<RepoResult<ComplaintView>> UpdateComplaintStatusAsync(int companyId, Actor actor, int id, StatusChange body);

        Task<RepoResult<Paged<FeedbackView>>> ListFeedbackAsync(
            int companyId, Actor actor, string? q, int? customerId, DateTime? from, DateTime? to,
            int? branchId, int? page, int? size, SortRequest sort, CancellationToken ct = default);

        Task<FeedbackView?> GetFeedbackAsync(int companyId, int id);

        Task<List<StatusChangeView>> ListStatusChangesAsync(int companyId, string recordKind, int id);
    }
}
