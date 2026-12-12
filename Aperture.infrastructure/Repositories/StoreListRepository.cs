using Aperture.Domain.Entities;
using Aperture.Domain.Interfaces;
using Aperture.Domain.Models.Common;
using Aperture.Domain.Models.StoreLists;
using Aperture.Infrastructure.Tenancy;
using Microsoft.EntityFrameworkCore;
using static Aperture.Infrastructure.Repositories.RepoHelpers;

namespace Aperture.Infrastructure.Repositories
{
    public sealed class StoreListRepository : IStoreListRepository
    {
        private readonly ITenantDbContextFactory _factory;

        public StoreListRepository(ITenantDbContextFactory factory) => _factory = factory;

        public async Task<Paged<ProductCategoryDto>> ListCategoriesAsync(int companyId, string? q, bool includeInactive, int? page, int? size)
        {
            await using var db = await _factory.CreateAsync(companyId);
            var query = db.ProductCategories.AsNoTracking().Where(x => includeInactive || x.IsActive);
            if (Clean(q) is string term) query = query.Where(x => x.Name.Contains(term) || x.Kind.Contains(term));
            return await query.OrderBy(x => x.SortOrder).ThenBy(x => x.Name)
                .Select(x => new ProductCategoryDto(x.CategoryId, x.Name, x.Kind, x.SortOrder, x.IsActive))
                .ToPagedAsync(page, size);
        }

        public async Task<RepoResult<ProductCategoryDto>> CreateCategoryAsync(int companyId, string name, string kind, short sortOrder, bool isActive)
        {
            await using var db = await _factory.CreateAsync(companyId);
            if (await db.ProductCategories.AsNoTracking().AnyAsync(x => x.Name == name))
                return RepoResult<ProductCategoryDto>.Fail(RepoErrors.Field("name", $"A category named '{name}' already exists.", 409));
            var row = new ProductCategory { Name = name, Kind = kind, SortOrder = sortOrder, IsActive = isActive };
            db.ProductCategories.Add(row);
            await db.SaveChangesAsync();
            return RepoResult<ProductCategoryDto>.Ok(new ProductCategoryDto(row.CategoryId, row.Name, row.Kind, row.SortOrder, row.IsActive));
        }

        public async Task<RepoResult<ProductCategoryDto>> UpdateCategoryAsync(int companyId, int id, string name, string kind, short sortOrder, bool isActive)
        {
            await using var db = await _factory.CreateAsync(companyId);
            var row = await db.ProductCategories.FindAsync(id);
            if (row == null) return RepoResult<ProductCategoryDto>.Fail(RepoErrors.NotFound("The category"));
            if (await db.ProductCategories.AsNoTracking().AnyAsync(x => x.Name == name && x.CategoryId != id))
                return RepoResult<ProductCategoryDto>.Fail(RepoErrors.Field("name", $"A category named '{name}' already exists.", 409));
            row.Name = name; row.Kind = kind; row.SortOrder = sortOrder; row.IsActive = isActive;
            await db.SaveChangesAsync();
            return RepoResult<ProductCategoryDto>.Ok(new ProductCategoryDto(row.CategoryId, row.Name, row.Kind, row.SortOrder, row.IsActive));
        }

        public async Task<Paged<ComplaintTypeDto>> ListComplaintTypesAsync(int companyId, string? q, bool includeInactive, int? page, int? size)
        {
            await using var db = await _factory.CreateAsync(companyId);
            var query = db.ComplaintTypes.AsNoTracking().Where(x => includeInactive || x.IsActive);
            if (Clean(q) is string term) query = query.Where(x => x.Name.Contains(term));
            return await query.OrderBy(x => x.SortOrder).ThenBy(x => x.Name)
                .Select(x => new ComplaintTypeDto(x.ComplaintTypeId, x.Name, x.SortOrder, x.IsActive))
                .ToPagedAsync(page, size);
        }

        public async Task<RepoResult<ComplaintTypeDto>> CreateComplaintTypeAsync(int companyId, string name, short sortOrder, bool isActive)
        {
            await using var db = await _factory.CreateAsync(companyId);
            if (await db.ComplaintTypes.AsNoTracking().AnyAsync(x => x.Name == name))
                return RepoResult<ComplaintTypeDto>.Fail(RepoErrors.Field("name", $"A complaint type named '{name}' already exists.", 409));
            var row = new ComplaintType { Name = name, SortOrder = sortOrder, IsActive = isActive };
            db.ComplaintTypes.Add(row);
            await db.SaveChangesAsync();
            return RepoResult<ComplaintTypeDto>.Ok(new ComplaintTypeDto(row.ComplaintTypeId, row.Name, row.SortOrder, row.IsActive));
        }

        public async Task<RepoResult<ComplaintTypeDto>> UpdateComplaintTypeAsync(int companyId, int id, string name, short sortOrder, bool isActive)
        {
            await using var db = await _factory.CreateAsync(companyId);
            var row = await db.ComplaintTypes.FindAsync(id);
            if (row == null) return RepoResult<ComplaintTypeDto>.Fail(RepoErrors.NotFound("The complaint type"));
            if (await db.ComplaintTypes.AsNoTracking().AnyAsync(x => x.Name == name && x.ComplaintTypeId != id))
                return RepoResult<ComplaintTypeDto>.Fail(RepoErrors.Field("name", $"A complaint type named '{name}' already exists.", 409));
            row.Name = name; row.SortOrder = sortOrder; row.IsActive = isActive;
            await db.SaveChangesAsync();
            return RepoResult<ComplaintTypeDto>.Ok(new ComplaintTypeDto(row.ComplaintTypeId, row.Name, row.SortOrder, row.IsActive));
        }

