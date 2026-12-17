using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Linq;
using Aperture.Charts;
using Aperture_CRM.Models.AdminClient.StoreAdministration;
using Aperture_CRM.Models.Manager.ReportsAndAnalytics;
using Aperture_CRM.Models.Shared.Auth;
using Aperture_CRM.Models.Shared.Common;
using Aperture_CRM.Models.Shared.MessageStaff;
using Aperture_CRM.Models.SuperAdmin.PlatformAdministration;

namespace Aperture_CRM.Models.Shared.ReportsAndAnalytics
{
    /// <summary>
    /// One part of a dashboard graph (Revisions R3, R5): an area band, a doughnut slice, a bar, a heatmap cell, a line marker, a
    /// scatter dot or a value band. What the hover card says, and what a click opens: the key GET /bi/graphs/{n}/records takes and
    /// how many records it must return; a scatter dot opens its customer instead.
    /// </summary>
    public sealed class GraphPart
    {
        public int Graph { get; set; }
        public string Key { get; set; }          // the records endpoint's key: "2026-05:new", "other", "1:retained", "2026-06", "b1"; "c:42" for a dot
        public string Label { get; set; }        // the month, category, action, customer or band
        public string Value { get; set; }        // the exact value with its unit: "27 receipts", "12.7 days on average"
        public string Context { get; set; }      // its share of the total, or the change from the previous point
        public string Meaning { get; set; }      // one line on what that part means
        public int Count { get; set; }           // the records behind it: the detail panel's list must have exactly this many
        public string CountText { get; set; }    // "27 receipts", "17 complaints"
        public int CustomerId { get; set; }      // a scatter dot: the customer it opens (0 for every other part)

        /// <summary>The detail panel's subtitle: the part and its number ("Delay · 44 complaints").</summary>
        public string Header => Value == CountText ? $"{Label} · {Value}" : $"{Label} · {Value} · {CountText}";
    }

    /// <summary>
    /// Which part of the six graphs is under the mouse, and what it means. The positions follow Shared\BiChartKit.cs, which draws the
    /// graphs: months at x = 0, 1, 2…; the doughnut round (0, 0); bars and heatmap rows at y = n − 1 − i; the scatter by days and value.
    /// </summary>
    public static class GraphParts
    {
        private static readonly CultureInfo En = CultureInfo.InvariantCulture;

        // ---------------- what the graphs are drawn from ----------------
        /// <summary>Graph 2's slices: at most six, the smallest grouped as "Other" (the same rule as the API's records).</summary>
        public static List<Slice> Slices(BiGraphs g) => BiChartKit.GroupSlices(
            g.InquiryTopics.Select(t => t.Id == null ? "none" : t.Id.Value.ToString(En)).ToList(),
            g.InquiryTopics.Select(t => t.Label).ToList(), g.InquiryTopics.Select(t => (double)t.Count).ToList());

        /// <summary>Graph 6's dots: one per customer At risk or Lost today.</summary>
        public static List<Dot> Dots(BiGraphs g) => g.ValuePoints.Select(p => new Dot
        {
            Id = p.CustomerId, Days = p.DaysSinceLast, Value = (double)p.LifetimeValue, Lost = p.Segment == "Lost"
        }).ToList();

        /// <summary>Graph 6's band stripes, each labelled "n customers · ₱X".</summary>
        public static List<BandStripe> Stripes(BiGraphs g) => g.ValueAtRisk.Select(b => new BandStripe
        {
            Key = b.Key, Min = (double)b.Min, Max = b.Max == null ? double.PositiveInfinity : (double)b.Max.Value,
            Label = $"{Plural(b.Customers, "customer", "customers")} · {BiChartKit.Compact((double)b.Value)}"
        }).ToList();

