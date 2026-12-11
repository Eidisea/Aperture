using System.Globalization;
using Aperture.api.Endpoints.Tenant;
using Aperture.domain.entities;
using Aperture.infrastructure.data;
using Microsoft.EntityFrameworkCore;
using MigraDoc.DocumentObjectModel;
using MigraDoc.DocumentObjectModel.Tables;
using static Aperture.api.Reports.OperationalReport;
using Aperture.infrastructure.services;

namespace Aperture.api.Reports
{
    /// <summary>
    /// UC-05, Lab 2 part (Phase 14): the locked BI report. In order: a cover; the 7 KPIs with the previous period alongside;
    /// the 6 graphs, two per page, each titled with its question and chart type, what it shows, its insight and suggestions (Revisions
    /// R5: drawn with ScottPlot as PNGs, from the same code as the dashboard); the at-risk customers sorted by lifetime value; and the
    /// retention actions in the period. Every number comes from BiService, the same as the dashboard.
    /// </summary>
    public static class BiReport
    {
        private static readonly CultureInfo En = CultureInfo.InvariantCulture;
        private static readonly Color Muted = Color.FromRgb(0x6B, 0x65, 0x60);

        public sealed record AtRiskRow(string Customer, string Segment, decimal LifetimeValue, string? Reasons);
        public sealed record ActionRow(DateTime CreatedAt, string Customer, string Action, string BasedOn, string Justification,
            string AssignedTo, string Status, string? OutcomeNotes, DateTime? OutcomeAt);

        /// <summary>At risk and Lost today, highest lifetime value first (store-wide LTV; filtered by home branch when branchId is set).</summary>
        public static Task<List<AtRiskRow>> AtRiskAsync(TenantCrmDbContext db, int? branchId = null) =>
            (from r in db.CustomerRisk.AsNoTracking()
             join c in db.Customers.AsNoTracking() on r.CustomerId equals c.CustomerId
             where (branchId == null || c.BranchId == branchId.Value)
                && (r.Segment == RiskSegments.AtRisk || r.Segment == RiskSegments.Lost)
             orderby r.LifetimeValue descending, c.CustomerName
             select new AtRiskRow(c.CustomerName, r.Segment, r.LifetimeValue, r.Reasons)).ToListAsync();

        /// <summary>Retention actions in the period: logged in it, or given their outcome in it.</summary>
        public static IQueryable<RetentionAction> ActionsIn(TenantCrmDbContext db, DateTime start, DateTime end, int? branchId = null)
        {
            var until = end.AddDays(1);
            return db.RetentionActions.AsNoTracking()
                .Where(a => (branchId == null || a.BranchId == branchId.Value)
                    && ((a.CreatedAt >= start && a.CreatedAt < until) || (a.OutcomeAt >= start && a.OutcomeAt < until)));
        }

