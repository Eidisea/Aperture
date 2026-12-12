using System;

namespace Aperture.Domain.Entities
{
    /// <summary>
    /// A table staff write during daily work, which the counter can also write while offline (Revisions R1).
    /// SyncedAt is when an offline row arrived (null: saved online directly). ClientRowId is the ID the computer
    /// gave the row offline, so a retried upload never makes a duplicate (unique where not null).
    /// Server-side IsSynced was dropped in R7 (D9) because every row in SQL Server is already synced.
    /// </summary>
    public interface ISyncTracked
    {
        DateTime? SyncedAt { get; set; }
        Guid? ClientRowId { get; set; }
    }
}
