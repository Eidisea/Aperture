using System.Security.Claims;
using Aperture.Api.Auth;
using Aperture.Infrastructure.Time;

namespace Aperture.Api.Services
{
    /// <summary>Shared HTTP/validation helpers for API services.</summary>
    public static class TenantApi
    {
        public static Actor Actor(this ClaimsPrincipal user) =>
            new(user.GetUserId(), user.GetFullName(), user.GetBranchId(), user.GetRole());

        public static IResult BadRequest(string message) => Results.Problem(message, statusCode: 400);
        public static IResult Conflict(string message) => Results.Problem(message, statusCode: 409);
        public static IResult Forbidden(string message) => Results.Problem(message, statusCode: 403);
        public static IResult NotFound(string what) => Results.Problem($"{what} was not found.", statusCode: 404);

        public static IResult ToErrorResult(RepoError e)
        {
            if (e.Errors != null) return ValidationErrors(e.Errors, e.Message, e.StatusCode);
            if (e.Field != null) return FieldError(e.Field, e.Message, e.StatusCode, e.Extra);
            if (e.Extra != null) return Results.Problem(e.Message, statusCode: e.StatusCode, extensions: e.Extra);
            return Results.Problem(e.Message, statusCode: e.StatusCode);
        }

        /// <summary>ProblemDetails with both detail, errors[field], and legacy field extension.</summary>
        public static IResult FieldError(string field, string message, int status = 400, Dictionary<string, object?>? extra = null)
        {
            var ext = new Dictionary<string, object?>
            {
                ["field"] = field,
                ["errors"] = new Dictionary<string, string[]> { [field] = new[] { message } }
            };
            if (extra != null)
                foreach (var kv in extra) ext[kv.Key] = kv.Value;
            return Results.Problem(message, statusCode: status, extensions: ext);
        }

        /// <summary>ProblemDetails carrying multiple field errors beside detail.</summary>
        public static IResult ValidationErrors(Dictionary<string, string[]> errors, string? detail = null, int status = 400)
        {
            var first = errors.FirstOrDefault();
            var message = detail ?? (first.Value is { Length: > 0 } ? first.Value[0] : "One or more fields are invalid.");
            var ext = new Dictionary<string, object?> { ["errors"] = errors };
            if (!string.IsNullOrEmpty(first.Key)) ext["field"] = first.Key;
            return Results.Problem(message, statusCode: status, extensions: ext);
        }

        public static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

        public const int DefaultPageSize = 25;
        public const int MaxPageSize = 100;

        /// <summary>
        /// Validates sortBy and sortDir against a per-endpoint whitelist. When sortBy is omitted, Key is null so the
        /// endpoint keeps its exact default ordering; an unknown sortBy returns 400 with errors.sortBy.
        /// </summary>
        public static bool TryParseSort(string? sortBy, string? sortDir, IReadOnlyCollection<string> allowed,
            bool defaultDesc, out SortRequest sort, out IResult? error)
        {
            var key = Clean(sortBy);
            var dir = Clean(sortDir);
            if (dir != null && !dir.Equals("asc", StringComparison.OrdinalIgnoreCase) && !dir.Equals("desc", StringComparison.OrdinalIgnoreCase))
            {
                sort = new SortRequest(null, defaultDesc);
                error = FieldError("sortDir", "sortDir must be 'asc' or 'desc'.");
                return false;
            }
            if (key != null)
            {
                var matched = allowed.FirstOrDefault(a => a.Equals(key, StringComparison.OrdinalIgnoreCase));
                if (matched == null)
                {
                    sort = new SortRequest(null, defaultDesc);
                    error = FieldError("sortBy", $"Unknown sort field '{key}'. Allowed: {string.Join(", ", allowed)}.");
                    return false;
                }
                var desc = dir != null ? dir.Equals("desc", StringComparison.OrdinalIgnoreCase) : false;
                sort = new SortRequest(matched, desc);
                error = null;
                return true;
            }
            var defaultDirection = dir != null ? dir.Equals("desc", StringComparison.OrdinalIgnoreCase) : defaultDesc;
            sort = new SortRequest(null, defaultDirection);
            error = null;
            return true;
        }

        /// <summary>Shared date range parser (days default, e.g. operational report last 30 days).</summary>
        public static (DateTime Start, DateTime End, IResult? Error) DateRange(DateTime? from, DateTime? to, int defaultDays = 30)
        {
            var end = (to ?? StoreClock.Today).Date;
            var start = (from ?? end.AddDays(-defaultDays)).Date;
            return start > end ? (start, end, BadRequest("The start date must be on or before the end date.")) : (start, end, null);
        }

        /// <summary>Shared date range parser (months default, e.g. BI dashboard &amp; BI report last 12 months).</summary>
        public static (DateTime Start, DateTime End, IResult? Error) DateRangeMonths(DateTime? from, DateTime? to, int defaultMonths = 12)
        {
            var end = (to ?? StoreClock.Today).Date;
            var start = (from ?? end.AddMonths(-defaultMonths).AddDays(1)).Date;
            return start > end ? (start, end, BadRequest("The start date must be on or before the end date.")) : (start, end, null);
        }
    }
}
