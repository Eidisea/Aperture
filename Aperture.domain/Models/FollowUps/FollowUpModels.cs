namespace Aperture.Domain.Models.FollowUps
{
    public sealed record ComplaintFollowUp(int ComplaintId, int CustomerId, string CustomerName, string? ContactNumber,
        string ComplaintType, string Priority, string Details, string Status, string? ReceiptNo, DateTime CreatedAt,
        int AgeDays, bool Overdue, string CreatedByName);

    public sealed record ReadyToCall(int InquiryId, int CustomerId, string CustomerName, string? ContactNumber, int ProductId,
        string ItemName, int QuantityOnHand, string WaitlistStatus, DateTime WaitingSince, int WaitedDays, string CreatedByName);

    public sealed record InquiryFollowUp(int InquiryId, int CustomerId, string CustomerName, string? ContactNumber,
        string Subject, string? ItemName, DateTime CreatedAt, int AgeDays, string CreatedByName);

    /// <summary>The follow-up counts (the badge, the Shortcuts, Home's numbers); RetentionDue is 0 on the Basic plan.</summary>
    public sealed record FollowUpCounts(int Complaints, int Overdue, int ReadyToCall, int Inquiries, int RetentionDue)
    {
        public int Total => Complaints + ReadyToCall + Inquiries + RetentionDue;
    }

    public sealed record FollowUpSettingsView(int InquiryFollowUpDays, int ComplaintTimeLimitDays);
    public sealed record ComplaintFollowUpGroup(List<ComplaintFollowUp> Items, int Total, int Overdue);
    public sealed record ReadyToCallGroup(List<ReadyToCall> Items, int Total);
    public sealed record RetentionDueGroup(List<Aperture.Domain.Models.Retention.RetentionActionView> Items, int Total);
    public sealed record InquiryFollowUpGroup(List<InquiryFollowUp> Items, int Total);

    public sealed record FollowUpPage(
        string Scope,
        FollowUpSettingsView Settings,
        int Total,
        ComplaintFollowUpGroup Complaints,
        ReadyToCallGroup ReadyToCall,
        RetentionDueGroup RetentionDue,
        InquiryFollowUpGroup Inquiries);
}
