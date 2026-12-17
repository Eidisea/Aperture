using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Aperture_CRM.Services;
using Aperture_CRM.Models.AdminClient.StoreAdministration;
using Aperture_CRM.Models.Manager.ReportsAndAnalytics;
using Aperture_CRM.Models.Shared.Auth;
using Aperture_CRM.Models.Shared.Common;
using Aperture_CRM.Models.Shared.MessageStaff;
using Aperture_CRM.Models.Shared.ReportsAndAnalytics;
using Aperture_CRM.Models.SuperAdmin.PlatformAdministration;

namespace Aperture_CRM.Views.Manager.ReportsAndAnalytics.ManageRetentionActions
{
    /// <summary>
    /// Phase 8 (D7, UC-07): retention offers by email. Store settings › Email (Admin Client: connect Gmail, templates, limits) and
    /// Retention › At risk › Email offer (Manager and Admin Client: pick customers, preview, send, retry). Online only; Standard
    /// and Premium only. The API decides who may be emailed and where the email goes (test mode); this only shows it.
    /// </summary>
    public sealed class RetentionEmailClient
    {
        /// <summary>The Email tab and the Email offer button: Standard and up, Manager or Admin Client.</summary>
        public bool ShowsEmail => Features.StandardOrUp && (Session.Role == "Manager" || Session.Role == "AdminClient");
        public bool CanManage => Features.StandardOrUp && Session.Role == "AdminClient";
        public bool IsOnline => !Services.Offline.Offline.IsOffline;

        public Task<EmailStatus> StatusAsync() => ApiClient.GetAsync<EmailStatus>("tenant/email/status");

        /// <summary>"Connected 7 Dec 2026 by Rhea Domingo" and the like, for the status line.</summary>
        public static string Describe(EmailStatus s)
        {
            if (s == null) return "";
            if (!s.SetUp) return "Not set up on the server yet (see docs\\GMAIL-SETUP.md).";
            switch (s.Connection)
            {
                case "Connected": return $"Connected {s.ConnectedAt:d MMM yyyy} by {s.ConnectedByName}.";
                case "Expired": return "Expired · Reconnect. Google ends the connection after 7 days while the Google app is in Testing.";
                default: return "Not connected. Connect the store's Gmail account to send offers.";
            }
        }

        public static string DescribeLimits(EmailStatus s) =>
            s == null ? "" : $"{s.SentToday} of {s.DailyCap} sent today · no second offer to a customer within {s.CooldownDays} days" +
                             (s.TestMode ? " · Test mode: emails go only to you and the test recipients" : "");

        // ---------------- Gmail connection (Admin Client) ----------------
        /// <summary>Signs in to Google in the system browser and hands the code to the API. Returns the new status.</summary>
        public async Task<EmailStatus> ConnectAsync(CancellationToken ct)
        {
            var signIn = new GmailSignIn();
            signIn.Listen();
            var start = await ApiClient.PostAsync<Newtonsoft.Json.Linq.JObject>("tenant/email/connect/start",
                new { redirectUri = signIn.RedirectUri, codeChallenge = signIn.CodeChallenge, state = signIn.State });
            GmailSignIn.OpenBrowser((string)start["url"]);
            var code = await signIn.WaitForCodeAsync(ct);
            return await ApiClient.PostAsync<EmailStatus>("tenant/email/connect/finish",
                new { code, codeVerifier = signIn.CodeVerifier, redirectUri = signIn.RedirectUri });
        }

        public Task<EmailStatus> DisconnectAsync() => ApiClient.DeleteAsync<EmailStatus>("tenant/email/connect");

        public Task SaveLimitsAsync(int cooldownDays, int dailyCap) =>
            ApiClient.PutAsync("tenant/email/settings", new { promoCooldownDays = cooldownDays, promoDailyCap = dailyCap });

        // ---------------- templates ----------------
        public async Task<List<EmailTemplate>> TemplatesAsync(bool includeInactive) =>
            (await ApiClient.GetAsync<Paged<EmailTemplate>>($"tenant/email/templates?size=100&includeInactive={(includeInactive ? "true" : "false")}")).Items;

        public Task<EmailTemplate> SaveTemplateAsync(EmailTemplate t) => t.TemplateId == 0
            ? ApiClient.PostAsync<EmailTemplate>("tenant/email/templates", new { t.Name, t.Subject, t.Body, t.SortOrder, t.IsActive })
            : ApiClient.PutAsync<EmailTemplate>($"tenant/email/templates/{t.TemplateId}", new { t.Name, t.Subject, t.Body, t.SortOrder, t.IsActive });

        // ---------------- sending ----------------
        public async Task<Dictionary<int, EmailRecipient>> RecipientsAsync(IEnumerable<int> customerIds, CancellationToken ct)
        {
            var ids = customerIds.Distinct().ToList();
            if (ids.Count == 0) return new Dictionary<int, EmailRecipient>();
            var rows = await ApiClient.GetAsync<List<EmailRecipient>>("tenant/email/recipients?customerIds=" + string.Join(",", ids), ct);
            return rows.ToDictionary(r => r.CustomerId);
        }

        public Task<List<EmailPreview>> PreviewAsync(EmailOfferRequest r) => ApiClient.PostAsync<List<EmailPreview>>("tenant/email/preview", r);
        public Task<List<EmailSendResult>> SendAsync(EmailOfferRequest r) => ApiClient.PostAsync<List<EmailSendResult>>("tenant/email/send", r);
        public Task<EmailSendView> RetryAsync(int sendId) => ApiClient.PostAsync<EmailSendView>($"tenant/email/sends/{sendId}/retry", new { });
        public Task<List<EmailSendView>> SendsForActionAsync(int actionId) => ApiClient.GetAsync<List<EmailSendView>>($"tenant/email/sends?actionId={actionId}");
        public Task<List<EmailSendView>> RecentSendsAsync() => ApiClient.GetAsync<List<EmailSendView>>("tenant/email/sends");
        public Task<SendEvidenceView> SendEvidenceAsync(int sendId) => ApiClient.GetAsync<SendEvidenceView>($"tenant/email/sends/{sendId}/evidence");
        public Task<ActionEvidenceView> ActionEvidenceAsync(int actionId) => ApiClient.GetAsync<ActionEvidenceView>($"tenant/retention/actions/{actionId}/evidence");
        public Task<PromotionHoldoutSummaryView> HoldoutsAsync() => ApiClient.GetAsync<PromotionHoldoutSummaryView>("tenant/email/holdouts");

        public Task<List<EmailTemplateCategoryLink>> TemplateCategoriesAsync(int templateId) =>
            ApiClient.GetAsync<List<EmailTemplateCategoryLink>>($"tenant/email/templates/{templateId}/categories");

        public Task SaveTemplateCategoriesAsync(int templateId, List<int> categoryIds) =>
            ApiClient.PutAsync($"tenant/email/templates/{templateId}/categories", new { categoryIds });

        public async Task<List<Category>> ActiveCategoriesAsync()
        {
            var p = await Lookups.PageAsync<Category>("tenant/categories", "", 1, 100, CancellationToken.None, ("includeInactive", false));
            return p?.Items ?? new List<Category>();
        }

        public const int MaxPerSend = 20;
    }
}
