using System.Globalization;
using Aperture.Domain.Entities;
using Aperture.Domain.Entities.AdminClient.StoreAdministration;
using Aperture.Domain.Entities.Manager.ReportsAndAnalytics;
using Aperture.Domain.Rules;
using Aperture.Infrastructure.Data;
using Aperture.Infrastructure.Time;
using Microsoft.EntityFrameworkCore;

namespace Aperture.Infrastructure.Repositories
{
    /// <summary>
    /// Final round P7 (notes 6 and 7): freezes why a retention action was created, and stamps promotion conversions.
    /// Evidence is read in a fixed number of queries for the whole batch (never one query per customer) and written in the
    /// same SaveChanges as the action, so an action never exists without its evidence.
    /// </summary>
    internal static class PromotionEvidence
    {
        private static readonly CultureInfo En = CultureInfo.InvariantCulture;

        internal sealed record CustomerFacts(int CustomerId, string Segment, int? MatchedRuleId, int DaysSinceLast, decimal ExpectedCycleDays,
            decimal? RecentAvgRating, decimal LifetimeValue, int Receipts, int? LastReceiptId, int? OpenComplaintId, int? OpenComplaintDays,
            int? LastFeedbackId, DateTime? LastEngagedAt)
        {
            public string ValueBand => ValueBands.LabelFor(LifetimeValue);
        }

        internal sealed record Batch(Dictionary<int, CustomerFacts> Facts, Dictionary<int, RetentionRule> Rules);

        public static async Task<Batch> LoadAsync(TenantCrmDbContext db, IReadOnlyCollection<int> customerIds, CancellationToken ct = default)
        {
            var ids = customerIds.Distinct().ToList();
            var risk = await db.CustomerRisk.AsNoTracking().Where(r => ids.Contains(r.CustomerId))
                .Select(r => new { r.CustomerId, r.Segment, r.MatchedRuleId, r.DaysSinceLast, r.ExpectedCycleDays, r.RecentAvgRating, r.LifetimeValue, r.Receipts })
                .ToListAsync(ct);
            var lastReceipts = await db.Receipts.AsNoTracking()
                .Where(r => ids.Contains(r.CustomerId) && r.Lines.Any(p => !p.IsVoided))
                .Select(r => new { r.CustomerId, r.ReceiptId, r.PurchaseDate }).ToListAsync(ct);
            var openComplaints = await db.Complaints.AsNoTracking()
                .Where(c => ids.Contains(c.CustomerId) && c.Status != ComplaintStatus.Resolved)
                .Select(c => new { c.CustomerId, c.ComplaintId, c.CreatedAt }).ToListAsync(ct);
            var feedback = await db.Feedback.AsNoTracking().Where(f => ids.Contains(f.CustomerId))
                .GroupBy(f => f.CustomerId).Select(g => new { CustomerId = g.Key, Id = g.Max(f => f.FeedbackId), At = g.Max(f => f.CreatedAt) }).ToListAsync(ct);
            var inquiries = await db.Inquiries.AsNoTracking().Where(i => ids.Contains(i.CustomerId))
                .GroupBy(i => i.CustomerId).Select(g => new { CustomerId = g.Key, At = g.Max(i => i.CreatedAt) }).ToListAsync(ct);
            var complaintsAt = await db.Complaints.AsNoTracking().Where(c => ids.Contains(c.CustomerId))
                .GroupBy(c => c.CustomerId).Select(g => new { CustomerId = g.Key, At = g.Max(c => c.CreatedAt) }).ToListAsync(ct);
            var actionsAt = await db.RetentionActions.AsNoTracking().Where(a => ids.Contains(a.CustomerId))
                .GroupBy(a => a.CustomerId).Select(g => new { CustomerId = g.Key, At = g.Max(a => a.CreatedAt) }).ToListAsync(ct);

            var today = StoreClock.Today;
            var facts = new Dictionary<int, CustomerFacts>();
            foreach (var r in risk)
            {
                var last = lastReceipts.Where(x => x.CustomerId == r.CustomerId).OrderByDescending(x => x.PurchaseDate).ThenByDescending(x => x.ReceiptId).FirstOrDefault();
                var open = openComplaints.Where(x => x.CustomerId == r.CustomerId).OrderBy(x => x.CreatedAt).FirstOrDefault();
                var engaged = new DateTime?[]
                {
                    feedback.FirstOrDefault(x => x.CustomerId == r.CustomerId)?.At, inquiries.FirstOrDefault(x => x.CustomerId == r.CustomerId)?.At,
                    complaintsAt.FirstOrDefault(x => x.CustomerId == r.CustomerId)?.At, actionsAt.FirstOrDefault(x => x.CustomerId == r.CustomerId)?.At
                }.Where(x => x != null).Max();
                facts[r.CustomerId] = new CustomerFacts(r.CustomerId, r.Segment, r.MatchedRuleId, r.DaysSinceLast, r.ExpectedCycleDays, r.RecentAvgRating,
                    r.LifetimeValue, r.Receipts, last?.ReceiptId, open?.ComplaintId, open == null ? null : (today - open.CreatedAt.Date).Days,
                    feedback.FirstOrDefault(x => x.CustomerId == r.CustomerId)?.Id, engaged);
            }

            var ruleIds = facts.Values.Where(f => f.MatchedRuleId != null).Select(f => f.MatchedRuleId!.Value).Distinct().ToList();
            var rules = await db.RetentionRules.AsNoTracking().Include(r => r.Conditions).Where(r => ruleIds.Contains(r.RuleId)).ToListAsync(ct);
            return new Batch(facts, rules.ToDictionary(r => r.RuleId));
        }

