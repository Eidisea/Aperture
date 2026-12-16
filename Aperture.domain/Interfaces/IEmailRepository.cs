using Aperture.Domain.Models.Common;
using Aperture.Domain.Models.Email;
using Aperture.Domain.Models.Retention;

namespace Aperture.Domain.Interfaces
{
    public interface IEmailRepository
    {
        Task<EmailStatusData> GetStatusDataAsync(int companyId, string callerUserId);
        Task SaveConnectionAsync(int companyId, string refreshTokenEnc, string connectedByUserId, CancellationToken ct = default);
        Task<string?> RemoveConnectionAsync(int companyId, CancellationToken ct = default);
        Task<RepoResult<PromoSettingsResponse>> UpdatePromoSettingsAsync(int companyId, PromoSettingsSave body);

        Task<Paged<EmailTemplateDto>> ListTemplatesAsync(int companyId, bool includeInactive, int? page, int? size);
        Task<RepoResult<EmailTemplateDto>> CreateTemplateAsync(int companyId, string name, string subject, string body, short sortOrder, bool isActive);
        Task<RepoResult<EmailTemplateDto>> UpdateTemplateAsync(int companyId, int id, string name, string subject, string body, short sortOrder, bool isActive);

        Task<(int CooldownDays, List<EmailEligibility> Rows)> LoadRecipientsAsync(int companyId, List<int> ids);
        Task<RepoResult<EmailPreviewData>> LoadPreviewDataAsync(int companyId, string callerUserId, int? templateId, List<int> ids);
        Task<string?> GetUserEmailAsync(string userId);

        Task<RepoResult<List<QueuedEmailItem>>> ReserveSendBatchAsync(
            int companyId, Actor actor, SendBatchReserveInput input, CancellationToken ct = default);

        Task<RepoResult<(SendView Send, Guid? UnsubscribeToken, string? CallerEmail)>> PrepareRetryAsync(
            int companyId, string callerUserId, int sendId, TimeSpan staleSending,
            Func<string, string, string?, (bool CanSend, string To, string Subject, bool TestMode)> routeAndPrepare,
            CancellationToken ct = default);

        Task<(string? RefreshTokenEnc, string? Status)> GetConnectionForSendAsync(int companyId, CancellationToken ct = default);

        Task<SendView?> UpdateSendOutcomeAsync(int companyId, int sendId, string status, string? gmailMessageId, string? error, TimeSpan staleSending);

        Task MarkConnectionExpiredAsync(int companyId, string code);

        Task<List<SendView>> ListSendsAsync(int companyId, int? actionId, int? customerId, TimeSpan staleSending);
        /// <summary>Final round P7: why one promotional email was sent, and whether it converted; null when not found.</summary>
        Task<SendEvidenceView?> GetSendEvidenceAsync(int companyId, Actor actor, int sendId, CancellationToken ct = default);

        Task<(string StoreName, int UpdatedRows)> UnsubscribeByTokenAsync(int companyId, Guid token);

        // B2: email template blocks & images
        Task<RepoResult<EmailBlockSet>> GetTemplateBlocksAsync(int companyId, int templateId, CancellationToken ct = default);
        Task<RepoResult<EmailBlockSet>> SaveTemplateBlocksAsync(
            int companyId, int templateId, string? previewText, List<EmailBlockDto> blocks, string generatedPlainBody, CancellationToken ct = default);
        Task<RepoResult<EmailImageInfo>> SaveImageAsync(
            int companyId, string fileName, string contentType, int width, int height, byte[] bytes, string uploadedByUserId, CancellationToken ct = default);
        Task<EmailImageBinary?> GetImageAsync(int companyId, int imageId, CancellationToken ct = default);
        Task<List<EmailImageBinary>> GetImagesAsync(int companyId, IEnumerable<int> imageIds, CancellationToken ct = default);

        // P5 (Note 1): email template promoted categories junction
        Task<RepoResult<List<EmailTemplateCategoryLink>>> GetTemplateCategoriesAsync(int companyId, int templateId, CancellationToken ct = default);
        Task<RepoResult<List<EmailTemplateCategoryLink>>> SaveTemplateCategoriesAsync(int companyId, int templateId, List<int> categoryIds, CancellationToken ct = default);

        // P7 (D3=A): optional promotion holdout control group & lift summary
        Task<PromotionHoldoutSummary> GetHoldoutSummaryAsync(int companyId, DateTime? from, DateTime? to, CancellationToken ct = default);
    }
}
