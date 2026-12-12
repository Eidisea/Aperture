namespace Aperture.Domain.Entities
{
    /// <summary>
    /// Store-defined extra customer detail (UC-11), e.g. "Camera system".
    /// Shown under "Additional details" and searchable; never used by analytics.
    /// Deactivate, never delete: old values stay readable.
    /// </summary>
    public class CustomField
    {
        public int FieldId { get; set; }

        public string Label { get; set; } = string.Empty;

        public string FieldType { get; set; } = CustomFieldTypes.Text;   // Text, Number, Date, Choice

        public string? Choices { get; set; }                             // Choice only: options separated by '|'

        public short SortOrder { get; set; }

        public bool IsActive { get; set; } = true;

        public bool IsRequired { get; set; }                             // Add contact asks for it (plan 5.12)

        public List<CustomFieldOption> Options { get; set; } = new();
    }

    /// <summary>One value per customer per filled-in field (stored as text; dates as yyyy-MM-dd).</summary>
    public class CustomerFieldValue : ISyncTracked
    {
        // ----- sync (Revisions R1): see ISyncTracked -----
        public bool IsSynced { get; set; } = true;
        public System.DateTime? SyncedAt { get; set; }
        public System.Guid? ClientRowId { get; set; }

        public int CustomerId { get; set; }

        public int FieldId { get; set; }

        public string Value { get; set; } = string.Empty;

        public Customer? Customer { get; set; }

        public CustomField? Field { get; set; }
    }

    public static class CustomFieldTypes
    {
        public const string Text = "Text";
        public const string Number = "Number";
        public const string Date = "Date";
        public const string Choice = "Choice";
        public static readonly string[] All = { Text, Number, Date, Choice };
    }
}
