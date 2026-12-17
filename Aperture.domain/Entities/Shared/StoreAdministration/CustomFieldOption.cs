namespace Aperture.Domain.Entities
{
    /// <summary>1NF child table for Choice-type CustomFields options (D6), replacing pipe-delimited Choices.</summary>
    public class CustomFieldOption
    {
        public int CustomFieldOptionId { get; set; }
        public int FieldId { get; set; }
        public string OptionValue { get; set; } = string.Empty;
        public short SortOrder { get; set; }

        public CustomField? Field { get; set; }
    }
}
