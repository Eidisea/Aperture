using System.Threading.Tasks;
using Aperture_CRM.Models;
using Aperture_CRM.Services;

namespace Aperture_CRM.Controllers
{
    /// <summary>
    /// UC Log customer interaction: inquiries, complaints and feedback, their status changes and the waitlist
    /// (LogCustomerInteractionView, LogInteractionPanel, InteractionPanel; Follow-ups and Home use the status changes).
    /// </summary>
    public sealed class LogCustomerInteractionController
    {
        public LogCustomerInteractionController() { }

        // ---------------- status changes ----------------
        public Task<ComplaintView> SetComplaintStatusAsync(int complaintId, string status) =>
            ApiClient.PutAsync<ComplaintView>($"tenant/complaints/{complaintId}/status", new { status });

        public Task<InquiryView> SetInquiryStatusAsync(int inquiryId, string status) =>
            ApiClient.PutAsync<InquiryView>($"tenant/inquiries/{inquiryId}/status", new { status });

        /// <summary>A waitlist entry: Contacted, Not interested (Sold is set by the sale).</summary>
        public Task SetWaitlistStatusAsync(int inquiryId, string status) =>
            ApiClient.PostAsync<object>($"tenant/waitlist/{inquiryId}/status", new { status });
    }
}
