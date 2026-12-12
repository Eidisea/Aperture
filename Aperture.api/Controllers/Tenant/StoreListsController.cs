using Aperture.Api.Auth;
using Aperture.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Aperture.Api.Controllers.Tenant
{
    /// <summary>UC-11: store-defined product/service categories, complaint types, and custom customer fields.</summary>
    [Route("tenant")]
    public sealed class StoreListsController : TenantControllerBase
    {
        private readonly StoreListService _lists;

        public StoreListsController(StoreListService lists) => _lists = lists;

        [HttpGet("categories")]
        public async Task<ActionResult<Paged<ProductCategoryDto>>> ListCategories(
            [FromQuery] string? q, [FromQuery] bool? includeInactive, [FromQuery] int? page, [FromQuery] int? size) =>
            Ok(await _lists.ListCategoriesAsync(q, includeInactive, page, size, User));

        [HttpPost("categories")]
        [Authorize(Policy = Policies.AdminClient)]
        public Task<IResult> CreateCategory([FromBody] CategorySave body) =>
            _lists.CreateCategoryAsync(body, User);

        [HttpPut("categories/{id:int}")]
        [Authorize(Policy = Policies.AdminClient)]
        public Task<IResult> UpdateCategory(int id, [FromBody] CategorySave body) =>
            _lists.UpdateCategoryAsync(id, body, User);

        [HttpGet("complaint-types")]
        public async Task<ActionResult<Paged<ComplaintTypeDto>>> ListComplaintTypes(
            [FromQuery] string? q, [FromQuery] bool? includeInactive, [FromQuery] int? page, [FromQuery] int? size) =>
            Ok(await _lists.ListComplaintTypesAsync(q, includeInactive, page, size, User));

        [HttpPost("complaint-types")]
        [Authorize(Policy = Policies.AdminClient)]
        public Task<IResult> CreateComplaintType([FromBody] ComplaintTypeSave body) =>
            _lists.CreateComplaintTypeAsync(body, User);

        [HttpPut("complaint-types/{id:int}")]
        [Authorize(Policy = Policies.AdminClient)]
        public Task<IResult> UpdateComplaintType(int id, [FromBody] ComplaintTypeSave body) =>
            _lists.UpdateComplaintTypeAsync(id, body, User);

        [HttpGet("custom-fields")]
        public async Task<ActionResult<Paged<CustomFieldDto>>> ListCustomFields(
            [FromQuery] string? q, [FromQuery] bool? includeInactive, [FromQuery] int? page, [FromQuery] int? size) =>
            Ok(await _lists.ListCustomFieldsAsync(q, includeInactive, page, size, User));

        [HttpPost("custom-fields")]
        [Authorize(Policy = Policies.AdminClient)]
        public Task<IResult> CreateCustomField([FromBody] CustomFieldSave body) =>
            _lists.CreateCustomFieldAsync(body, User);

        [HttpPut("custom-fields/{id:int}")]
        [Authorize(Policy = Policies.AdminClient)]
        public Task<IResult> UpdateCustomField(int id, [FromBody] CustomFieldSave body) =>
            _lists.UpdateCustomFieldAsync(id, body, User);
    }
}
