using System.Linq;
namespace Aperture.Domain.Entities
{
    /// <summary>A kind of retention action the store offers (UC-07; a store list like Complaint types).</summary>
    public class RetentionActionType
    {
        public int ActionTypeId { get; set; }
        public string Name { get; set; } = string.Empty;
        /// <summary>Phase 8: a fixed code (<see cref="ActionTypeCodes"/>) for types the program relies on; null for the store's own.</summary>
        public string? Code { get; set; }
        public short SortOrder { get; set; }
        public bool IsActive { get; set; } = true;
    }

    /// <summary>
    /// What the store did about a customer it may be losing (UC-07, Lab 2 Phase 12). The risk reasons are copied from
    /// vw_CustomerRisk when the action is saved and never recomputed; the justification is required (15+ characters).
    /// Only one Pending action per customer.
    /// </summary>
    public class RetentionAction : ISyncTracked
    {
        // ----- sync (Revisions R1): see ISyncTracked -----
        public bool IsSynced { get; set; } = true;
        public System.DateTime? SyncedAt { get; set; }
        public System.Guid? ClientRowId { get; set; }

        public int ActionId { get; set; }
        public int CustomerId { get; set; }
        public int ActionTypeId { get; set; }
        public string InsightSource { get; set; } = string.Empty;   // one of the 7 KPI names, or "Graph 1" to "Graph 6"
        public string? RiskReasons { get; set; }
        public string Justification { get; set; } = string.Empty;
        public string AssignedToUserId { get; set; } = string.Empty;
        public string AssignedToName { get; set; } = string.Empty;
        public DateTime DueDate { get; set; }
        public string Status { get; set; } = RetentionStatus.Pending;
        public string? OutcomeNotes { get; set; }
        public string CreatedByUserId { get; set; } = string.Empty;
        public string CreatedByName { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
        public DateTime? OutcomeAt { get; set; }
        public string? OutcomeByUserId { get; set; }
        public string? OutcomeByName { get; set; }
        public int BranchId { get; set; } = Branch.MainBranchId;

        public Customer? Customer { get; set; }
        public RetentionActionType? ActionType { get; set; }
        public TenantUser? AssignedToUser { get; set; }
        public TenantUser? CreatedByUser { get; set; }
        public TenantUser? OutcomeByUser { get; set; }
    }

    public static class RetentionStatus
    {
        public const string Pending = "Pending", Retained = "Retained", NoResponse = "No response", Lost = "Lost";
        public static readonly string[] Outcomes = { Retained, NoResponse, Lost };
        public static readonly string[] All = { Pending, Retained, NoResponse, Lost };
    }

    /// <summary>"Based on": the dashboard's 7 KPIs and 6 graphs (Lab 2 plan, Phase 13), stored by these names.</summary>
    public static class InsightSources
    {
        public static readonly string[] Kpis =
        {
            "Active customers", "Repeat customer rate", "Inquiry conversion", "Complaint resolution", "Average rating",
            "At-risk customers", "Retention success"
        };
        public static readonly string[] Graphs = { "Graph 1", "Graph 2", "Graph 3", "Graph 4", "Graph 5", "Graph 6" };
        public static readonly string[] All = Kpis.Concat(Graphs).ToArray();
    }
}
