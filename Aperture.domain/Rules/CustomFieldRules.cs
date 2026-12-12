using System.Globalization;
using Aperture.Domain.Entities;

namespace Aperture.Domain.Rules
{
    /// <summary>Pure validation rules for store-defined custom customer fields (UC-11).</summary>
    public static class CustomFieldRules
    {
        public static (string? Value, string? Error) ValidateFieldValue(CustomField field, string? raw)
        {
            var value = string.IsNullOrWhiteSpace(raw) ? null : raw.Trim();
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
                    var options = field.Options.OrderBy(o => o.SortOrder).Select(o => o.OptionValue).ToArray();
                    return options.Contains(value) ? (value, null) : (null, $"{field.Label} must be one of: {string.Join(", ", options)}.");
                default:
                    return (value, null);
            }
        }
    }
}
