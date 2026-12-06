namespace Aperture_CRM.Models.Rows
{
    /// <summary>An Interactions list row: date, type, customer, a one-line summary, status and who logged it.</summary>
    public sealed class InteractionListRow
    {
        public string Kind { get; set; }
        public int Id { get; set; }
        public string Date { get; set; }
        public string Type { get; set; }
        public string CustomerName { get; set; }
        public string Summary { get; set; }
        public string Status { get; set; }
        public string LoggedBy { get; set; }
    }
}
