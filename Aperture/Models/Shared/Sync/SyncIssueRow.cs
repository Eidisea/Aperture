using Aperture_CRM.Services.Offline;

namespace Aperture_CRM.Models.Rows
{
    /// <summary>One record saved offline in Sync issues: when, what, the server's reason, and its Fix and Discard buttons.</summary>
    public sealed class SyncIssueRow
    {
        public OfflineRow Source { get; set; }
        public string Saved { get; set; }
        public string What { get; set; }
        public string Problem { get; set; }
        public string Fix { get; set; }
        public string Discard { get; set; }
    }
}
