namespace Aperture_CRM.Models.Rows
{
    /// <summary>What saving a sale did: saved online, kept on this computer (Queued), or sent again from Sync issues (Resent).</summary>
    public sealed class SaleOutcome
    {
        public string Message { get; set; }
        public bool Queued { get; set; }
        public bool Resent { get; set; }
    }
}
