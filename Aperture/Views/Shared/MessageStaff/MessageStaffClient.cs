using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Aperture_CRM.Services;
using Aperture_CRM.Models.AdminClient.StoreAdministration;
using Aperture_CRM.Models.Manager.ReportsAndAnalytics;
using Aperture_CRM.Models.Shared.Auth;
using Aperture_CRM.Models.Shared.Common;
using Aperture_CRM.Models.Shared.MessageStaff;
using Aperture_CRM.Models.Shared.ReportsAndAnalytics;
using Aperture_CRM.Models.SuperAdmin.PlatformAdministration;

namespace Aperture_CRM.Views.Shared.MessageStaff
{
    /// <summary>
    /// U9 (redesign spec, Messages and notifications): one conversation per branch team plus direct messages between any
    /// two staff, @mentions, and the user's notifications. The routes come with backend step B1 (prompts\05); until the
    /// API answers them, <see cref="Available"/> stays false and the shell shows neither Messages nor message notifications.
    /// Online only: offline, the composer says so instead of queueing.
    /// </summary>
    public sealed class MessageStaffClient
    {
        public const int MaxBody = 2000;
        public const int PollMs = 15000;

        /// <summary>Whether this API has messaging (set once after sign-in by <see cref="ProbeAsync"/>).</summary>
        public static bool Available { get; private set; }

        public bool IsOnline => !Services.Offline.Offline.IsOffline;

        /// <summary>Store staff only (Staff, Manager, Admin Client), and only when the API has the B1 routes.</summary>
        public static bool ForRole => Session.Role == Roles.Staff || Session.Role == Roles.Manager || Session.Role == Roles.AdminClient;

        /// <summary>Asks for one notification. A 404 (an API without B1) or no connection leaves messaging hidden.</summary>
        public static async Task<bool> ProbeAsync()
        {
            Available = false;
            if (!ForRole) return false;
            try
            {
                await ApiClient.GetAsync<NotificationPage>("tenant/notifications?size=1");
                Available = true;
            }
            catch (ApiException) { }
            return Available;
        }

        public Task<List<StaffPerson>> StaffAsync() => ApiClient.GetAsync<List<StaffPerson>>("tenant/staff");

        public Task<List<ConversationView>> ConversationsAsync() => ApiClient.GetAsync<List<ConversationView>>("tenant/conversations");

        public Task<ConversationView> DirectAsync(string userId) => ApiClient.PostAsync<ConversationView>("tenant/conversations/direct", new { userId });

        /// <summary>A page of messages, oldest first: the latest page, or those after (polling) or before (scrolling up) a message.</summary>
        public async Task<List<StaffMessageView>> MessagesAsync(int conversationId, int? after = null, int? before = null, int size = 50)
        {
            var query = $"tenant/conversations/{conversationId}/messages?size={size}" + (after != null ? $"&after={after}" : "") + (before != null ? $"&before={before}" : "");
            var page = await ApiClient.GetAsync<Paged<StaffMessageView>>(query);
            return page?.Items?.ToList() ?? new List<StaffMessageView>();
        }

        /// <summary>
        /// Sends a message after the client checks (not blank, at most 2,000 characters). Mentions are the people whose
        /// "@Full Name" is still in the text when it is sent.
        /// </summary>
        public Task<StaffMessageView> SendAsync(int conversationId, string body, IEnumerable<StaffPerson> mentioned, RecordLink link = null)
        {
            body = (body ?? "").Trim();
            if (body.Length == 0) throw new InputException("body", "Write a message first.");
            if (body.Length > MaxBody) throw new InputException("body", $"Keep it under {MaxBody:N0} characters.");
            if (!IsOnline) throw new InputException("body", "Messages need a connection. This one stays here until you're back online.");
            var mentions = (mentioned ?? Enumerable.Empty<StaffPerson>()).Where(p => body.Contains("@" + p.FullName)).Select(p => p.UserId).Distinct().ToArray();
            return ApiClient.PostAsync<StaffMessageView>($"tenant/conversations/{conversationId}/messages",
                new { body, link = link == null ? null : new { kind = link.Kind, id = link.Id }, mentions });
        }

        public Task MarkReadAsync(int conversationId, int messageId) => ApiClient.PostAsync($"tenant/conversations/{conversationId}/read", new { messageId });

        public Task<NotificationPage> NotificationsAsync(int? after = null, int size = 30) =>
            ApiClient.GetAsync<NotificationPage>($"tenant/notifications?size={size}" + (after != null ? $"&after={after}" : ""));

        public Task MarkNotificationsReadAsync(IEnumerable<int> ids) => ApiClient.PostAsync("tenant/notifications/read", new { ids = ids.ToArray() });

        public Task MarkAllNotificationsReadAsync() => ApiClient.PostAsync("tenant/notifications/read", new { all = true });

        /// <summary>"Today, 2:41 PM", "Yesterday", "Dec 3" for list lines.</summary>
        public static string When(DateTime at)
        {
            var local = at.Kind == DateTimeKind.Utc ? at.ToLocalTime() : at;
            if (local.Date == DateTime.Today) return local.ToString("h:mm tt", System.Globalization.CultureInfo.InvariantCulture);
            if (local.Date == DateTime.Today.AddDays(-1)) return "Yesterday";
            return local.ToString(local.Year == DateTime.Today.Year ? "MMM d" : "MMM d, yyyy", System.Globalization.CultureInfo.InvariantCulture);
        }
    }
}
