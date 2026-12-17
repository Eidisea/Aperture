using Aperture.Domain.Interfaces;

namespace Aperture.Api.Auth
{
    /// <summary>
    /// Phase B: Blocks /tenant/* and /master/* endpoints with 403 TERMS_ACCEPTANCE_REQUIRED
    /// whenever an authenticated user has not yet accepted the current active TermsVersion.
    /// Allows /auth/*, /ping, /unsubscribe, /openapi, and /swagger so the user can fetch and accept Terms.
    /// </summary>
    public sealed class TermsAcceptanceMiddleware
    {
        private readonly RequestDelegate _next;

        public TermsAcceptanceMiddleware(RequestDelegate next) => _next = next;

        public async Task InvokeAsync(HttpContext context, IAuthRepository authRepo)
        {
            if (context.User.Identity?.IsAuthenticated == true)
            {
                var path = context.Request.Path;
                if (path.StartsWithSegments("/tenant") || path.StartsWithSegments("/master"))
                {
                    var userId = context.User.GetUserId();
                    if (!string.IsNullOrEmpty(userId))
                    {
                        var (accepted, currentVersion) = await authRepo.GetTermsStatusAsync(userId, context.RequestAborted);
                        if (!accepted && currentVersion != null)
                        {
                            context.Response.StatusCode = StatusCodes.Status403Forbidden;
                            context.Response.ContentType = "application/problem+json";
                            await context.Response.WriteAsJsonAsync(new
                            {
                                type = "https://aperturecrm.local/errors/terms-acceptance-required",
                                title = "Terms of Service Acceptance Required",
                                status = 403,
                                code = "TERMS_ACCEPTANCE_REQUIRED",
                                currentTermsVersion = currentVersion,
                                detail = $"You must accept Terms of Service version {currentVersion} before continuing."
                            }, context.RequestAborted);
                            return;
                        }
                    }
                }
            }

            await _next(context);
        }
    }
}