        // ---------------- what the mouse is over ----------------
        /// <summary>
        /// The part under a point in data units, or null. pixelOf turns data units into the control's pixels, so the line's markers
        /// (within lineTolerance) and the scatter's dots (within dotTolerance) are found by their distance on screen.
        /// </summary>
        public static GraphPart Hit(BiGraphs g, int graph, double x, double y, Func<double, double, PointF> pixelOf = null,
            PointF mouse = default(PointF), float lineTolerance = 12, float dotTolerance = 10)
        {
            if (g == null) return null;
            switch (graph)
            {
                case 1:
                {
                    var i = (int)Math.Round(x);
                    if (i < 0 || i >= g.ReturningVsNew.Count || g.ReturningVsNew[i].Total == 0) return null;
                    var m = g.ReturningVsNew[i];
                    // the band under the mouse; above both bands, the month's total
                    var band = y <= m.Returning && m.Returning > 0 ? "returning" : y <= m.Total && m.New > 0 ? "new" : "all";
                    return Area(g, i, band);
                }
                case 2:
                {
                    var slices = Slices(g);
                    var i = BiChartKit.SliceAt(slices, x, y);
                    return i < 0 ? null : Topic(g, slices, i);
                }
                case 3: { var i = Row(y, g.ComplaintTypes.Count); return i < 0 ? null : Complaint(g, i); }
                case 4:
                {
                    var (row, col) = BiChartKit.CellAt(g.RetentionOutcomes.Count, x, y);
                    if (row < 0) return null;
                    var status = BiChartKit.OutcomeColumns[col];
                    return Count(g.RetentionOutcomes[row], status) == 0 ? null : Outcome(g, row, status);
                }
                case 5:
                {
                    var best = -1;
                    var bestDistance = double.MaxValue;
                    for (var i = 0; i < g.ResolutionSpeed.Count; i++)
                    {
                        var m = g.ResolutionSpeed[i];
                        if (m.Average == null || m.Count == 0) continue;
                        var d = pixelOf == null ? Math.Abs(x - i) * 40 : Distance(pixelOf(i, (double)m.Average.Value), mouse);
                        if (d < bestDistance) { bestDistance = d; best = i; }
                    }
                    return best >= 0 && bestDistance <= lineTolerance ? Speed(g, best) : null;
                }
                case 6:
                {
                    // the nearest dot within dotTolerance opens that customer; elsewhere on a stripe, that band's customers
                    if (pixelOf != null)
                    {
                        BiRiskPoint near = null;
                        var nearest = double.MaxValue;
                        foreach (var p in g.ValuePoints)
                        {
                            var d = Distance(pixelOf(p.DaysSinceLast, (double)p.LifetimeValue), mouse);
                            if (d < nearest) { nearest = d; near = p; }
                        }
                        if (near != null && nearest <= dotTolerance) return Customer(near);
                    }
                    var b = BiChartKit.BandAt(Stripes(g), y);
                    return b < 0 || g.ValueAtRisk[b].Customers == 0 ? null : Band(g, b);
                }
                default: return null;
            }
        }

        private static double Distance(PointF a, PointF b) => Math.Sqrt((a.X - b.X) * (a.X - b.X) + (a.Y - b.Y) * (a.Y - b.Y));

        /// <summary>Every part of a graph that can be clicked (for checks): parts with no records are left out.</summary>
        public static IEnumerable<GraphPart> All(BiGraphs g, int graph)
        {
            switch (graph)
            {
                case 1:
                    for (var i = 0; i < g.ReturningVsNew.Count; i++)
                    {
                        if (g.ReturningVsNew[i].Returning > 0) yield return Area(g, i, "returning");
                        if (g.ReturningVsNew[i].New > 0) yield return Area(g, i, "new");
                        if (g.ReturningVsNew[i].Total > 0) yield return Area(g, i, "all");
                    }
                    break;
                case 2:
                {
                    var slices = Slices(g);
                    for (var i = 0; i < slices.Count; i++) yield return Topic(g, slices, i);
                    break;
                }
                case 3: for (var i = 0; i < g.ComplaintTypes.Count; i++) yield return Complaint(g, i); break;
                case 4:
                    for (var i = 0; i < g.RetentionOutcomes.Count; i++)
                        foreach (var status in BiChartKit.OutcomeColumns)
                            if (Count(g.RetentionOutcomes[i], status) > 0) yield return Outcome(g, i, status);
                    break;
                case 5:
                    for (var i = 0; i < g.ResolutionSpeed.Count; i++)
                        if (g.ResolutionSpeed[i].Count > 0 && g.ResolutionSpeed[i].Average != null) yield return Speed(g, i);
                    break;
                case 6:
                    for (var i = 0; i < g.ValueAtRisk.Count; i++)
                        if (g.ValueAtRisk[i].Customers > 0) yield return Band(g, i);
                    break;
            }
        }