        /// <summary>The evidence rows for one new action; empty when the customer has no purchases (not in vw_CustomerRisk).</summary>
        public static List<RetentionActionEvidence> For(Batch batch, int customerId, RetentionAction action, TenantSetting settings)
        {
            var list = new List<RetentionActionEvidence>();
            if (!batch.Facts.TryGetValue(customerId, out var f)) return list;
            var now = StoreClock.Now;
            RetentionActionEvidence Row(string type, string metric, string? op, decimal? seen, decimal? threshold, string? setting, int? ruleId,
                string? table, int? sourceId, string summary) => new()
            {
                Action = action, EvidenceType = type, Metric = metric, Operator = op, ObservedValue = seen, Threshold = threshold,
                ThresholdSetting = setting, RuleId = ruleId, SourceTable = table, SourceId = sourceId,
                Summary = summary.Length > 300 ? summary[..300] : summary, RecordedAt = now
            };

            var usedMetrics = new HashSet<string>();
            if (f.MatchedRuleId is int ruleId && batch.Rules.TryGetValue(ruleId, out var rule))
            {
                foreach (var c in rule.Conditions.OrderBy(c => c.LogicalGroup).ThenBy(c => c.ConditionId))
                {
                    var threshold = c.CompareToSetting != null ? SettingValue(settings, c.CompareToSetting) : c.ThresholdValue;
                    var (seen, table, source, text) = Observe(f, c.Metric, settings);
                    usedMetrics.Add(c.Metric);
                    list.Add(Row(EvidenceTypes.RuleCondition, c.Metric, c.Operator, seen, threshold, c.CompareToSetting, rule.RuleId, table, source,
                        $"{rule.Name}: {text} (rule: {Label(c.Metric)} {Symbol(c.Operator)} {Format(threshold)}{(c.CompareToSetting != null ? $", from {c.CompareToSetting}" : "")})."));
                }
            }
            list.Add(Row(EvidenceTypes.Context, RuleMetrics.LifetimeValue, null, f.LifetimeValue, null, null, null, null, null,
                $"Lifetime value ₱{f.LifetimeValue.ToString("N2", En)} ({f.ValueBand}) over {f.Receipts} receipt{(f.Receipts == 1 ? "" : "s")}."));
            if (!usedMetrics.Contains(RuleMetrics.DaysSinceLastPurchase) && !usedMetrics.Contains(RuleMetrics.CycleRatio))
            {
                var (seen, table, source, text) = Observe(f, RuleMetrics.DaysSinceLastPurchase, settings);
                list.Add(Row(EvidenceTypes.Context, RuleMetrics.DaysSinceLastPurchase, null, seen, null, null, null, table, source, text + "."));
            }
            return list;
        }

        private static (decimal? Seen, string? Table, int? SourceId, string Text) Observe(CustomerFacts f, string metric, TenantSetting s) => metric switch
        {
            RuleMetrics.CycleRatio => (f.ExpectedCycleDays == 0 ? null : Math.Round(f.DaysSinceLast / f.ExpectedCycleDays, 4), "Receipts", f.LastReceiptId,
                $"no purchase in {f.DaysSinceLast} days, {(f.ExpectedCycleDays == 0 ? 0 : f.DaysSinceLast / f.ExpectedCycleDays):0.00}× the usual {f.ExpectedCycleDays:0} days"),
            RuleMetrics.DaysSinceLastPurchase => (f.DaysSinceLast, "Receipts", f.LastReceiptId, $"last purchase {f.DaysSinceLast} days ago"),
            RuleMetrics.EngagedInWindow => (f.LastEngagedAt != null && f.LastEngagedAt.Value >= StoreClock.Today.AddDays(-s.EngagementWindowDays) ? 1 : 0, null, null,
                f.LastEngagedAt == null ? "no inquiry, complaint, rating or action on record"
                    : $"last contact {f.LastEngagedAt.Value.ToString("MMM d, yyyy", En)} (window {s.EngagementWindowDays} days)"),
            RuleMetrics.OpenComplaintDays => (f.OpenComplaintDays, "Complaints", f.OpenComplaintId,
                f.OpenComplaintDays == null ? "no open complaint" : $"complaint open {f.OpenComplaintDays} days"),
            RuleMetrics.RecentAvgRating => (f.RecentAvgRating, "Feedback", f.LastFeedbackId,
                f.RecentAvgRating == null ? "no ratings" : $"recent ratings average {f.RecentAvgRating:0.0}"),
            RuleMetrics.LifetimeValue => (f.LifetimeValue, null, null, $"lifetime value ₱{f.LifetimeValue.ToString("N2", En)}"),
            RuleMetrics.ReceiptsCount => (f.Receipts, null, null, $"{f.Receipts} receipts"),
            _ => (null, null, null, metric)
        };

