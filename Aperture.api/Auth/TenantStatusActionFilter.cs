using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.Infrastructure;

namespace Aperture.Api.Auth
{
    /// <summary>
    /// LF-R6 runtime guard on /tenant/* controllers: checks the 60s cached MasterCrm company status
    /// via ITenantStatusRepository and returns 401 ProblemDetails when ended or suspended.
    /// </summary>
    public sealed class TenantStatusActionFilter : IAsyncActionFilter
    {
        public const string SubscriptionEndedMessage = "This store's subscription has ended. Ask your administrator.";

        private readonly ITenantStatusRepository _tenantStatus;
        private readonly ProblemDetailsFactory _problems;

        public TenantStatusActionFilter(ITenantStatusRepository tenantStatus, ProblemDetailsFactory problems)
        {
            _tenantStatus = tenantStatus;
            _problems = problems;
        }

        public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
        {
            var companyId = context.HttpContext.User.GetCompanyId();
            if (companyId != null)
            {
                if (!await _tenantStatus.IsAllowedAsync(companyId.Value, context.HttpContext.RequestAborted))
                {
                    var pd = _problems.CreateProblemDetails(
                        context.HttpContext,
                        statusCode: StatusCodes.Status401Unauthorized,
                        detail: SubscriptionEndedMessage);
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
