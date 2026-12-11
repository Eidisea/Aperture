using System.Globalization;
using Aperture.api.Auth;
using Aperture.domain.entities;
using Aperture.infrastructure.services;
using Microsoft.EntityFrameworkCore;
using static Aperture.api.Endpoints.Tenant.TenantApi;

namespace Aperture.api.Endpoints.Tenant
{
    public sealed record CategorySave(string Name, string Kind, short SortOrder, bool IsActive);
    public sealed record ProductCategoryDto(int CategoryId, string Name, string Kind, short SortOrder, bool IsActive);
    public sealed record ComplaintTypeSave(string Name, short SortOrder, bool IsActive);
    public sealed record ComplaintTypeDto(int ComplaintTypeId, string Name, short SortOrder, bool IsActive);
    public sealed record CustomFieldSave(string Label, string FieldType, string? Choices, short SortOrder, bool IsActive, bool IsRequired = false);
    public sealed record CustomFieldDto(int FieldId, string Label, string FieldType, string? Choices, short SortOrder, bool IsActive, bool IsRequired);

    /// <summary>
    /// UC-11 store-defined lists: product categories, complaint types and custom fields.
    /// Every user reads them (forms fill their combo boxes from here); only the Admin
    /// Client adds, renames or deactivates. Nothing is ever deleted.
    /// </summary>
    public static class StoreListEndpoints
    {
        public static void MapStoreListEndpoints(this RouteGroupBuilder tenant)
        {
            // ---------- Product categories ----------
            tenant.MapGet("/categories", async (string? q, bool? includeInactive, int? page, int? size, ITenantDbContextFactory f, System.Security.Claims.ClaimsPrincipal u) =>
            {
                await using var db = await f.OpenAsync(u);
                var query = db.ProductCategories.AsNoTracking().Where(x => includeInactive == true || x.IsActive);
                if (Clean(q) is string term) query = query.Where(x => x.Name.Contains(term) || x.Kind.Contains(term));
                return Results.Ok(await query.OrderBy(x => x.SortOrder).ThenBy(x => x.Name)
                    .Select(x => new ProductCategoryDto(x.CategoryId, x.Name, x.Kind, x.SortOrder, x.IsActive))
                    .ToPagedAsync(page, size));
            });

            tenant.MapPost("/categories", async (CategorySave body, ITenantDbContextFactory f, System.Security.Claims.ClaimsPrincipal u) =>
            {
                if (ValidateCategory(body) is IResult bad) return bad;
                await using var db = await f.OpenAsync(u);
                var name = body.Name.Trim();
                if (await db.ProductCategories.AsNoTracking().AnyAsync(x => x.Name == name))
                    return FieldError("name", $"A category named '{name}' already exists.", 409);
                var row = new ProductCategory { Name = name, Kind = body.Kind, SortOrder = body.SortOrder, IsActive = body.IsActive };
                db.ProductCategories.Add(row);
                await db.SaveChangesAsync();
                return Results.Created($"/tenant/categories/{row.CategoryId}", new ProductCategoryDto(row.CategoryId, row.Name, row.Kind, row.SortOrder, row.IsActive));
            }).RequireAuthorization(Policies.AdminClient);

            tenant.MapPut("/categories/{id:int}", async (int id, CategorySave body, ITenantDbContextFactory f, System.Security.Claims.ClaimsPrincipal u) =>
            {
                if (ValidateCategory(body) is IResult bad) return bad;
                await using var db = await f.OpenAsync(u);
                var row = await db.ProductCategories.FindAsync(id);
                if (row == null) return NotFound("The category");
                var name = body.Name.Trim();
                if (await db.ProductCategories.AsNoTracking().AnyAsync(x => x.Name == name && x.CategoryId != id))
                    return FieldError("name", $"A category named '{name}' already exists.", 409);
                row.Name = name; row.Kind = body.Kind; row.SortOrder = body.SortOrder; row.IsActive = body.IsActive;
                await db.SaveChangesAsync();
                return Results.Ok(new ProductCategoryDto(row.CategoryId, row.Name, row.Kind, row.SortOrder, row.IsActive));
            }).RequireAuthorization(Policies.AdminClient);

            // ---------- Complaint types ----------
            tenant.MapGet("/complaint-types", async (string? q, bool? includeInactive, int? page, int? size, ITenantDbContextFactory f, System.Security.Claims.ClaimsPrincipal u) =>
            {
                await using var db = await f.OpenAsync(u);
                var query = db.ComplaintTypes.AsNoTracking().Where(x => includeInactive == true || x.IsActive);
                if (Clean(q) is string term) query = query.Where(x => x.Name.Contains(term));
                return Results.Ok(await query.OrderBy(x => x.SortOrder).ThenBy(x => x.Name)
                    .Select(x => new ComplaintTypeDto(x.ComplaintTypeId, x.Name, x.SortOrder, x.IsActive))
                    .ToPagedAsync(page, size));
            });

            tenant.MapPost("/complaint-types", async (ComplaintTypeSave body, ITenantDbContextFactory f, System.Security.Claims.ClaimsPrincipal u) =>
            {
                if (string.IsNullOrWhiteSpace(body.Name) || body.Name.Trim().Length > 60)
                    return FieldError("name", "Enter a complaint type name (60 characters or fewer).");
                await using var db = await f.OpenAsync(u);
                var name = body.Name.Trim();
                if (await db.ComplaintTypes.AsNoTracking().AnyAsync(x => x.Name == name))
                    return FieldError("name", $"A complaint type named '{name}' already exists.", 409);
                var row = new ComplaintType { Name = name, SortOrder = body.SortOrder, IsActive = body.IsActive };
                db.ComplaintTypes.Add(row);
                await db.SaveChangesAsync();
                return Results.Created($"/tenant/complaint-types/{row.ComplaintTypeId}", new ComplaintTypeDto(row.ComplaintTypeId, row.Name, row.SortOrder, row.IsActive));
            }).RequireAuthorization(Policies.AdminClient);

            tenant.MapPut("/complaint-types/{id:int}", async (int id, ComplaintTypeSave body, ITenantDbContextFactory f, System.Security.Claims.ClaimsPrincipal u) =>
            {
                if (string.IsNullOrWhiteSpace(body.Name) || body.Name.Trim().Length > 60)
                    return FieldError("name", "Enter a complaint type name (60 characters or fewer).");
                await using var db = await f.OpenAsync(u);
                var row = await db.ComplaintTypes.FindAsync(id);
                if (row == null) return NotFound("The complaint type");
                var name = body.Name.Trim();
                if (await db.ComplaintTypes.AsNoTracking().AnyAsync(x => x.Name == name && x.ComplaintTypeId != id))
                    return FieldError("name", $"A complaint type named '{name}' already exists.", 409);
                row.Name = name; row.SortOrder = body.SortOrder; row.IsActive = body.IsActive;
                await db.SaveChangesAsync();
                return Results.Ok(new ComplaintTypeDto(row.ComplaintTypeId, row.Name, row.SortOrder, row.IsActive));
            }).RequireAuthorization(Policies.AdminClient);

            // ---------- Custom customer fields ----------
            tenant.MapGet("/custom-fields", async (string? q, bool? includeInactive, int? page, int? size, ITenantDbContextFactory f, System.Security.Claims.ClaimsPrincipal u) =>
            {
                await using var db = await f.OpenAsync(u);
                var query = db.CustomFields.AsNoTracking().Where(x => includeInactive == true || x.IsActive);
                if (Clean(q) is string term) query = query.Where(x => x.Label.Contains(term) || x.FieldType.Contains(term));
                return Results.Ok(await query.OrderBy(x => x.SortOrder).ThenBy(x => x.Label)
                    .Select(x => new CustomFieldDto(x.FieldId, x.Label, x.FieldType, x.Choices, x.SortOrder, x.IsActive, x.IsRequired))
                    .ToPagedAsync(page, size));
            });

            tenant.MapPost("/custom-fields", async (CustomFieldSave body, ITenantDbContextFactory f, System.Security.Claims.ClaimsPrincipal u) =>
            {
                if (ValidateField(body) is IResult bad) return bad;
                await using var db = await f.OpenAsync(u);
                var label = body.Label.Trim();
                if (await db.CustomFields.AsNoTracking().AnyAsync(x => x.Label == label))
                    return FieldError("label", $"A custom field named '{label}' already exists.", 409);
                if (body.IsActive && await db.CustomFields.AsNoTracking().CountAsync(x => x.IsActive) >= MaxCustomFields)
                    return Conflict($"A store can have up to {MaxCustomFields} custom fields. Deactivate one first.");
                var row = new CustomField
                {
                    Label = label, FieldType = body.FieldType, Choices = NormalizeChoices(body),
                    SortOrder = body.SortOrder, IsActive = body.IsActive, IsRequired = body.IsRequired
                };
                db.CustomFields.Add(row);
                await db.SaveChangesAsync();
                return Results.Created($"/tenant/custom-fields/{row.FieldId}", new CustomFieldDto(row.FieldId, row.Label, row.FieldType, row.Choices, row.SortOrder, row.IsActive, row.IsRequired));
            }).RequireAuthorization(Policies.AdminClient);

            tenant.MapPut("/custom-fields/{id:int}", async (int id, CustomFieldSave body, ITenantDbContextFactory f, System.Security.Claims.ClaimsPrincipal u) =>
            {
                if (ValidateField(body) is IResult bad) return bad;
                await using var db = await f.OpenAsync(u);
                var row = await db.CustomFields.FindAsync(id);
                if (row == null) return NotFound("The custom field");
                var label = body.Label.Trim();
                if (await db.CustomFields.AsNoTracking().AnyAsync(x => x.Label == label && x.FieldId != id))
                    return FieldError("label", $"A custom field named '{label}' already exists.", 409);
                if (row.FieldType != body.FieldType && await db.CustomerFieldValues.AsNoTracking().AnyAsync(v => v.FieldId == id))
                    return FieldError("fieldType", "Customers already have values for this field, so its type cannot change. Deactivate it and add a new field instead.", 409);
                if (body.IsActive && !row.IsActive && await db.CustomFields.AsNoTracking().CountAsync(x => x.IsActive) >= MaxCustomFields)
                    return Conflict($"A store can have up to {MaxCustomFields} custom fields. Deactivate one first.");
                row.Label = label; row.FieldType = body.FieldType; row.Choices = NormalizeChoices(body);
                row.SortOrder = body.SortOrder; row.IsActive = body.IsActive; row.IsRequired = body.IsRequired;
                await db.SaveChangesAsync();
                return Results.Ok(new CustomFieldDto(row.FieldId, row.Label, row.FieldType, row.Choices, row.SortOrder, row.IsActive, row.IsRequired));
            }).RequireAuthorization(Policies.AdminClient);
        }

        public const int MaxCustomFields = 10;   // plan 5.12: up to 10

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
            var options = (b.Choices ?? "").Split('|', '\n').Select(o => o.Trim()).Where(o => o.Length > 0).Distinct().ToArray();   // one per line, or a|b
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
