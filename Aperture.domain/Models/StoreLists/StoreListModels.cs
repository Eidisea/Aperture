namespace Aperture.Domain.Models.StoreLists
{
    public sealed record CategorySave(string Name, string Kind, short SortOrder, bool IsActive);
    public sealed record ProductCategoryDto(int CategoryId, string Name, string Kind, short SortOrder, bool IsActive);
    public sealed record ComplaintTypeSave(string Name, short SortOrder, bool IsActive);
    public sealed record ComplaintTypeDto(int ComplaintTypeId, string Name, short SortOrder, bool IsActive);
    public sealed record CustomFieldSave(string Label, string FieldType, string? Choices, short SortOrder, bool IsActive, bool IsRequired = false);
    public sealed record CustomFieldDto(int FieldId, string Label, string FieldType, string? Choices, short SortOrder, bool IsActive, bool IsRequired);
}
