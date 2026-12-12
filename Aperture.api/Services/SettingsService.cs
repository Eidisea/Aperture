using System.Security.Claims;
using Aperture.Api.Auth;
using static Aperture.Api.Services.TenantApi;

namespace Aperture.Api.Services
{
    /// <summary>Store settings: thresholds (plan 5.12). Validation rules live here; persistence lives in ISettingsRepository.</summary>
    public sealed class SettingsService
    {
        private readonly ISettingsRepository _repo;

        public SettingsService(ISettingsRepository repo) => _repo = repo;

        public Task<SettingsView> GetViewAsync(ClaimsPrincipal u) =>
            _repo.GetViewAsync(u.RequireCompanyId());

        public async Task<IResult> UpdateAsync(SettingsSave body, ClaimsPrincipal u)
        {
            if (body.InquiryFollowUpDays is int days && (days < 1 || days > 60))
                return FieldError("inquiryFollowUpDays", "Inquiry follow-up: between 1 and 60 days.");
            if (body.LowStockThreshold is int low && (low < 0 || low > 1000))
                return FieldError("lowStockThreshold", "Low stock: between 0 and 1,000.");
            if (body.ComplaintTimeLimitDays is int limit && (limit < 1 || limit > 90))
                return FieldError("complaintTimeLimitDays", "Complaint time limit: between 1 and 90 days.");

            var res = await _repo.UpdateAsync(u.RequireCompanyId(), body);
            return res.IsError ? ToErrorResult(res.Error!) : Results.Ok(res.Value);
        }
    }
}
