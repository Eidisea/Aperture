namespace Aperture_CRM.Models.Rows
{
    /// <summary>One row of any Follow-ups group: who, what, a pill, the age, and up to two actions.</summary>
    public sealed class FollowUpRow
    {
        public string Group;
        public int RecordId, CustomerId, ProductId;
        public string WaitlistStatus;
        public string CustomerName { get; set; }
        public string What { get; set; }
        public string Status { get; set; }
        public string Kind { get; set; }
        public string Age { get; set; }
        public bool AgeOld;                 // past 60 days: the age shows in the warning style (U4)
        public string Action1 { get; set; }
        public string Action2 { get; set; }
    }
}
