using Aperture.Domain.Entities;

namespace Aperture.Domain.Rules
{
    /// <summary>
    /// Subscription plan ordering (Basic &lt; Standard &lt; Premium) and feature-tier checks.
    /// </summary>
    public static class PlanRules
    {
        public static int Rank(string? planCode) => (planCode ?? "").Trim().ToUpperInvariant() switch
        {
            PlanCodes.Basic => 1,
            PlanCodes.Standard => 2,
            PlanCodes.Premium => 3,
            _ => 0
        };

        public static bool IsValid(string? planCode) => Rank(planCode) > 0;

        public static bool IsAtLeast(string? actualPlan, string requiredPlan) =>
            Rank(actualPlan) >= Rank(requiredPlan) && Rank(requiredPlan) > 0;

        /// <summary>Standard and Premium: segments, Retention, Email, and BI dashboard (Lab 2).</summary>
        public static bool IsStandardOrUp(string? planCode) => IsAtLeast(planCode, PlanCodes.Standard);

        /// <summary>Premium only: managing branches (Final Lab, LF-R2).</summary>
        public static bool IsPremium(string? planCode) => IsAtLeast(planCode, PlanCodes.Premium);
    }
}
