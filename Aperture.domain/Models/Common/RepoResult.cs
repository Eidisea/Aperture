namespace Aperture.Domain.Models.Common
{
    /// <summary>Structured error returned by a repository method without depending on ASP.NET Core HTTP types.</summary>
    public sealed record RepoError(
        int StatusCode,
        string Message,
        string? Field = null,
        Dictionary<string, string[]>? Errors = null,
        Dictionary<string, object?>? Extra = null);

    public readonly record struct RepoResult<T>(T? Value, RepoError? Error)
    {
        public bool IsError => Error != null;
        public static RepoResult<T> Ok(T value) => new(value, null);
        public static RepoResult<T> Fail(RepoError error) => new(default, error);
    }

    public static class RepoErrors
    {
        public static RepoError BadRequest(string message) => new(400, message);
        public static RepoError Unauthorized(string message) => new(401, message);
        public static RepoError Forbidden(string message) => new(403, message);
        public static RepoError NotFound(string what) => new(404, $"{what} was not found.");
        public static RepoError Conflict(string message, Dictionary<string, object?>? extra = null) => new(409, message, Extra: extra);
        public static RepoError Problem(int statusCode, string message, Dictionary<string, object?>? extra = null) => new(statusCode, message, Extra: extra);
        public static RepoError Field(string field, string message, int statusCode = 400, Dictionary<string, object?>? extra = null) =>
            new(statusCode, message, Field: field, Extra: extra);
        public static RepoError Validation(Dictionary<string, string[]> errors, string? detail = null, int statusCode = 400)
        {
            var first = errors.FirstOrDefault();
            var message = detail ?? (first.Value is { Length: > 0 } ? first.Value[0] : "One or more fields are invalid.");
            return new(statusCode, message, Errors: errors);
        }
    }
}
