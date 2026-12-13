using System.Diagnostics;

namespace Aperture.Api.Diagnostics
{
    /// <summary>
    /// One log line per request (PERF-16): "{method} {path} {status} {ms} ms {statements} stmts". The path is logged without its
    /// query string, so search words and names typed into a list never reach the log. audit\timings\Measure-Api.ps1 reads these lines.
    /// </summary>
    public sealed class RequestTimingMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly ILogger<RequestTimingMiddleware> _log;

        public RequestTimingMiddleware(RequestDelegate next, ILogger<RequestTimingMiddleware> log)
        {
            _next = next;
            _log = log;
        }

        public async Task InvokeAsync(HttpContext context)
        {
            var tally = new SqlCommandCounter.Tally();
            context.Items[SqlCommandCounter.ItemKey] = tally;
            var sw = Stopwatch.StartNew();
            var failed = false;
            try
            {
                await _next(context);
            }
            catch (OperationCanceledException) when (context.RequestAborted.IsCancellationRequested)
            {
                // The client cancelled (a newer search, a fast page change or a KPI click): EF Core stops the query and throws.
                // Nobody is waiting for an answer, so end quietly instead of logging an unhandled exception.
                if (!context.Response.HasStarted) context.Response.StatusCode = 499;
            }
            catch
            {
                failed = true;   // the server answers 500 after this middleware has finished
                throw;
            }
            finally
            {
                sw.Stop();
                var status = failed ? StatusCodes.Status500InternalServerError
                    : context.RequestAborted.IsCancellationRequested && !context.Response.HasStarted ? 499   // the caller went away
                    : context.Response.StatusCode;
                _log.LogInformation("{Method} {Path} {Status} {Ms} ms {Statements} stmts",
                    context.Request.Method, context.Request.Path.Value, status, sw.ElapsedMilliseconds, Volatile.Read(ref tally.Statements));
            }
        }
    }
}
