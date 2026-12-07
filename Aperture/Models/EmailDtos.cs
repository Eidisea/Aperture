using System;
using System.Collections.Generic;

namespace Aperture_CRM.Models
{
    // Phase 8 (D7): retention offers by email. The shapes of tenant/email/* (EmailEndpoints in the API).

    public sealed class EmailStatus
    {
        public bool SetUp { get; set; }
        /// <summary>Not connected, Connected or Expired.</summary>
        public string Connection { get; set; }
        public DateTime? ConnectedAt { get; set; }
        public string ConnectedByName { get; set; }
        public string LastError { get; set; }
        public bool TestMode { get; set; }
        public bool CanSend { get; set; }
        public int SentToday { get; set; }
        public int DailyCap { get; set; }
        public int CooldownDays { get; set; }
    }

    public sealed class EmailTemplate
    {
        public int TemplateId { get; set; }
        public string Name { get; set; }
        public string Subject { get; set; }
        public string Body { get; set; }
        public short SortOrder { get; set; }
        public bool IsActive { get; set; } = true;
        public override string ToString() => Name;
    }

    public sealed class EmailRecipient
    {
        public int CustomerId { get; set; }
        public string CustomerName { get; set; }
        public string EmailAddress { get; set; }
        public bool CanEmail { get; set; }
        public string Reason { get; set; }
    }

    public sealed class EmailOfferRequest
    {
        public int? TemplateId { get; set; }
        public List<int> CustomerIds { get; set; } = new List<int>();
        public string VoucherCode { get; set; }
        public DateTime? ValidUntil { get; set; }
        public string InsightSource { get; set; }
        public string Justification { get; set; }
        public string AssignedToUserId { get; set; }
        public DateTime? DueDate { get; set; }
    }

    public sealed class EmailPreview
    {
        public int CustomerId { get; set; }
        public string CustomerName { get; set; }
        public string To { get; set; }
        public string Subject { get; set; }
        public string Body { get; set; }
        public override string ToString() => CustomerName;
    }

    public sealed class EmailSendResult
    {
        public int CustomerId { get; set; }
        public string CustomerName { get; set; }
        public int ActionId { get; set; }
        public int SendId { get; set; }
        public string Status { get; set; }
        public string To { get; set; }
        public string Error { get; set; }
    }

    public sealed class EmailSendView
    {
        public int SendId { get; set; }
        public int ActionId { get; set; }
        public int CustomerId { get; set; }
        public string ToAddress { get; set; }
        public string IntendedAddress { get; set; }
        public string Subject { get; set; }
        public string Body { get; set; }
        public string Status { get; set; }
        public string Error { get; set; }
        public bool TestMode { get; set; }
        public DateTime SentAt { get; set; }
        public string SentByName { get; set; }
        public short Attempts { get; set; }
    }
}
