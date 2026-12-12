namespace Aperture.Domain.Entities
{
    /// <summary>
    /// One shelf count of an item at a branch (plan 5.9, the item panel's Last count and Stock history):
    /// what was counted, what the system had before, who counted and when. The starting count of a new item is one too.
    /// </summary>
    public class StockCountLog : ISyncTracked
    {
        // ----- sync (Revisions R1): see ISyncTracked -----
        public bool IsSynced { get; set; } = true;
        public System.DateTime? SyncedAt { get; set; }
        public System.Guid? ClientRowId { get; set; }

        public int StockCountLogId { get; set; }

        public int ProductId { get; set; }

        public int BranchId { get; set; } = Branch.MainBranchId;

        public int CountedQty { get; set; }

        public int PreviousQty { get; set; }

        public bool IsStartingCount { get; set; }

        public DateTime CountedAt { get; set; }

        public string CountedBy { get; set; } = string.Empty;

        public string CountedByName { get; set; } = string.Empty;

        public TenantUser? CountedByUser { get; set; }
    }
}
