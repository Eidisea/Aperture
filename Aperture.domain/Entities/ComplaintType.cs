namespace Aperture.Domain.Entities
{
    /// <summary>Store-defined list (UC-11): the kinds of complaint the store tracks.</summary>
    public class ComplaintType
    {
        public int ComplaintTypeId { get; set; }

        public string Name { get; set; } = string.Empty;

        public short SortOrder { get; set; }

        public bool IsActive { get; set; } = true;
    }
}
