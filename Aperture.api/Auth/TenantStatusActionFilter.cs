using Aperture.Api.Services;
using Aperture.Infrastructure.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.Extensions.Caching.Memory;

namespace Aperture.Api.Auth
{
    /// <summary>
    /// LF-R6 runtime guard on /tenant/* controllers (replaces TenantStatusGuard.Filter):
    /// checks the 60s cached MasterCrm company status and returns 401 ProblemDetails when ended/suspended.
    /// </summary>
    public sealed class TenantStatusActionFilter : IAsyncActionFilter
    {
        private readonly IMemoryCache _cache;
        private readonly MasterCrmDbContext _master;
        private readonly ProblemDetailsFactory _problems;

        public TenantStatusActionFilter(IMemoryCache cache, MasterCrmDbContext master, ProblemDetailsFactory problems)
        {
            _cache = cache;
            _master = master;
            _problems = problems;
        }

        public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
        {
            var companyId = context.HttpContext.User.GetCompanyId();
            if (companyId != null)
            {
                if (!await TenantStatusGuard.IsAllowedAsync(companyId.Value, _master, _cache, context.HttpContext.RequestAborted))
                {
                    var pd = _problems.CreateProblemDetails(
                        context.HttpContext,
                        statusCode: StatusCodes.Status401Unauthorized,
                        detail: TenantStatusGuard.SubscriptionEndedMessage);
                    context.Result = new ObjectResult(pd)
                    {
                        StatusCode = StatusCodes.Status401Unauthorized,
                        ContentTypes = { "application/problem+json" }
                    };
                    return;
                }
            }
            await next();
        }
    }
}
