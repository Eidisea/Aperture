using Aperture.Domain.Models.Common;
using Aperture.Domain.Models.Email;

namespace Aperture.Domain.Interfaces
{
    public interface IEmailRepository
    {
        Task<EmailStatusData> GetStatusDataAsync(int companyId, string callerUserId);
        Task SaveConnectionAsync(int companyId, string refreshTokenEnc, string connectedByUserId, string connectedByName, CancellationToken ct = default);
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

        Task<(string StoreName, int UpdatedRows)> UnsubscribeByTokenAsync(int companyId, Guid token);
    }
}
