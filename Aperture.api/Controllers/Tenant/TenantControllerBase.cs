using Aperture.Api.Auth;
using Aperture.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Aperture.Api.Controllers.Tenant
{
    /// <summary>
    /// Base controller for every /tenant/* resource controller: enforces TenantUser JWT authorization,
    /// runs TenantStatusActionFilter (60s cached subscription guard), and exposes shared tenant actor/problem helpers.
    /// </summary>
    [ApiController]
    [Authorize(Policy = Policies.TenantUser)]
    [ServiceFilter(typeof(TenantStatusActionFilter))]
    public abstract class TenantControllerBase : ControllerBase
    {
        protected int CompanyId => User.RequireCompanyId();

        protected Actor CurrentActor => User.Actor();

        protected int BranchId => User.GetBranchId();

        protected IActionResult NotFoundProblem(string what) =>
            Problem(detail: $"{what} was not found.", statusCode: StatusCodes.Status404NotFound);

        protected IActionResult ForbiddenProblem(string detail) =>
            Problem(detail: detail, statusCode: StatusCodes.Status403Forbidden);

        protected IActionResult BadRequestProblem(string detail) =>
            Problem(detail: detail, statusCode: StatusCodes.Status400BadRequest);

        protected IActionResult ConflictProblem(string detail) =>
            Problem(detail: detail, statusCode: StatusCodes.Status409Conflict);
    }
}
