namespace Aperture.Domain.Models.Common
{
    /// <summary>One page of a list: the rows of this page and the total number of matching rows.</summary>
    public sealed record Paged<T>(IReadOnlyList<T> Items, int Total);

    /// <summary>Standard list query parameters shared across /tenant and /master list endpoints.</summary>
    public sealed record ListQuery(
        string? Q = null, int? Page = null, int? Size = null,
        string? SortBy = null, string? SortDir = null,
        int? BranchId = null, DateTime? From = null, DateTime? To = null);

    /// <summary>Validated sort selection: Key is null when the caller omitted sortBy (keep endpoint default order).</summary>
    public sealed record SortRequest(string? Key, bool Descending);

    /// <summary>Who is acting, taken from the token (never from the request body or URL).</summary>
    public sealed record Actor(string UserId, string Name, int BranchId, string Role);

    /// <summary>
    /// How a row saved offline arrives through POST /tenant/sync (Revisions R1): the ID the computer gave it, when it arrived,
    /// and when it was made on the computer. The save methods stamp the rows they create with it; online saves pass null.
    /// </summary>
    public sealed record SyncStamp(Guid ClientRowId, DateTime SyncedAt, DateTime CreatedAt);
}
