using Aperture.Domain.Entities.Manager.ReportsAndAnalytics;

namespace Aperture.Domain.Rules
{
    /// <summary>
    /// Parses the delimited risk-reason text produced by vw_CustomerRisk (" · "-separated) into structured
    /// RiskReason IDs and per-reason summaries for RetentionActionReasons dual-write and backfill (Note 1).
    /// </summary>
    public static class RiskReasonParser
    {
        public static IReadOnlyList<(byte ReasonId, string Summary)> Parse(string? reasonsText, string? segment = null)
        {
            if (string.IsNullOrWhiteSpace(reasonsText)) return Array.Empty<(byte, string)>();

            var seen = new HashSet<byte>();
            var list = new List<(byte, string)>();
            var parts = reasonsText.Split(new[] { " · ", "·" }, StringSplitOptions.RemoveEmptyEntries);

            foreach (var raw in parts)
            {
                var part = raw.Trim();
                if (part.Length == 0) continue;

                byte id;
                if (part.StartsWith("No purchase in ", StringComparison.OrdinalIgnoreCase))
                {
                    id = string.Equals(segment, "Lost", StringComparison.OrdinalIgnoreCase)
                        ? RiskReasonCodes.LostCycleId
                        : RiskReasonCodes.OverdueCycleId;
                }
                else if (part.StartsWith("Complaint open ", StringComparison.OrdinalIgnoreCase))
                {
                    id = RiskReasonCodes.OpenComplaintPastLimitId;
                }
                else if (part.StartsWith("Last rating", StringComparison.OrdinalIgnoreCase) ||
                         part.StartsWith("Last ", StringComparison.OrdinalIgnoreCase) && part.Contains("rating", StringComparison.OrdinalIgnoreCase))
                {
                    id = RiskReasonCodes.LowRecentRatingId;
                }
                else
                {
                    id = RiskReasonCodes.RuleCustomId;
                }

                if (seen.Add(id))
                {
                    var clipped = part.Length > 200 ? part.Substring(0, 200) : part;
                    list.Add((id, clipped));
                }
            }

            return list;
        }
    }
}
