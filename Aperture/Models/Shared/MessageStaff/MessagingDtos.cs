using System;
using System.Collections.Generic;
using Aperture_CRM.Models.AdminClient.StoreAdministration;
using Aperture_CRM.Models.Manager.ReportsAndAnalytics;
using Aperture_CRM.Models.Shared.Auth;
using Aperture_CRM.Models.Shared.Common;
using Aperture_CRM.Models.Shared.ReportsAndAnalytics;
using Aperture_CRM.Models.SuperAdmin.PlatformAdministration;

namespace Aperture_CRM.Models.Shared.MessageStaff
{
    // U9: staff messages and notifications. The shapes follow prompts\05 (backend step B1); until the API has those
    // routes the client never shows Messages (MessageStaffClient.ProbeAsync).

    /// <summary>GET /tenant/staff: someone the signed-in user can message.</summary>
    public sealed class StaffPerson
    {
        public string UserId { get; set; }
        public string FullName { get; set; }
        public string Role { get; set; }
        public string BranchName { get; set; }
    }

    /// <summary>GET /tenant/conversations: a branch team or a direct conversation, with its unread count.</summary>
    public sealed class ConversationView
    {
        public int ConversationId { get; set; }
        public string Kind { get; set; }          // "Branch team" or "Direct"
        public string Title { get; set; }         // the branch's name or the other person's
        public int? BranchId { get; set; }
        public string OtherUserId { get; set; }
        public string LastMessage { get; set; }
        public DateTime? LastSentAt { get; set; }
        public int Unread { get; set; }
    }

    /// <summary>A record a message or notification points at.</summary>
    public sealed class RecordLink
    {
        public string Kind { get; set; }          // Customer, Complaint, Inquiry, Item (notifications also: Action, Message)
        public int Id { get; set; }
        public string Label { get; set; }
    }

    /// <summary>One message in a conversation.</summary>
    public sealed class StaffMessageView
    {
        public int MessageId { get; set; }
        public string SenderUserId { get; set; }
        public string SenderName { get; set; }
        public string Body { get; set; }
        public DateTime SentAt { get; set; }
        public RecordLink Link { get; set; }
    }

    /// <summary>One notification for the signed-in user.</summary>
    public sealed class NotificationView
    {
        public int NotificationId { get; set; }
        public string Kind { get; set; }          // Mention, Direct message, Back in stock, Complaint near limit, ...
        public string Title { get; set; }
        public DateTime CreatedAt { get; set; }
        public bool Read { get; set; }
        public RecordLink Link { get; set; }
    }

    /// <summary>GET /tenant/notifications: newest first, with the unread total.</summary>
    public sealed class NotificationPage
    {
        public List<NotificationView> Items { get; set; } = new List<NotificationView>();
        public int Total { get; set; }
        public int Unread { get; set; }
    }
}
