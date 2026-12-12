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
        /// <summary>U8 / B2: the HTML email for a template built from blocks; null for a plain-text template.</summary>
        public string Html { get; set; }
        public override string ToString() => CustomerName;
    }

    // ---------------- U8: templates built from blocks (backend step B2) ----------------

    /// <summary>One block of a template: Header image, Heading, Text, Image, Button or Divider.</summary>
    public sealed class EmailBlock
    {
        public int? BlockId { get; set; }
        public string Type { get; set; }
        public short SortOrder { get; set; }
        public string Text { get; set; }
        public int? ImageId { get; set; }
        public string AltText { get; set; }
        public string LinkUrl { get; set; }
    }

    /// <summary>GET and PUT /tenant/email/templates/{id}/blocks.</summary>
    public sealed class EmailBlockSet
    {
        public string PreviewText { get; set; }
        public List<EmailBlock> Blocks { get; set; } = new List<EmailBlock>();
    }

    /// <summary>POST /tenant/email/images.</summary>
    public sealed class EmailImageInfo
    {
        public int ImageId { get; set; }
        public int Width { get; set; }
        public int Height { get; set; }
        public int SizeBytes { get; set; }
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
