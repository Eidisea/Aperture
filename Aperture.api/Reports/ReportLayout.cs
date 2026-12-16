using System.Globalization;
using System.Security.Cryptography;
using MigraDoc.DocumentObjectModel;
using MigraDoc.DocumentObjectModel.Tables;
using MigraDoc.Rendering;

namespace Aperture.Api.Reports
{
    /// <summary>
    /// B3 shared business-report PDF layout for BiReport and OperationalReport: U1 Graphite &amp; Sage palette,
    /// cover page with contents, running header/footer on content pages, executive summary KPI scorecard,
    /// numbered figure headers, tables with totals, and PDF modification lock (L1-R6 / L2-R3).
    /// </summary>
    internal static class ReportLayout
    {
        public static readonly CultureInfo Ph = CultureInfo.GetCultureInfo("en-PH");
        public static readonly CultureInfo En = CultureInfo.InvariantCulture;

        // U1 Graphite & Sage brand tokens (matching Aperture\Themes\Palette.cs)
        public static readonly Color Graphite = Color.FromRgb(0x1F, 0x1F, 0x1F);
        public static readonly Color BodyText = Color.FromRgb(0x33, 0x33, 0x33);
        public static readonly Color Muted = Color.FromRgb(0x6B, 0x6B, 0x6B);
        public static readonly Color Amber = Color.FromRgb(0xE8, 0xA3, 0x3D);
        public static readonly Color AmberDark = Color.FromRgb(0x8A, 0x5A, 0x12);
        public static readonly Color Mist = Color.FromRgb(0xF4, 0xF4, 0xF4);
        public static readonly Color Sage = Color.FromRgb(0xF6, 0xF7, 0xED);
        public static readonly Color SageLine = Color.FromRgb(0xE6, 0xE8, 0xD6);
        public static readonly Color Line = Color.FromRgb(0xE6, 0xE6, 0xE6);
        public static readonly Color Danger = Color.FromRgb(0xB4, 0x23, 0x18);

        static ReportLayout()
        {
            WindowsFontResolver.EnsureInstalled();
        }

        public static (Document Doc, Section Section) CreateDocument(
            string docTitle, string storeName, string reportKind, string branchLabel,
            string periodLabel, DateTime generatedAt, string generatedBy)
        {
            var doc = new Document();
            doc.Info.Title = docTitle;
            doc.Info.Author = "Aperture CRM";

            var normal = doc.Styles[StyleNames.Normal]!;
            normal.Font.Name = "Segoe UI";
            normal.Font.Size = 9;
            normal.Font.Color = BodyText;

            var section = doc.AddSection();
            section.PageSetup.PageFormat = PageFormat.A4;
            section.PageSetup.LeftMargin = section.PageSetup.RightMargin = Unit.FromCentimeter(1.8);
            section.PageSetup.TopMargin = Unit.FromCentimeter(2.0);
            section.PageSetup.BottomMargin = Unit.FromCentimeter(1.8);
            section.PageSetup.HeaderDistance = Unit.FromCentimeter(0.9);
            section.PageSetup.FooterDistance = Unit.FromCentimeter(0.9);
            section.PageSetup.DifferentFirstPageHeaderFooter = true;

            var header = section.Headers.Primary.AddParagraph();
            header.Format.Font.Size = 7.5;
            header.Format.Font.Color = Muted;
            header.Format.Borders.Bottom.Color = Line;
            header.Format.Borders.Bottom.Width = 0.5;
            header.Format.SpaceAfter = Unit.FromPoint(4);
            header.AddText($"{storeName}  ·  {reportKind}  ·  {branchLabel}  ·  {periodLabel}");

            var footer = section.Footers.Primary.AddParagraph();
            footer.Format.Font.Size = 7.5;
            footer.Format.Font.Color = Muted;
            footer.Format.Borders.Top.Color = Line;
            footer.Format.Borders.Top.Width = 0.5;
            footer.Format.SpaceBefore = Unit.FromPoint(4);
            footer.AddText($"Aperture CRM  ·  {storeName}  ·  {reportKind}  ·  generated {generatedAt:yyyy-MM-dd HH:mm} by {generatedBy}  ·  Page ");
            footer.AddPageField();
            footer.AddText(" of ");
            footer.AddNumPagesField();

            return (doc, section);
        }

