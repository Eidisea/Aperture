using System.Globalization;
using System.Security.Claims;
using Aperture.Api.Auth;
using Aperture.Domain.Entities;
using static Aperture.Api.Services.TenantApi;

namespace Aperture.Api.Services
{
    /// <summary>
    /// UC-11 store-defined lists: product categories, complaint types and custom fields.
    /// Validation rules live here; EF queries live in IStoreListRepository.
    /// </summary>
    public sealed class StoreListService
    {
        public const int MaxCustomFields = 10;   // plan 5.12: up to 10

        private readonly IStoreListRepository _repo;

        public StoreListService(IStoreListRepository repo) => _repo = repo;

        public Task<Paged<ProductCategoryDto>> ListCategoriesAsync(string? q, bool? includeInactive, int? page, int? size, ClaimsPrincipal u) =>
            _repo.ListCategoriesAsync(u.RequireCompanyId(), q, includeInactive == true, page, size);

        public async Task<IResult> CreateCategoryAsync(CategorySave body, ClaimsPrincipal u)
        {
            if (ValidateCategory(body) is IResult bad) return bad;
            var res = await _repo.CreateCategoryAsync(u.RequireCompanyId(), body.Name.Trim(), body.Kind, body.SortOrder, body.IsActive);
            return res.IsError ? ToErrorResult(res.Error!) : Results.Created($"/tenant/categories/{res.Value!.CategoryId}", res.Value);
        }

        public async Task<IResult> UpdateCategoryAsync(int id, CategorySave body, ClaimsPrincipal u)
        {
            if (ValidateCategory(body) is IResult bad) return bad;
            var res = await _repo.UpdateCategoryAsync(u.RequireCompanyId(), id, body.Name.Trim(), body.Kind, body.SortOrder, body.IsActive);
            return res.IsError ? ToErrorResult(res.Error!) : Results.Ok(res.Value);
        }

        public Task<Paged<ComplaintTypeDto>> ListComplaintTypesAsync(string? q, bool? includeInactive, int? page, int? size, ClaimsPrincipal u) =>
            _repo.ListComplaintTypesAsync(u.RequireCompanyId(), q, includeInactive == true, page, size);

        public async Task<IResult> CreateComplaintTypeAsync(ComplaintTypeSave body, ClaimsPrincipal u)
        {
            if (string.IsNullOrWhiteSpace(body.Name) || body.Name.Trim().Length > 60)
                return FieldError("name", "Enter a complaint type name (60 characters or fewer).");
            var res = await _repo.CreateComplaintTypeAsync(u.RequireCompanyId(), body.Name.Trim(), body.SortOrder, body.IsActive);
            return res.IsError ? ToErrorResult(res.Error!) : Results.Created($"/tenant/complaint-types/{res.Value!.ComplaintTypeId}", res.Value);
        }

        public async Task<IResult> UpdateComplaintTypeAsync(int id, ComplaintTypeSave body, ClaimsPrincipal u)
        {
            if (string.IsNullOrWhiteSpace(body.Name) || body.Name.Trim().Length > 60)
                return FieldError("name", "Enter a complaint type name (60 characters or fewer).");
            var res = await _repo.UpdateComplaintTypeAsync(u.RequireCompanyId(), id, body.Name.Trim(), body.SortOrder, body.IsActive);
            return res.IsError ? ToErrorResult(res.Error!) : Results.Ok(res.Value);
        }

        public Task<Paged<CustomFieldDto>> ListCustomFieldsAsync(string? q, bool? includeInactive, int? page, int? size, ClaimsPrincipal u) =>
            _repo.ListCustomFieldsAsync(u.RequireCompanyId(), q, includeInactive == true, page, size);

        public async Task<IResult> CreateCustomFieldAsync(CustomFieldSave body, ClaimsPrincipal u)
        {
            if (ValidateField(body) is IResult bad) return bad;
            var res = await _repo.CreateCustomFieldAsync(u.RequireCompanyId(), body.Label.Trim(), body.FieldType,
                NormalizeChoices(body), body.SortOrder, body.IsActive, body.IsRequired, MaxCustomFields);
            return res.IsError ? ToErrorResult(res.Error!) : Results.Created($"/tenant/custom-fields/{res.Value!.FieldId}", res.Value);
        }

        public async Task<IResult> UpdateCustomFieldAsync(int id, CustomFieldSave body, ClaimsPrincipal u)
        {
            if (ValidateField(body) is IResult bad) return bad;
            var res = await _repo.UpdateCustomFieldAsync(u.RequireCompanyId(), id, body.Label.Trim(), body.FieldType,
                NormalizeChoices(body), body.SortOrder, body.IsActive, body.IsRequired, MaxCustomFields);
            return res.IsError ? ToErrorResult(res.Error!) : Results.Ok(res.Value);
        }

        private static IResult? ValidateCategory(CategorySave b)
        {
            if (string.IsNullOrWhiteSpace(b.Name) || b.Name.Trim().Length > 60)
                return FieldError("name", "Enter a category name (60 characters or fewer).");
            if (!CategoryKinds.All.Contains(b.Kind))
                return FieldError("kind", "Kind must be Product or Service.");
            return null;
        }

        private static IResult? ValidateField(CustomFieldSave b)
        {
            if (string.IsNullOrWhiteSpace(b.Label) || b.Label.Trim().Length > 60)
                return FieldError("label", "Enter a field label (60 characters or fewer).");
            if (!CustomFieldTypes.All.Contains(b.FieldType))
                return FieldError("fieldType", "Field type must be Text, Number, Date or Choice.");
            if (b.FieldType == CustomFieldTypes.Choice && NormalizeChoices(b) == null)
                return FieldError("choices", "Add the choices, one per line.");
            return null;
        }

        private static string? NormalizeChoices(CustomFieldSave b)
        {
            if (b.FieldType != CustomFieldTypes.Choice) return null;
            var options = (b.Choices ?? "").Split('|', '\n').Select(o => o.Trim()).Where(o => o.Length > 0).Distinct().ToArray();
            return options.Length == 0 ? null : string.Join("|", options);
        }

        /// <summary>Checks a value typed for a custom field; returns the value to store, or an error.</summary>
        public static (string? Value, string? Error) ValidateFieldValue(CustomField field, string? raw)
        {
            var value = Clean(raw);
            if (value == null) return (null, null);
            if (value.Length > 200) return (null, $"{field.Label}: 200 characters or fewer.");
            switch (field.FieldType)
            {
                case CustomFieldTypes.Number:
                    return decimal.TryParse(value, NumberStyles.Number, CultureInfo.InvariantCulture, out _)
                        ? (value, null) : (null, $"{field.Label} must be a number.");
                case CustomFieldTypes.Date:
                    return DateTime.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.None, out var d)
                        ? (d.ToString("yyyy-MM-dd"), null) : (null, $"{field.Label} must be a date (yyyy-MM-dd).");
                case CustomFieldTypes.Choice:
                    var options = (field.Choices ?? "").Split('|');
                    return options.Contains(value) ? (value, null) : (null, $"{field.Label} must be one of: {string.Join(", ", options)}.");
                default:
                    return (value, null);
            }
        }
    }
}
