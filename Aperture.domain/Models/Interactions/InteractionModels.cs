using System.Text.Json.Serialization;

namespace Aperture.Domain.Models.Interactions
{
    public sealed record InquirySave(int CustomerId, int? CategoryId, int? ProductId, string Subject, string Channel, string? Status);
    public sealed record StatusChange(string Status, string? ResolutionNotes, string? ConvertedReceiptNo = null);

    /// <summary>ReceiptNo is optional: the sale the complaint is about (it must be one of this customer's receipts). Priority defaults to Medium.</summary>
    public sealed record ComplaintSave(int CustomerId, int ComplaintTypeId, string? Priority, string Details, string? ReceiptNo = null);
    public sealed record FeedbackSave(int CustomerId, byte Rating, string? Comment);

    public sealed record InquiryView(int InquiryId, int CustomerId, string CustomerName, int? CategoryId, string? CategoryName,
        int? ProductId, string? ProductName, string Subject, string Channel, string Status, DateTime CreatedAt, string CreatedByName, string? WaitlistStatus,
        [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? ConvertedReceiptNo = null);

    public sealed record ComplaintView(int ComplaintId, int CustomerId, string CustomerName, int ComplaintTypeId, string ComplaintTypeName,
        string Priority, string Details, string Status, string? ResolutionNotes, DateTime CreatedAt, string CreatedByName,
        DateTime? ResolvedAt, string? ResolvedByName, string? ReceiptNo);

    /// <summary>One row of the combined interaction history (UI Guide P2).</summary>
    public sealed record InteractionRow(string Kind, int Id, int CustomerId, string CustomerName, string Details,
        string Topic, string Status, string Priority, DateTime CreatedAt, string CreatedByName, byte Rating);

    public sealed record StatusChangeView(string? FromStatus, string ToStatus, string? Notes, DateTime ChangedAt, string ChangedByName);

    public sealed record FeedbackView(int FeedbackId, int CustomerId, string CustomerName, byte Rating, string? Comment,
        DateTime CreatedAt, string CreatedByName);

    public sealed record InquiryBoardCard(int InquiryId, int CustomerId, string CustomerName, string Subject, string Channel,
        string? CategoryName, string? ProductName, DateTime CreatedAt, string CreatedByName, int BranchId);

    public sealed record InquiryBoardColumn(string Status, int Total, IReadOnlyList<InquiryBoardCard> Items);

    public sealed record InquiryBoardResponse(int? BranchId, DateTime? From, DateTime? To, int Total,
        IReadOnlyList<InquiryBoardColumn> Columns);
}