        /// <summary>Graph 6's dots as parts (for checks): each opens its customer.</summary>
        public static IEnumerable<GraphPart> Customers(BiGraphs g) => g.ValuePoints.Select(Customer);

        /// <summary>The row under y: the whole row's band counts, so a short bar is as easy to point at as a long one.</summary>
        private static int Row(double y, int count)
        {
            var position = (int)Math.Round(y);
            var i = count - 1 - position;
            return i >= 0 && i < count && Math.Abs(y - position) <= BiChartKit.BarSize / 2 + 0.1 ? i : -1;
        }

        private static int Count(BiOutcomeRow r, string status) => status == "Retained" ? r.Retained : status == "No response" ? r.NoResponse : r.Lost;

        // ---------------- the parts ----------------
        private static GraphPart Area(BiGraphs g, int i, string band)
        {
            var m = g.ReturningVsNew[i];
            var n = band == "new" ? m.New : band == "returning" ? m.Returning : m.Total;
            var context = $"Returning {m.Returning} · New {m.New} · Total {m.Total}";
            if (i > 0)
            {
                var before = g.ReturningVsNew[i - 1];
                context += " · " + Change(m.Total - before.Total, MonthName(before.Month, "MMM"));
            }
            return new GraphPart
            {
                Graph = 1, Key = $"{m.Month}:{band}",
                Label = $"{MonthName(m.Month, "MMMM yyyy")} · {(band == "new" ? "new customers" : band == "returning" ? "returning customers" : "all receipts")}",
                Value = Plural(n, "receipt", "receipts"), CountText = Plural(n, "receipt", "receipts"), Count = n, Context = context,
                Meaning = band == "new" ? "First-time buyers: the customer's first-ever receipt is in this month."
                        : band == "returning" ? "Customers who had bought before, coming back to buy again."
                        : "Every receipt in the month, from new and returning customers."
            };
        }

        private static GraphPart Topic(BiGraphs g, List<Slice> slices, int i)
        {
            var s = slices[i];
            var all = g.InquiryTopics.Sum(x => x.Count);
            var n = (int)s.Value;
            var names = s.IsOther ? g.InquiryTopics.Where(t => s.Members.Contains(t.Id == null ? "none" : t.Id.Value.ToString(En))).Select(t => t.Label).ToList() : null;
            return new GraphPart
            {
                Graph = 2, Key = s.Key, Label = s.IsOther ? $"Other ({string.Join(", ", names)})" : s.Label,
                Value = Plural(n, "inquiry", "inquiries"), CountText = Plural(n, "inquiry", "inquiries"), Count = n,
                Context = $"{Pct(n, all)} of all {all} inquiries in the period",
                Meaning = s.IsOther ? $"The smaller categories grouped together: {string.Join(", ", names)}."
                        : s.Key == "none" ? "Inquiries logged without a product category."
                        : $"Customers asking about {s.Label.ToLowerInvariant()}: prices, stock, trade-ins or service."
            };
        }

        /// <summary>What each complaint type means; another store's own types fall back to a plain line.</summary>
        private static readonly Dictionary<string, string> ComplaintMeaning = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["Delay"] = "Delay: repairs or orders that took longer than promised.",
            ["Product defect"] = "Product defect: an item that arrived faulty or failed early.",
            ["Repair quality"] = "Repair quality: a repair that didn't fix the problem, or came back.",
            ["Staff service"] = "Staff service: how the customer was treated at the counter or on the phone.",
            ["Pricing"] = "Pricing: a price the customer found unfair or unexpected."
        };

        private static GraphPart Complaint(BiGraphs g, int i)
        {
            var r = g.ComplaintTypes[i];
            var all = g.ComplaintTypes.Sum(x => x.Count);
            return new GraphPart
            {
                Graph = 3, Key = (r.Id ?? 0).ToString(En), Label = r.Label,
                Value = Plural(r.Count, "complaint", "complaints"), CountText = Plural(r.Count, "complaint", "complaints"), Count = r.Count,
                Context = $"{Pct(r.Count, all)} of all {all} complaints in the period",
                Meaning = ComplaintMeaning.TryGetValue(r.Label, out var m) ? m : $"Complaints of the type {r.Label} logged in the period."
            };
        }

