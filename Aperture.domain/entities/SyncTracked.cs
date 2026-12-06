using System;

namespace Aperture.domain.entities
{
    /// <summary>
    /// A table staff write during daily work, which the counter can also write while offline (Revisions R1).
    /// The cloud is the source of truth, so a cloud row is always IsSynced = 1; the 0s live in the computer's offline.db until
    /// they upload. SyncedAt is when an offline row arrived (null: saved online directly). ClientRowId is the ID the computer
    /// gave the row offline, so a retried upload never makes a duplicate (unique where not null).
    /// </summary>
    public interface ISyncTracked
    {
        bool IsSynced { get; set; }
        DateTime? SyncedAt { get; set; }
        Guid? ClientRowId { get; set; }
    }
}
