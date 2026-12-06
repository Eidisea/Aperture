namespace Aperture.domain.entities
{
    /// <summary>Subscription plan: BASIC, STANDARD or PREMIUM (master database).</summary>
    public class Plan
    {
        public string PlanCode { get; set; } = string.Empty;

        public string PlanName { get; set; } = string.Empty;

        public decimal MonthlyFee { get; set; }
    }
}
