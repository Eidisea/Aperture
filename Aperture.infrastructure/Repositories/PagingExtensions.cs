using Aperture.Domain.Models.Common;
using Microsoft.EntityFrameworkCore;

namespace Aperture.Infrastructure.Repositories
{
    /// <summary>
    /// List contract (UI Guide): every list endpoint takes q, page and size and returns { items, total }.
    /// Page starts at 1; size defaults to 25 and never exceeds 100.
    /// </summary>
    public static class PagingExtensions
    {
        public const int DefaultPageSize = 25;
        public const int MaxPageSize = 100;

        public static async Task<Paged<T>> ToPagedAsync<T>(this IQueryable<T> query, int? page, int? size, CancellationToken ct = default)
        {
            var s = Math.Clamp(size ?? DefaultPageSize, 1, MaxPageSize);
            var p = Math.Max(page ?? 1, 1);
            var total = await query.CountAsync(ct);
            var items = await query.Skip((p - 1) * s).Take(s).ToListAsync(ct);
            return new Paged<T>(items, total);
        }

        /// <summary>
        /// The same page and total, with COUNT and page read in parallel on two contexts over the same filters (PERF-04).
        /// </summary>
        public static async Task<Paged<T>> ToPagedAsync<T>(IQueryable<T> countQuery, IQueryable<T> pageQuery, int? page, int? size,
            CancellationToken ct = default)
        {
            var s = Math.Clamp(size ?? DefaultPageSize, 1, MaxPageSize);
            var p = Math.Max(page ?? 1, 1);
            var total = countQuery.CountAsync(ct);
            var items = pageQuery.Skip((p - 1) * s).Take(s).ToListAsync(ct);
            await Task.WhenAll(total, items);
            return new Paged<T>(items.Result, total.Result);
        }

        /// <summary>Only the rows of one page (no COUNT), for callers that get the total another way (PERF-05).</summary>
        public static Task<List<T>> ToPageItemsAsync<T>(this IQueryable<T> query, int? page, int? size, CancellationToken ct = default)
        {
            var s = Math.Clamp(size ?? DefaultPageSize, 1, MaxPageSize);
            var p = Math.Max(page ?? 1, 1);
            return query.Skip((p - 1) * s).Take(s).ToListAsync(ct);
        }

        /// <summary>Same contract for rows already in memory (small lists, e.g. users, branches).</summary>
        public static Paged<T> ToPaged<T>(this IEnumerable<T> rows, int? page, int? size)
        {
            var s = Math.Clamp(size ?? DefaultPageSize, 1, MaxPageSize);
            var p = Math.Max(page ?? 1, 1);
            var list = rows as IList<T> ?? rows.ToList();
            return new Paged<T>(list.Skip((p - 1) * s).Take(s).ToList(), list.Count);
        }
    }
}