        public async Task<Paged<CustomFieldDto>> ListCustomFieldsAsync(int companyId, string? q, bool includeInactive, int? page, int? size)
        {
            await using var db = await _factory.CreateAsync(companyId);
            var query = db.CustomFields.AsNoTracking().Where(x => includeInactive || x.IsActive);
            if (Clean(q) is string term) query = query.Where(x => x.Label.Contains(term) || x.FieldType.Contains(term));
            var paged = await query.OrderBy(x => x.SortOrder).ThenBy(x => x.Label)
                .Select(x => new
                {
                    x.FieldId, x.Label, x.FieldType, x.SortOrder, x.IsActive, x.IsRequired,
                    Options = x.Options.OrderBy(o => o.SortOrder).Select(o => o.OptionValue).ToList()
                })
                .ToPagedAsync(page, size);
            return new Paged<CustomFieldDto>(
                paged.Items.Select(x => new CustomFieldDto(
                    x.FieldId, x.Label, x.FieldType,
                    x.Options.Count > 0 ? string.Join("|", x.Options) : null,
                    x.SortOrder, x.IsActive, x.IsRequired)).ToList(),
                paged.Total);
        }

        public async Task<RepoResult<CustomFieldDto>> CreateCustomFieldAsync(int companyId, string label, string fieldType,
            string? choices, short sortOrder, bool isActive, bool isRequired, int maxCustomFields)
        {
            await using var db = await _factory.CreateAsync(companyId);
            if (await db.CustomFields.AsNoTracking().AnyAsync(x => x.Label == label))
                return RepoResult<CustomFieldDto>.Fail(RepoErrors.Field("label", $"A custom field named '{label}' already exists.", 409));
            if (isActive && await db.CustomFields.AsNoTracking().CountAsync(x => x.IsActive) >= maxCustomFields)
                return RepoResult<CustomFieldDto>.Fail(RepoErrors.Conflict($"A store can have up to {maxCustomFields} custom fields. Deactivate one first."));
            var row = new CustomField
            {
                Label = label, FieldType = fieldType,
                SortOrder = sortOrder, IsActive = isActive, IsRequired = isRequired
            };
            SyncOptions(row, fieldType, choices);
            db.CustomFields.Add(row);
            await db.SaveChangesAsync();
            var joined = row.Options.Count > 0 ? string.Join("|", row.Options.OrderBy(o => o.SortOrder).Select(o => o.OptionValue)) : null;
            return RepoResult<CustomFieldDto>.Ok(new CustomFieldDto(row.FieldId, row.Label, row.FieldType, joined, row.SortOrder, row.IsActive, row.IsRequired));
        }

        public async Task<RepoResult<CustomFieldDto>> UpdateCustomFieldAsync(int companyId, int id, string label, string fieldType,
            string? choices, short sortOrder, bool isActive, bool isRequired, int maxCustomFields)
        {
            await using var db = await _factory.CreateAsync(companyId);
            var row = await db.CustomFields.Include(x => x.Options).FirstOrDefaultAsync(x => x.FieldId == id);
            if (row == null) return RepoResult<CustomFieldDto>.Fail(RepoErrors.NotFound("The custom field"));
            if (await db.CustomFields.AsNoTracking().AnyAsync(x => x.Label == label && x.FieldId != id))
                return RepoResult<CustomFieldDto>.Fail(RepoErrors.Field("label", $"A custom field named '{label}' already exists.", 409));
            if (row.FieldType != fieldType && await db.CustomerFieldValues.AsNoTracking().AnyAsync(v => v.FieldId == id))
                return RepoResult<CustomFieldDto>.Fail(RepoErrors.Field("fieldType", "Customers already have values for this field, so its type cannot change. Deactivate it and add a new field instead.", 409));
            if (isActive && !row.IsActive && await db.CustomFields.AsNoTracking().CountAsync(x => x.IsActive) >= maxCustomFields)
                return RepoResult<CustomFieldDto>.Fail(RepoErrors.Conflict($"A store can have up to {maxCustomFields} custom fields. Deactivate one first."));
            row.Label = label; row.FieldType = fieldType;
            row.SortOrder = sortOrder; row.IsActive = isActive; row.IsRequired = isRequired;
            db.CustomFieldOptions.RemoveRange(row.Options);
            row.Options.Clear();
            SyncOptions(row, fieldType, choices);
            await db.SaveChangesAsync();
            var joined = row.Options.Count > 0 ? string.Join("|", row.Options.OrderBy(o => o.SortOrder).Select(o => o.OptionValue)) : null;
            return RepoResult<CustomFieldDto>.Ok(new CustomFieldDto(row.FieldId, row.Label, row.FieldType, joined, row.SortOrder, row.IsActive, row.IsRequired));
        }

        private static void SyncOptions(CustomField row, string fieldType, string? choices)
        {
            if (fieldType != CustomFieldTypes.Choice || string.IsNullOrWhiteSpace(choices)) return;
            short order = 1;
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var raw in choices.Split('|'))
            {
                var opt = raw.Trim();
                if (opt.Length == 0 || !seen.Add(opt)) continue;
                row.Options.Add(new CustomFieldOption
                {
                    OptionValue = opt.Length > 80 ? opt[..80] : opt,
                    SortOrder = order++
                });
            }
        }
    }
}