        private static decimal? SettingValue(TenantSetting s, string name) => name switch
        {
            "RecencyMultiplier" => s.RecencyMultiplier,
            "LostMultiplier" => s.LostMultiplier,
            "ComplaintTimeLimitDays" => s.ComplaintTimeLimitDays,
            "LowRatingThreshold" => s.LowRatingThreshold,
            "EngagementWindowDays" => s.EngagementWindowDays,
            "NewCustomerDays" => s.NewCustomerDays,
            _ => null
        };

        private static string Label(string metric) => metric switch
        {
            RuleMetrics.CycleRatio => "days since last purchase ÷ usual cycle",
            RuleMetrics.DaysSinceLastPurchase => "days since last purchase",
            RuleMetrics.EngagedInWindow => "contacted in the engagement window",
            RuleMetrics.OpenComplaintDays => "days a complaint is open",
            RuleMetrics.RecentAvgRating => "recent average rating",
            RuleMetrics.LifetimeValue => "lifetime value",
            RuleMetrics.ReceiptsCount => "receipts",
            _ => metric
        };

        private static string Symbol(string op) => op switch
        {
            RuleOperators.Gt => ">", RuleOperators.Gte => "≥", RuleOperators.Lt => "<", RuleOperators.Lte => "≤",
            RuleOperators.Eq => "=", RuleOperators.Neq => "≠", _ => op
        };

        private static string Format(decimal? v) => v == null ? "—" : v.Value.ToString("0.##", En);

        /// <summary>
        /// Stamps the most recent promotional email (not test mode, sent, not converted yet) sent to the customer within the
        /// conversion window before this receipt: last-touch attribution. Safe to run twice; it never touches a converted send.
        /// </summary>
        public static async Task StampConversionAsync(TenantCrmDbContext db, int customerId, string receiptNo, DateTime purchaseDate)
        {
            var receiptId = await db.Receipts.AsNoTracking().Where(r => r.ReceiptNo == receiptNo).Select(r => (int?)r.ReceiptId).FirstOrDefaultAsync();
            if (receiptId == null) return;
            var window = await db.TenantSettings.AsNoTracking().Select(s => s.PromoConversionWindowDays).FirstOrDefaultAsync();
            if (window <= 0) window = 30;
            var from = purchaseDate.Date.AddDays(-window);
            var until = purchaseDate.Date.AddDays(1);
            var now = StoreClock.Now;
            var sendId = await db.EmailSends.AsNoTracking()
                .Where(s => s.CustomerId == customerId && !s.TestMode && s.Status == EmailSendStatus.Sent && s.ConvertedReceiptId == null
                            && s.SentAt >= from && s.SentAt < until)
                .OrderByDescending(s => s.SentAt).Select(s => (int?)s.SendId).FirstOrDefaultAsync();
            if (sendId != null)
            {
                await db.EmailSends.Where(s => s.SendId == sendId.Value && s.ConvertedReceiptId == null)
                    .ExecuteUpdateAsync(u => u.SetProperty(s => s.ConvertedReceiptId, receiptId)
                        .SetProperty(s => s.ConvertedAt, now)
                        .SetProperty(s => s.ConversionWindowDays, (short)window));
            }
            // D3=A: also attribute organic conversions for any control-group holdout within the same window
            var holdoutId = await db.PromotionHoldouts.AsNoTracking()
                .Where(h => h.CustomerId == customerId && h.ConvertedReceiptId == null
                            && h.HeldOutAt >= from && h.HeldOutAt < until)
                .OrderByDescending(h => h.HeldOutAt).Select(h => (int?)h.HoldoutId).FirstOrDefaultAsync();
            if (holdoutId != null)
            {
                await db.PromotionHoldouts.Where(h => h.HoldoutId == holdoutId.Value && h.ConvertedReceiptId == null)
                    .ExecuteUpdateAsync(u => u.SetProperty(h => h.ConvertedReceiptId, receiptId)
                        .SetProperty(h => h.ConvertedAt, now));
            }
        }
    }
}
