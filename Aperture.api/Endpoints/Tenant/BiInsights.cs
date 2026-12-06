using Aperture.domain.entities;
using Aperture.infrastructure.data;
using Microsoft.EntityFrameworkCore;
using static Aperture.api.Endpoints.Tenant.BiEndpoints;

namespace Aperture.api.Endpoints.Tenant
{
    /// <summary>
    /// The six graphs' notes (Revisions R3): what each shows, how to read it, and a rule-based insight with 1 to 3 suggestions.
    /// Transparent rules over the same numbers the graph draws, plus a few counts for the suggestions; no generated text.
    /// Suggestions read "Consider…", "Start with…"; when a rule finds nothing worth flagging, the insight says so plainly.
    /// </summary>
    public static class BiInsights
    {
        private static string Pct(int n, int d) => d == 0 ? "0%" : $"{Math.Round(100m * n / d):0}%";
        private static string Peso(decimal v) => "₱" + v.ToString("N0", En);
        private static string Month(string yyyyMM) => DateTime.ParseExact(yyyyMM + "-01", "yyyy-MM-dd", En).ToString("MMM yyyy", En);
        private static string Plural(int n, string one, string many) => $"{n} {(n == 1 ? one : many)}";

        public static async Task<IReadOnlyList<GraphNote>> NotesAsync(TenantCrmDbContext db, BiGraphs g, DateTime start, DateTime end, TenantSetting settings)
        {
            var until = end.AddDays(1);
            var t = GraphTitles;
            var notes = new List<GraphNote>();

            // ---------- Graph 1: returning vs new ----------
            {
                var total = g.ReturningVsNew.Sum(m => m.New + m.Returning);
                var returning = g.ReturningVsNew.Sum(m => m.Returning);
                var fresh = g.ReturningVsNew.Sum(m => m.New);
                // months with no receipts at all (the current month on its first days) don't count as dry
                var counted = g.ReturningVsNew.Where(m => m.New + m.Returning > 0).ToList();
                var dry = counted.Where(m => m.New <= 2).ToList();
                var best = g.ReturningVsNew.OrderByDescending(m => m.New).FirstOrDefault();
                string insight;
                var tips = new List<string>();
                if (total == 0) insight = "No receipts in this period.";
                else
                {
                    insight = $"Returning customers brought {returning} of {total} receipts ({Pct(returning, total)}); "
                              + $"new customers made {Plural(fresh, "first purchase", "first purchases")}"
                              + (best != null && best.New > 0 ? $", most in {Month(best.Month)} ({best.New})." : ".");
                    if (dry.Count >= 3)
                        tips.Add($"Consider a first-visit offer: {dry.Count} of {counted.Count} months had 2 or fewer new customers.");
                    var askedNeverBought = await db.Customers.CountAsync(c => c.IsActive
                        && db.Inquiries.Any(i => i.CustomerId == c.CustomerId && i.CreatedAt >= start && i.CreatedAt < until)
                        && !db.Purchases.Any(p => p.CustomerId == c.CustomerId && !p.IsVoided));
                    if (askedNeverBought > 0)
                        tips.Add($"Follow up the {Plural(askedNeverBought, "person who asked", "people who asked")} in this period but never bought.");
                    var flagged = await db.CustomerRisk.CountAsync(r => r.Segment == RiskSegments.AtRisk);
                    if (flagged > 0)
                        tips.Add($"Keep the returning customers coming: {flagged} of them are at risk today (Graph 6).");
                }
                notes.Add(new GraphNote(1, t[0], "Receipts each month: new customers (their first-ever receipt) and returning ones.",
                    "The top edge is all receipts; the amber band is returning customers, the light band on top is new ones.",
                    insight, Tips(tips, "Returning and new customers are both steady; keep up the follow-ups.")));
            }

            // ---------- Graph 2: inquiries by category ----------
            {
                var total = g.InquiryTopics.Sum(x => x.Count);
                var top = g.InquiryTopics.FirstOrDefault();
                string insight;
                var tips = new List<string>();
                if (top == null) insight = "No inquiries in this period.";
                else
                {
                    insight = $"{top.Label} lead with {top.Count} of {total} inquiries ({Pct(top.Count, total)}).";
                    var asked = await db.Inquiries.Where(i => i.CreatedAt >= start && i.CreatedAt < until && i.CategoryId == top.Id && i.ProductId != null)
                        .GroupBy(i => i.Product!.ProductName).Select(x => new { Name = x.Key, N = x.Count() })
                        .OrderByDescending(x => x.N).FirstOrDefaultAsync();
                    tips.Add(asked != null
                        ? $"Keep the most-asked {top.Label.ToLowerInvariant()} in stock and watch their waitlists: the {asked.Name} was asked about {Plural(asked.N, "time", "times")}."
                        : $"Keep the most-asked {top.Label.ToLowerInvariant()} in stock and watch their waitlists.");
                    var stale = DateTime.Now.AddDays(-settings.InquiryFollowUpDays);
                    var open = await db.Inquiries.CountAsync(i => i.CategoryId == top.Id && i.Status == InquiryStatus.Open && i.CreatedAt < stale);
                    if (open > 0) tips.Add($"Follow up the {Plural(open, "inquiry", "inquiries")} about {top.Label.ToLowerInvariant()} still open after {settings.InquiryFollowUpDays} days.");
                }
                notes.Add(new GraphNote(2, t[1], "Inquiries logged in the period, by product category.",
                    g.InquiryTopics.Count > Aperture.Charts.BiChartKit.MaxSlices ? "A bigger slice is a bigger share of all inquiries; the smallest categories are grouped as Other." : "A bigger slice is a bigger share of all inquiries.", insight,
                    Tips(tips, "Inquiries are spread evenly across the categories.")));
            }

            // ---------- Graph 3: complaints by type ----------
            {
                var total = g.ComplaintTypes.Sum(x => x.Count);
                var top = g.ComplaintTypes.FirstOrDefault();
                string insight;
                var tips = new List<string>();
                var overdueBefore = DateTime.Now.AddDays(-settings.ComplaintTimeLimitDays);
                var pastLimit = await db.Complaints.CountAsync(c => c.Status != ComplaintStatus.Resolved && c.CreatedAt < overdueBefore);
                if (top == null) insight = "No complaints in this period.";
                else
                {
                    insight = $"{top.Label} leads with {top.Count} of {total} complaints ({Pct(top.Count, total)}).";
                    var people = await db.Complaints.Where(c => c.CreatedAt >= start && c.CreatedAt < until && c.ComplaintTypeId == top.Id)
                        .Select(c => c.CustomerId).Distinct().CountAsync();
                    tips.Add(top.Label == "Delay"
                        ? $"Review repair turnaround first, and consider Priority service for the {Plural(people, "customer", "customers")} a delay affected."
                        : $"Look into {top.Label.ToLowerInvariant()} first: it affected {Plural(people, "customer", "customers")} in this period.");
                }
                if (pastLimit > 0) tips.Add($"Resolve the {Plural(pastLimit, "complaint", "complaints")} open past the {settings.ComplaintTimeLimitDays}-day limit.");
                notes.Add(new GraphNote(3, t[2], "Complaints logged in the period, by type.",
                    "Longer bars are more common problems; red marks the top one.", insight,
                    Tips(tips, "No complaint is open past the time limit.")));
            }

            // ---------- Graph 4: retention outcomes by action type ----------
            {
                var rated = g.RetentionOutcomes.Where(r => r.Total >= 5).ToList();
                string insight;
                var tips = new List<string>();
                var duePast = await db.RetentionActions.CountAsync(a => a.Status == RetentionStatus.Pending && a.DueDate < DateTime.Today);
                if (g.RetentionOutcomes.Count == 0) insight = "No retention action got an outcome in this period.";
                else if (rated.Count < 2)
                {
                    var only = g.RetentionOutcomes[0];
                    insight = $"{only.Label}: {only.Retained} of {only.Total} retained ({Pct(only.Retained, only.Total)}); too few outcomes to compare actions yet.";
                }
                else
                {
                    var best = rated.OrderByDescending(r => (double)r.Retained / r.Total).First();
                    var worst = rated.OrderBy(r => (double)r.Retained / r.Total).First();
                    insight = $"{best.Label} worked best: {best.Retained} of {best.Total} retained ({Pct(best.Retained, best.Total)}); "
                              + $"{worst.Label.ToLowerInvariant()} the least: {worst.Retained} of {worst.Total} ({Pct(worst.Retained, worst.Total)}).";
                    tips.Add($"Start with a {best.Label.ToLowerInvariant()} for the customers at risk now.");
                    var second = rated.OrderByDescending(r => (double)r.Retained / r.Total).Skip(1).First();
                    tips.Add($"Consider replacing {worst.Label.ToLowerInvariant()}s with a {best.Label.ToLowerInvariant()} or {second.Label.ToLowerInvariant()}.");
                }
                if (duePast > 0) tips.Add($"Record the outcome of the {Plural(duePast, "action", "actions")} past their due date.");
                notes.Add(new GraphNote(4, t[3], "Retention actions given an outcome in the period, by action type.",
                    "Darker cells are more common outcomes; read across a row to see how an action ends. Success is the share retained.", insight,
                    Tips(tips, "Keep logging an action for each customer at risk.")));
            }

            // ---------- Graph 5: days to resolve ----------
            {
                var limit = g.ComplaintTimeLimitDays;
                var done = g.ResolutionSpeed.Where(m => m.Average != null).ToList();
                string insight;
                var tips = new List<string>();
                if (done.Count == 0) insight = "No complaint logged in this period has been resolved yet.";
                else
                {
                    var over = done.Where(m => m.Average > limit).ToList();
                    var slow = done.OrderByDescending(m => m.Average).First();
                    insight = over.Count == 0
                        ? $"Every month averaged within the {limit}-day limit; the slowest was {Month(slow.Month)} at {slow.Average:0.0} days."
                        : $"{over.Count} of {done.Count} months averaged over the {limit}-day limit; the slowest was {Month(slow.Month)} at {slow.Average:0.0} days.";
                    var slowOnes = await db.Complaints.Where(c => c.CreatedAt >= start && c.CreatedAt < until && c.ResolvedAt != null)
                        .Select(c => new { c.ComplaintType!.Name, c.CreatedAt, ResolvedAt = c.ResolvedAt!.Value }).ToListAsync();
                    var late = slowOnes.Where(c => (c.ResolvedAt - c.CreatedAt).TotalDays > limit).ToList();
                    if (late.Count > 0)
                    {
                        var main = late.GroupBy(c => c.Name).OrderByDescending(x => x.Count()).First();
                        var who = late.Count == 1 ? $"The one complaint that took longer than {limit} days was {main.Key}"
                            : main.Count() == late.Count ? $"All {late.Count} complaints that took longer than {limit} days were {main.Key}"
                            : $"{main.Count()} of the {late.Count} complaints that took longer than {limit} days were {main.Key}";
                        tips.Add($"{who}: consider reviewing that work first.");
                    }
                }
                var overdueBefore = DateTime.Now.AddDays(-limit);
                var pastLimit = await db.Complaints.CountAsync(c => c.Status != ComplaintStatus.Resolved && c.CreatedAt < overdueBefore);
                if (pastLimit > 0) tips.Add($"Resolve the {Plural(pastLimit, "complaint", "complaints")} open past the limit first.");
                notes.Add(new GraphNote(5, t[4], "Average days from logging to resolving a complaint, by the month it was logged.",
                    $"Points above the dashed line went over the {limit}-day limit, shown in red.", insight,
                    Tips(tips, "Complaints are resolved within the limit; nothing is waiting past it.")));
            }

            // ---------- Graph 6: value at risk ----------
            {
                var people = g.ValueAtRisk.Sum(b => b.Customers);
                var value = g.ValueAtRisk.Sum(b => b.Value);
                string insight;
                var tips = new List<string>();
                if (people == 0) insight = "No customer is at risk or lost today.";
                else
                {
                    var all = await db.CustomerRisk.SumAsync(r => (decimal?)r.LifetimeValue) ?? 0m;
                    var top = g.ValueAtRisk.First(b => b.Customers > 0);
                    insight = $"{Plural(people, "customer", "customers")} worth {Peso(value)} are at risk or lost ({(all == 0 ? "0%" : $"{Math.Round(100m * value / all):0}%")} of all customer value); "
                              + $"the top band ({top.Label}) holds {top.Customers} worth {Peso(top.Value)}.";
                    var band = Bands.First(b => b.Key == top.Key);
                    var names = await (from r in db.CustomerRisk
                                       join c in db.Customers on r.CustomerId equals c.CustomerId
                                       where r.Segment == RiskSegments.AtRisk && r.LifetimeValue >= band.Min && r.LifetimeValue < band.Max
                                       orderby r.LifetimeValue descending
                                       select c.CustomerName).Take(3).ToListAsync();
                    if (names.Count > 0)
                        tips.Add($"Start with the top band: log actions for {string.Join(", ", names)}{(top.AtRisk > names.Count ? " and the others" : "")}.");
                    var pending = await (from r in db.CustomerRisk
                                         where (r.Segment == RiskSegments.AtRisk || r.Segment == RiskSegments.Lost)
                                               && db.RetentionActions.Any(a => a.CustomerId == r.CustomerId && a.Status == RetentionStatus.Pending)
                                         select r.CustomerId).CountAsync();
                    if (pending > 0) tips.Add($"{Plural(pending, "of them already has", "of them already have")} a pending action: record its outcome before logging another.");
                    var lost = g.ValueAtRisk.Sum(b => b.Lost);
                    if (lost > 0) tips.Add($"Consider a win-back offer for the {Plural(lost, "lost customer", "lost customers")} (worth {Peso(await LostValueAsync(db))}).");
                }
                notes.Add(new GraphNote(6, t[5], "Each dot is a customer At risk or Lost today; the stripes group them by how much they have spent with the store.",
                    "Higher dots are worth more; dots further right have been away longer. Start top-right.", insight,
                    Tips(tips, "Nobody to win back today.")));
            }
            return notes;
        }

        private static IReadOnlyList<string> Tips(List<string> tips, string whenNone) => tips.Count == 0 ? new[] { whenNone } : tips.Take(3).ToList();

        private static async Task<decimal> LostValueAsync(TenantCrmDbContext db) =>
            await db.CustomerRisk.Where(r => r.Segment == RiskSegments.Lost).SumAsync(r => (decimal?)r.LifetimeValue) ?? 0m;
    }
}
