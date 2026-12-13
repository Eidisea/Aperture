namespace Aperture.Domain.Entities
{
    /// <summary>
    /// A request to reorder an item for one branch (Stock: "Request stock"). It is On order until a stock count brings the
    /// item back above zero (then Received) or someone cancels it. One open request per item and branch.
    /// </summary>
    public class RestockRequest
    {
        public int RestockRequestId { get; set; }

        public int ProductId { get; set; }

        public int BranchId { get; set; } = Branch.MainBranchId;

        /// <summary>How many to order; empty when the staff member didn't say.</summary>
        public int? Quantity { get; set; }

        /// <summary>The supplier's expected arrival date, if known.</summary>
        public DateTime? ExpectedOn { get; set; }

        public string Status { get; set; } = RestockStatus.OnOrder;

        public DateTime RequestedAt { get; set; }

        public string RequestedBy { get; set; } = string.Empty;

        public TenantUser? RequestedByUser { get; set; }

        public DateTime? ClosedAt { get; set; }
    }

    public static class RestockStatus
    {
        public const string OnOrder = "On order", Received = "Received", Cancelled = "Cancelled";
    }
}