        public static void AddCover(
            Section section, string kickerText, string storeName, string branchLabel,
            string periodLabel, IReadOnlyList<string> metaLines, IReadOnlyList<string> contents)
        {
            var spacer = section.AddParagraph();
            spacer.Format.SpaceBefore = Unit.FromCentimeter(4.2);

            var kicker = section.AddParagraph(kickerText);
            kicker.Format.Font.Size = 9.5;
            kicker.Format.Font.Bold = true;
            kicker.Format.Font.Color = AmberDark;
            kicker.Format.SpaceAfter = Unit.FromPoint(4);

            var title = section.AddParagraph(storeName);
            title.Format.Font.Size = 26;
            title.Format.Font.Bold = true;
            title.Format.Font.Color = Graphite;
            title.Format.SpaceAfter = Unit.FromPoint(6);

            var period = section.AddParagraph($"{branchLabel}  ·  {periodLabel}");
            period.Format.Font.Size = 13;
            period.Format.Font.Color = BodyText;
            period.Format.SpaceAfter = Unit.FromPoint(16);
            period.Format.Borders.Bottom.Color = Amber;
            period.Format.Borders.Bottom.Width = 2;

            foreach (var m in metaLines)
            {
                var p = section.AddParagraph(m);
                p.Format.Font.Size = 9.5;
                p.Format.Font.Color = Muted;
                p.Format.SpaceAfter = Unit.FromPoint(3);
            }

            var box = section.AddTable();
            box.Borders.Color = SageLine;
            box.Borders.Width = 0.75;
            box.Shading.Color = Sage;
            box.LeftPadding = box.RightPadding = Unit.FromPoint(12);
            box.TopPadding = box.BottomPadding = Unit.FromPoint(10);
            box.AddColumn(Unit.FromCentimeter(17.4));

            var cell = box.AddRow().Cells[0];
            var ch = cell.AddParagraph("CONTENTS");
            ch.Format.Font.Size = 8;
            ch.Format.Font.Bold = true;
            ch.Format.Font.Color = Muted;
            ch.Format.SpaceAfter = Unit.FromPoint(6);

            foreach (var item in contents)
            {
                var ci = cell.AddParagraph(item);
                ci.Format.Font.Size = 9.5;
                ci.Format.Font.Color = Graphite;
                ci.Format.SpaceAfter = Unit.FromPoint(3);
            }

            // Add vertical spacing before the Contents box via a thin spacer paragraph above it
            section.Elements.InsertObject(section.Elements.IndexOf(box), MakeSpacer(Unit.FromPoint(18)));
        }

        public static void AddScorecard(Section section, params (string Label, string Value, string Detail)[] tiles)
        {
            if (tiles.Length == 0) return;
            var widthCm = 17.4 / tiles.Length;
            var table = section.AddTable();
            table.Borders.Color = SageLine;
            table.Borders.Width = 0.75;
            table.Shading.Color = Sage;
            table.LeftPadding = table.RightPadding = Unit.FromPoint(8);
            table.TopPadding = table.BottomPadding = Unit.FromPoint(7);
            foreach (var _ in tiles) table.AddColumn(Unit.FromCentimeter(widthCm));

            var row = table.AddRow();
            for (var i = 0; i < tiles.Length; i++)
            {
                var cell = row.Cells[i];
                var lbl = cell.AddParagraph(tiles[i].Label);
                lbl.Format.Font.Size = 7.5;
                lbl.Format.Font.Color = Muted;
                lbl.Format.SpaceAfter = Unit.FromPoint(2);

                var val = cell.AddParagraph(tiles[i].Value);
                val.Format.Font.Size = 14;
                val.Format.Font.Bold = true;
                val.Format.Font.Color = Graphite;
                val.Format.SpaceAfter = Unit.FromPoint(2);

                if (!string.IsNullOrWhiteSpace(tiles[i].Detail))
                {
                    var det = cell.AddParagraph(tiles[i].Detail);
                    det.Format.Font.Size = 7.5;
                    det.Format.Font.Color = Muted;
                }
            }
            section.AddParagraph().Format.SpaceAfter = Unit.FromPoint(6);
        }

        public static void Heading(Section section, string text)
        {
            var p = section.AddParagraph(text);
            p.Format.Font.Size = 12.5;
            p.Format.Font.Bold = true;
            p.Format.Font.Color = Graphite;
            p.Format.SpaceBefore = Unit.FromPoint(14);
            p.Format.SpaceAfter = Unit.FromPoint(6);
            p.Format.Borders.Bottom.Color = Line;
            p.Format.Borders.Bottom.Width = 0.5;
            p.Format.KeepWithNext = true;
        }

        public static void SubHeading(Section section, string text)
        {
            var p = section.AddParagraph(text);
            p.Format.Font.Size = 10.5;
            p.Format.Font.Bold = true;
            p.Format.Font.Color = Graphite;
            p.Format.SpaceBefore = Unit.FromPoint(10);
            p.Format.SpaceAfter = Unit.FromPoint(4);
            p.Format.KeepWithNext = true;
        }

        public static void MutedLine(Section section, string text)
        {
            var p = section.AddParagraph(text);
            p.Format.Font.Size = 8.5;
            p.Format.Font.Color = Muted;
            p.Format.SpaceAfter = Unit.FromPoint(5);
        }

        public static void FigureHeader(Section section, int number, string title, string chartTypeLabel, string description)
        {
            var t = section.AddParagraph();
            t.Format.Font.Size = 11.5;
            t.Format.Font.Bold = true;
            t.Format.Font.Color = Graphite;
            t.Format.KeepWithNext = true;
            t.AddText($"Figure {number}. {title}");

            var type = t.AddFormattedText("   " + chartTypeLabel);
            type.Bold = false;
            type.Size = 8.5;
            type.Color = Muted;

            var n = section.AddParagraph(description);
            n.Format.Font.Size = 8.5;
            n.Format.Font.Color = Muted;
            n.Format.SpaceAfter = Unit.FromPoint(5);
            n.Format.KeepWithNext = true;
        }