        /// <param name="bi">The period's summary from BiService (the dashboard's numbers).</param>
        public static async Task<byte[]> BuildAsync(TenantCrmDbContext db, BiSummary bi, string store, DateTime start, DateTime end,
            string generatedBy, string? ownerPassword, int? branchId = null, string? branchName = null)
        {
            var branchLabel = string.IsNullOrWhiteSpace(branchName) ? "All branches" : branchName;
            var atRisk = await AtRiskAsync(db, branchId);
            var actions = await ActionsIn(db, start, end, branchId).OrderBy(a => a.CreatedAt)
                .Select(a => new ActionRow(a.CreatedAt, a.Customer!.CustomerName, a.ActionType!.Name, a.InsightSource, a.Justification,
                    a.AssignedToName, a.Status, a.OutcomeNotes, a.OutcomeAt))
                .ToListAsync();
            var now = StoreClock.Now;

            var doc = new Document();
            doc.Info.Title = $"{store} BI report";
            doc.Info.Author = "Aperture CRM";
            var normal = doc.Styles[StyleNames.Normal]!;
            normal.Font.Name = "Segoe UI";
            normal.Font.Size = 9;

            var section = doc.AddSection();
            section.PageSetup.PageFormat = PageFormat.A4;
            section.PageSetup.LeftMargin = section.PageSetup.RightMargin = Unit.FromCentimeter(1.8);
            section.PageSetup.TopMargin = Unit.FromCentimeter(1.6);
            var footer = section.Footers.Primary.AddParagraph();
            footer.Format.Font.Size = 7;
            footer.AddText($"Aperture CRM · {store} · BI report · generated {now:yyyy-MM-dd HH:mm} by {generatedBy} · page ");
            footer.AddPageField();
            footer.AddText(" of ");
            footer.AddNumPagesField();

            // ---------- Cover ----------
            var space = section.AddParagraph();
            space.Format.SpaceBefore = Unit.FromCentimeter(6);
            var kicker = section.AddParagraph("BUSINESS INTELLIGENCE REPORT");
            kicker.Format.Font.Size = 10;
            kicker.Format.Font.Bold = true;
            kicker.Format.Font.Color = Amber;
            var title = section.AddParagraph(store);
            title.Format.Font.Size = 28;
            title.Format.Font.Bold = true;
            title.Format.Font.Color = Espresso;
            title.Format.SpaceAfter = Unit.FromPoint(6);
            var period = section.AddParagraph($"{branchLabel}  ·  {bi.From:MMMM d, yyyy} to {bi.To:MMMM d, yyyy}");
            period.Format.Font.Size = 14;
            period.Format.SpaceAfter = Unit.FromPoint(18);
            period.Format.Borders.Bottom.Color = Amber;
            period.Format.Borders.Bottom.Width = 2;
            Line(section, $"Compared with the previous period: {bi.PreviousFrom:MMMM d, yyyy} to {bi.PreviousTo:MMMM d, yyyy}");
            Line(section, $"Generated by {generatedBy} on {now.ToString("MMMM d, yyyy 'at' h:mm tt", En)}");
            Line(section, "Contents: Key performance indicators · Graphs · At-risk customers · Retention actions");

            // ---------- 1. KPIs ----------
            section.AddPageBreak();
            Heading(section, "1. Key performance indicators");
            Line(section, "Each value is for the period; the previous period has the same number of days. \"Today\" values are a snapshot of now.");
            var t1 = NewTable(section, ("KPI", 3.6), ("This period", 2.4), ("Counts", 2.2), ("Previous period", 2.4), ("Counts", 2.2), ("How it is counted", 4.6));
            foreach (var k in bi.Kpis)
                Row(t1, k.Name, Format(k.Value, k.Unit) + (k.AsOfToday ? " (today)" : ""), Counts(k.Numerator, k.Denominator, k.Unit),
                    k.AsOfToday ? "—" : !k.ChangeShown && k.PreviousBase != null ? $"n = {k.PreviousBase}" : Format(k.Previous, k.Unit),
                    k.AsOfToday ? "" : Counts(k.PreviousNumerator, k.PreviousDenominator, k.Unit),
                    k.Definition);

            // ---------- 2. Graphs, two per page (Revisions R5: six chart types, drawn with ScottPlot as on the dashboard) ----------
            var g = bi.Graphs;
            for (var i = 0; i < 6; i += 2)
            {
                section.AddPageBreak();
                if (i == 0) Heading(section, "2. Graphs");
                DrawGraph(section, g, i);
                section.AddParagraph().Format.SpaceBefore = Unit.FromPoint(6);
                DrawGraph(section, g, i + 1);
            }

            // ---------- 3. At-risk customers ----------
            section.AddPageBreak();
            var nRisk = atRisk.Count(r => r.Segment == RiskSegments.AtRisk);
            Heading(section, $"3. At-risk customers ({nRisk} at risk, {atRisk.Count - nRisk} lost, as of today)");
            Line(section, "Sorted by lifetime value, highest first. The reasons are the rules each customer meets today.");
            if (atRisk.Count == 0)
                section.AddParagraph("No customer is at risk or lost today.");
            else
            {
                var t3 = NewTable(section, ("Customer", 3.6), ("Segment", 1.8), ("Lifetime value (PHP)", 2.8), ("Reasons", 9.2));
                t3.Columns[2].Format.Alignment = ParagraphAlignment.Right;
                foreach (var r in atRisk)
                    Row(t3, r.Customer, r.Segment, r.LifetimeValue.ToString("N2", Ph), r.Reasons ?? "");
            }

            // ---------- 4. Retention actions in the period ----------
            Heading(section, $"4. Retention actions in the period ({actions.Count})");
            Line(section, "Actions logged in the period, or given their outcome in it. The reason is the justification written when the action was logged.");
            if (actions.Count == 0)
                section.AddParagraph("No retention actions in this period.");
            else
            {
                var t4 = NewTable(section, ("Date", 2.1), ("Customer", 2.4), ("Action", 2.3), ("Based on", 2.1), ("Reason", 4.3),
                    ("Assigned to", 2.0), ("Outcome", 2.2));
                foreach (var a in actions)
                {
                    var row = Row(t4, a.CreatedAt.ToString("yyyy-MM-dd"), a.Customer, a.Action, a.BasedOn, a.Justification, a.AssignedTo, a.Status);
                    if (a.OutcomeAt != null) row.Cells[6].AddParagraph(a.OutcomeAt.Value.ToString("yyyy-MM-dd")).Format.Font.Color = Muted;
                    if (!string.IsNullOrWhiteSpace(a.OutcomeNotes))
                    {
                        var notes = row.Cells[6].AddParagraph(Shorten(a.OutcomeNotes!, 90));
                        notes.Format.Font.Size = 7.5;
                        notes.Format.Font.Color = Muted;
                    }
                }
            }

            return Lock(doc, ownerPassword);
        }

