using System.Text.Json;

namespace Aperture.Domain.Models.Sync
{
    /// <summary>
    /// One record the counter saved while offline (Revisions R1). Kind is contact, inquiry, complaint, feedback or sale.
    /// Payload is the same body the online route takes (CustomerSave, InquirySave, ComplaintSave, FeedbackSave, SaleSave).
    /// A sale or interaction for a contact that was also made offline names it by CustomerClientRowId instead of CustomerId.
    /// </summary>
    public sealed record SyncItem(Guid ClientRowId, string Kind, DateTime? CreatedAt, Guid? CustomerClientRowId, JsonElement Payload);

    public sealed record SyncBatch(List<SyncItem> Items);

    /// <summary>Accepted (saved now), Duplicate (already uploaded: the existing row) or Rejected (with the reason and field).</summary>
    public sealed record SyncResult(Guid ClientRowId, string Kind, string Status, int? ServerId, string? ReceiptNo, string? Reason,
        string? Field, int? Line, int? OnHand);

    public static class SyncKinds
    {
        public const string Contact = "contact", Inquiry = "inquiry", Complaint = "complaint", Feedback = "feedback", Sale = "sale";
        public static readonly string[] All = { Contact, Inquiry, Complaint, Feedback, Sale };
    }

    public sealed record SyncBatchResponse(List<SyncResult> Results, int Accepted, int Duplicates, int Rejected);
}
