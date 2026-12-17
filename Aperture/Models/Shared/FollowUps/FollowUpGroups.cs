using System.Collections.Generic;

namespace Aperture_CRM.Models.Rows
{
    /// <summary>The four Follow-ups groups as rows, with the page they came from (totals, overdue count, the store's day limits).</summary>
    public sealed class FollowUpGroups
    {
        public const string Complaints = "complaints", Ready = "ready", Inquiries = "inquiries", Retention = "retention";

        public FollowUpPage Page { get; set; }
        public List<FollowUpRow> ComplaintRows { get; set; }
        public List<FollowUpRow> ReadyRows { get; set; }
        public List<FollowUpRow> InquiryRows { get; set; }
        public List<FollowUpRow> RetentionRows { get; set; }
    }
}
