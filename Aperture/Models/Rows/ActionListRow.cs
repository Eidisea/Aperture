namespace Aperture_CRM.Models.Rows
{
    /// <summary>One retention action in Retention → Actions: Date, Customer, Action, Based on, Assigned to, Due ("· overdue"), Status.</summary>
    public sealed class ActionListRow
    {
        public int ActionId { get; set; }
        public string Date { get; set; }
        public string CustomerName { get; set; }
        public string Action { get; set; }
        public string BasedOn { get; set; }
        public string AssignedTo { get; set; }
        public string Due { get; set; }
        public string Status { get; set; }
    }
}