        public static Table NewTable(Section section, params (string Header, double WidthCm)[] columns)
        {
            var table = section.AddTable();
            table.Borders.Color = Line;
            table.Borders.Width = 0.5;
            table.LeftPadding = table.RightPadding = Unit.FromPoint(5);
            table.TopPadding = table.BottomPadding = Unit.FromPoint(3);
            foreach (var c in columns) table.AddColumn(Unit.FromCentimeter(c.WidthCm));

            var header = table.AddRow();
            header.HeadingFormat = true;
            header.Shading.Color = Mist;
            header.Format.Font.Bold = true;
            header.Format.Font.Color = Graphite;
            header.Format.Font.Size = 8.5;
            for (var i = 0; i < columns.Length; i++) header.Cells[i].AddParagraph(columns[i].Header);
            return table;
        }

        public static Row Row(Table table, params string[] cells)
        {
            var row = table.AddRow();
            for (var i = 0; i < cells.Length; i++) row.Cells[i].AddParagraph(cells[i] ?? "");
            return row;
        }

        public static Row TotalRow(Table table, params string[] cells)
        {
            var row = Row(table, cells);
            row.Format.Font.Bold = true;
            row.Format.Font.Color = Graphite;
            row.Shading.Color = Sage;
            row.Borders.Top.Color = SageLine;
            row.Borders.Top.Width = 0.75;
            return row;
        }

        /// <summary>
        /// Final round P7 (notes 4 and 7): "Data sources and definitions", built from BiMetricCatalog, the same entries the
        /// dashboard serves, so the screen and the PDF cannot disagree. Pass the run's evidence to add counted and left-out rows.
        /// </summary>
        public static void DataSourcesAppendix(Section section, string heading, string intro, IEnumerable<MetricDefinition> defs,
            Func<string, MetricEvidence?>? evidence = null)
        {
            section.AddPageBreak();
            Heading(section, heading);
            MutedLine(section, intro);
            foreach (var d in defs)
            {
                SubHeading(section, $"{d.Name} ({d.Kind})");
                var t = NewTable(section, ("Item", 3.4), ("Detail", 14.0));
                Row(t, "Question", d.Question);
                Row(t, "Why this measure", d.WhyChosen);
                Row(t, "Decision it supports", $"{d.Decision} {d.Reading}");
                Row(t, "Formula", d.Formula);
                Row(t, "Source tables", string.Join("; ", d.Sources));
                Row(t, "Filters", string.Join(" ", d.Filters));
                Row(t, "Grain", d.MinSample > 0 ? $"{d.Grain}. Minimum sample: {d.MinSample}." : $"{d.Grain}.");
                Row(t, "Method source", d.Method);
                if (evidence?.Invoke(d.Key) is MetricEvidence e)
                {
                    var left = e.Excluded.Count == 0 ? "none" : string.Join("; ", e.Excluded.Select(x => $"{x.Reason}: {x.Count:N0}"));
                    Row(t, "In this report", $"Counted: {(e.Counted?.ToString("N0") ?? "—")}. Left out: {left}. "
                        + (e.SampleNote ?? "") + $" Data read {e.ReadAt:MMMM d, yyyy h:mm tt}.");
                }
            }
        }

        public static string Shorten(string text, int max) =>
            string.IsNullOrEmpty(text) || text.Length <= max ? text : text.Substring(0, max - 1) + "…";

        /// <summary>
        /// Renders and locks a report (L1-R6 / L2-R3): owner password + PermitModifyDocument = false so PDF viewers
        /// report "Changing the document: Not allowed", while printing and text extraction stay enabled.
        /// </summary>
        public static byte[] Lock(Document doc, string? ownerPassword)
        {
            var renderer = new PdfDocumentRenderer { Document = doc };
            renderer.RenderDocument();
            var pdf = renderer.PdfDocument;

            var security = pdf.SecuritySettings;
            security.OwnerPassword = string.IsNullOrWhiteSpace(ownerPassword)
                ? Convert.ToBase64String(RandomNumberGenerator.GetBytes(24))
                : ownerPassword;
            security.PermitModifyDocument = false;
            security.PermitAnnotations = false;
            security.PermitAssembleDocument = false;
            security.PermitFormsFill = false;
            security.PermitExtractContent = true;
            security.PermitPrint = true;
            security.PermitFullQualityPrint = true;

            using var ms = new MemoryStream();
            pdf.Save(ms, false);
            return ms.ToArray();
        }

        private static Paragraph MakeSpacer(Unit height)
        {
            var p = new Paragraph();
            p.Format.SpaceBefore = height;
            p.Format.Font.Size = 1;
            return p;
        }
    }
}
