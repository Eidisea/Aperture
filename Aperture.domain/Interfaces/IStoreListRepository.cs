using Aperture.Domain.Models.Common;
using Aperture.Domain.Models.StoreLists;

namespace Aperture.Domain.Interfaces
{
    public interface IStoreListRepository
    {
        Task<Paged<ProductCategoryDto>> ListCategoriesAsync(int companyId, string? q, bool includeInactive, int? page, int? size);
        Task<RepoResult<ProductCategoryDto>> CreateCategoryAsync(int companyId, string name, string kind, short sortOrder, bool isActive);
        Task<RepoResult<ProductCategoryDto>> UpdateCategoryAsync(int companyId, int id, string name, string kind, short sortOrder, bool isActive);

        Task<Paged<ComplaintTypeDto>> ListComplaintTypesAsync(int companyId, string? q, bool includeInactive, int? page, int? size);
        Task<RepoResult<ComplaintTypeDto>> CreateComplaintTypeAsync(int companyId, string name, short sortOrder, bool isActive);
        Task<RepoResult<ComplaintTypeDto>> UpdateComplaintTypeAsync(int companyId, int id, string name, short sortOrder, bool isActive);

        Task<Paged<CustomFieldDto>> ListCustomFieldsAsync(int companyId, string? q, bool includeInactive, int? page, int? size);
        Task<RepoResult<CustomFieldDto>> CreateCustomFieldAsync(int companyId, string label, string fieldType, string? choices, short sortOrder, bool isActive, bool isRequired, int maxCustomFields);
        Task<RepoResult<CustomFieldDto>> UpdateCustomFieldAsync(int companyId, int id, string label, string fieldType, string? choices, short sortOrder, bool isActive, bool isRequired, int maxCustomFields);
    }
}
