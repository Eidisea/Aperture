using System.Data.Common;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace Aperture.Api.Diagnostics
{
    /// <summary>
    /// Counts the SQL statements one request runs, in the master and the tenant database, for the request log line (PERF-16).
    /// One instance for the whole app: EF keeps one internal service provider per set of options, so a new instance per request would
    /// build a new one each time. The count lives in the request's HttpContext.Items (set by RequestTimingMiddleware).
    /// </summary>
    public sealed class SqlCommandCounter : DbCommandInterceptor
    {
        internal const string ItemKey = "aperture.sql";

        /// <summary>The statements counted so far for one request.</summary>
        public sealed class Tally { public int Statements; }

        private readonly IHttpContextAccessor _http;

        public SqlCommandCounter(IHttpContextAccessor http) => _http = http;

        private void Count()
        {
            if (_http.HttpContext?.Items[ItemKey] is Tally t) Interlocked.Increment(ref t.Statements);
        }

        public override InterceptionResult<DbDataReader> ReaderExecuting(DbCommand command, CommandEventData eventData,
            InterceptionResult<DbDataReader> result)
        {
            Count();
            return result;
        }

        public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(DbCommand command, CommandEventData eventData,
            InterceptionResult<DbDataReader> result, CancellationToken cancellationToken = default)
        {
            Count();
            return ValueTask.FromResult(result);
        }

        public override InterceptionResult<int> NonQueryExecuting(DbCommand command, CommandEventData eventData, InterceptionResult<int> result)
        {
            Count();
            return result;
        }

        public override ValueTask<InterceptionResult<int>> NonQueryExecutingAsync(DbCommand command, CommandEventData eventData,
            InterceptionResult<int> result, CancellationToken cancellationToken = default)
        {
            Count();
            return ValueTask.FromResult(result);
        }

        public override InterceptionResult<object> ScalarExecuting(DbCommand command, CommandEventData eventData, InterceptionResult<object> result)
        {
            Count();
            return result;
        }

        public override ValueTask<InterceptionResult<object>> ScalarExecutingAsync(DbCommand command, CommandEventData eventData,
            InterceptionResult<object> result, CancellationToken cancellationToken = default)
        {
            Count();
            return ValueTask.FromResult(result);
        }
    }
}