        private static GraphPart Outcome(BiGraphs g, int i, string status)
        {
            var r = g.RetentionOutcomes[i];
            var n = Count(r, status);
            var key = status == "Retained" ? "retained" : status == "No response" ? "noresponse" : "lost";
            return new GraphPart
            {
                Graph = 4, Key = $"{r.ActionTypeId.ToString(En)}:{key}", Label = $"{r.Label} · {status}",
                Value = Plural(n, "action", "actions"), CountText = Plural(n, "action", "actions"), Count = n,
                Context = $"{Pct(n, r.Total)} of the {r.Total} outcomes recorded for {r.Label.ToLowerInvariant()}",
                Meaning = status == "Retained" ? "The customer came back after this action."
                        : status == "No response" ? "The customer didn't respond to this action."
                        : "The customer was lost even after this action."
            };
        }

        private static GraphPart Speed(BiGraphs g, int i)
        {
            var m = g.ResolutionSpeed[i];
            var avg = m.Average ?? 0m;
            var limit = g.ComplaintTimeLimitDays;
            var context = avg > limit ? $"{(avg - limit).ToString("0.0", En)} days over the {limit}-day limit" : $"Within the {limit}-day limit";
            var before = g.ResolutionSpeed.Take(i).LastOrDefault(x => x.Average != null);
            if (before != null) context += " · " + Change(avg - before.Average.Value, MonthName(before.Month, "MMM"), " days");
            return new GraphPart
            {
                Graph = 5, Key = m.Month, Label = MonthName(m.Month, "MMMM yyyy"),
                Value = $"{avg.ToString("0.0", En)} days on average", CountText = Plural(m.Count, "complaint", "complaints"), Count = m.Count,
                Context = context,
                Meaning = $"How long the {Plural(m.Count, "complaint", "complaints")} logged in {MonthName(m.Month, "MMMM")} took to resolve, on average."
            };
        }

        private static GraphPart Band(BiGraphs g, int i)
        {
            var b = g.ValueAtRisk[i];
            var all = g.ValueAtRisk.Sum(x => x.Value);
            return new GraphPart
            {
                Graph = 6, Key = b.Key, Label = b.Label,
                Value = $"{Peso(b.Value)} at stake", CountText = Plural(b.Customers, "customer", "customers"), Count = b.Customers,
                Context = $"{b.AtRisk} at risk, {b.Lost} lost · {Pct(b.Value, all)} of all the value at risk",
                Meaning = "What these customers have spent with the store; click to list them."
            };
        }

        /// <summary>A scatter dot: the customer, their value and how long they've been away; a click opens their panel.</summary>
        private static GraphPart Customer(BiRiskPoint p) => new GraphPart
        {
            Graph = 6, Key = "c:" + p.CustomerId.ToString(En), CustomerId = p.CustomerId, Label = p.Name,
            Value = $"{Peso(p.LifetimeValue)} lifetime", CountText = "1 customer", Count = 1,
            Context = $"{p.Segment} · {Plural(p.DaysSinceLast, "day", "days")} since last visit",
            Meaning = (p.CycleDays > 0 ? $"Usually visits every {Math.Round(p.CycleDays).ToString("0", En)} days. " : "") + "Click to open."
        };

        // ---------------- wording ----------------
        public static string MonthName(string yyyyMM, string format) =>
            DateTime.ParseExact(yyyyMM + "-01", "yyyy-MM-dd", En).ToString(format, En);

        public static string Plural(int n, string one, string many) => $"{n.ToString("N0", En)} {(n == 1 ? one : many)}";

        public static string Peso(decimal v) => "₱" + v.ToString("N0", En);

        private static string Pct(decimal part, decimal whole) =>
            whole == 0 ? "0%" : Math.Round(100m * part / whole, MidpointRounding.AwayFromZero).ToString("0", En) + "%";

        /// <summary>"▲ 3 vs Nov", "▼ 1.4 days vs May", "same as Nov".</summary>
        private static string Change(decimal diff, string before, string unit = "")
        {
            if (diff == 0) return $"same as {before}";
            var amount = diff == Math.Round(diff) ? Math.Abs(diff).ToString("0", En) : Math.Abs(diff).ToString("0.0", En);
            return $"{(diff > 0 ? "▲" : "▼")} {amount}{unit} vs {before}";
        }
    }
}