        /// <summary>
        /// One graph: its question with the chart type, what it shows and how to read it, the chart (a PNG drawn by BiCharts with the
        /// same code as the dashboard), then the insight and suggestions.
        /// </summary>
        private static void DrawGraph(Section section, BiGraphs g, int i)
        {
            var note = g.Notes[i];
            var t = section.AddParagraph();
            t.Format.Font.Size = 12;
            t.Format.Font.Bold = true;
            t.Format.Font.Color = Espresso;
            t.Format.KeepWithNext = true;
            t.AddText($"Graph {i + 1}. {note.Title}");
            var type = t.AddFormattedText("   " + Aperture.Charts.BiChartKit.TypeLabel(note.ChartType));
            type.Bold = false;
            type.Size = 8.5;
            type.Color = Muted;
            var n = section.AddParagraph(note.Description + " " + note.HowToRead);
            n.Format.Font.Color = Muted;
            n.Format.SpaceAfter = Unit.FromPoint(6);
            n.Format.KeepWithNext = true;
            var image = section.AddImage("base64:" + Convert.ToBase64String(BiCharts.GraphPng(g, i + 1)));
            image.Width = Unit.FromCentimeter(17);
            image.LockAspectRatio = true;
            Insight(section, note);
        }

        /// <summary>Under each graph: the insight and the suggestions (Revisions R3), as the dashboard shows them.</summary>
        private static void Insight(Section section, GraphNote note)
        {
            var p = section.AddParagraph();
            p.Format.SpaceBefore = Unit.FromPoint(4);
            p.Format.KeepWithNext = true;
            var lead = p.AddFormattedText("Insight: ");
            lead.Bold = true;
            lead.Color = Espresso;
            p.AddText(note.Insight);
            foreach (var tip in note.Suggestions)
            {
                var t = section.AddParagraph("• " + tip);
                t.Format.LeftIndent = Unit.FromCentimeter(0.4);
                t.Format.Font.Color = Muted;
            }
        }

        // ---------- small helpers ----------
        private static void Line(Section section, string text)
        {
            var p = section.AddParagraph(text);
            p.Format.Font.Color = Muted;
            p.Format.SpaceAfter = Unit.FromPoint(4);
        }

        private static string Format(decimal? v, string unit) => v == null ? "—" : unit switch
        {
            "percent" => v.Value.ToString("0.#", En) + "%",
            "rating" => v.Value.ToString("0.0", En) + " / 5",
            _ => v.Value.ToString("N0", En),
        };

        private static string Counts(int? n, int? d, string unit) => n == null || d == null ? "" : unit switch
        {
            "rating" => $"{n} ÷ {d} ratings",
            _ => $"{n} ÷ {d}",
        };
    }
}
