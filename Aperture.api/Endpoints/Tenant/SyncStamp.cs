namespace Aperture.api.Endpoints.Tenant
{
    /// <summary>
    /// How a row saved offline arrives through POST /tenant/sync (Revisions R1): the ID the computer gave it, when it arrived,
    /// and when it was made on the computer. The save methods stamp the rows they create with it; online saves pass null.
    /// </summary>
    public sealed record SyncStamp(System.Guid ClientRowId, System.DateTime SyncedAt, System.DateTime CreatedAt);
}
