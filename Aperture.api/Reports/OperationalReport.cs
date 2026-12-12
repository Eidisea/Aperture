using System.Globalization;
using System.Security.Cryptography;
using Aperture.Domain.Entities;
using Aperture.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using MigraDoc.DocumentObjectModel;
using MigraDoc.DocumentObjectModel.Tables;
using MigraDoc.Rendering;
using Aperture.Infrastructure.Time;

namespace Aperture.Api.Reports
{
    /// <summary>
    /// L1-R6 operational report: store, date range, interactions by type and status, open
    /// complaints, and purchases with totals. Locked: PermitModifyDocument = false with an
    /// owner password, so the reader shows "Changing the document: Not allowed".
    /// Plain tables only (cut list). No prices from a price list: amounts are what was paid.
    /// </summary>
    public static class OperationalReport
    {
        internal static readonly CultureInfo Ph = CultureInfo.GetCultureInfo("en-PH");
        internal static readonly Color Amber = Color.FromRgb(0xE8, 0xA3, 0x3D);
        internal static readonly Color Espresso = Color.FromRgb(0x1A, 0x14, 0x10);
        internal static readonly Color Card = Color.FromRgb(0xE8, 0xE8, 0xE7);

        static OperationalReport()
        {
            // PDFsharp 6 (Core build): fonts come from the Windows font folder.
            WindowsFontResolver.EnsureInstalled();
        }

        public static async Task<byte[]> BuildAsync(TenantCrmDbContext db, string storeName, DateTime from, DateTime to,
            string generatedBy, string? ownerPassword, int? branchId = null, string? branchName = null)
        {
            var endExclusive = to.AddDays(1);
            var branchLabel = string.IsNullOrWhiteSpace(branchName) ? "All branches" : branchName;

            var inquiries = await db.Inquiries.AsNoTracking()
                .Where(x => (branchId == null || x.BranchId == branchId.Value) && x.CreatedAt >= from && x.CreatedAt < endExclusive)
                .GroupBy(x => x.Status).Select(g => new { g.Key, Count = g.Count() }).ToListAsync();
            var inquiriesByChannel = await db.Inquiries.AsNoTracking()
                .Where(x => (branchId == null || x.BranchId == branchId.Value) && x.CreatedAt >= from && x.CreatedAt < endExclusive)
                .GroupBy(x => x.Channel).Select(g => new { g.Key, Count = g.Count() }).ToListAsync();
            var complaints = await db.Complaints.AsNoTracking()
                .Where(x => (branchId == null || x.BranchId == branchId.Value) && x.CreatedAt >= from && x.CreatedAt < endExclusive)
                .GroupBy(x => x.Status).Select(g => new { g.Key, Count = g.Count() }).ToListAsync();
            var feedback = await db.Feedback.AsNoTracking()
                .Where(x => (branchId == null || x.BranchId == branchId.Value) && x.CreatedAt >= from && x.CreatedAt < endExclusive)
                .Select(x => (int)x.Rating).ToListAsync();
            var openComplaints = await db.Complaints.AsNoTracking()
                .Where(x => (branchId == null || x.BranchId == branchId.Value) && x.Status != ComplaintStatus.Resolved)
                .OrderByDescending(x => x.Priority == ComplaintPriority.High).ThenBy(x => x.CreatedAt)
                .Select(x => new { x.ComplaintId, Customer = x.Customer!.CustomerName, Type = x.ComplaintType!.Name,
                    x.Priority, x.Status, x.CreatedAt, x.Details })
                .ToListAsync();
            // the sales list as GET /sales reads it: one row per receipt (Lab 2 plan, Phase 9 item 3)
            var sales = await Aperture.Infrastructure.Repositories.SharedQueryHelpers.SaleRows(db, from, to, branchId: branchId)
                .OrderBy(r => r.PurchaseDate).ThenBy(r => r.PurchaseId).ToListAsync();

            // ---------- Document ----------
            var doc = new Document();
            doc.Info.Title = $"{storeName} operational report";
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
            footer.AddText($"Aperture CRM · {storeName} · generated {StoreClock.Now:yyyy-MM-dd HH:mm} by {generatedBy} · page ");
            footer.AddPageField();
            footer.AddText(" of ");
            footer.AddNumPagesField();

            var title = section.AddParagraph(storeName);
            title.Format.Font.Size = 18;
            title.Format.Font.Bold = true;
            title.Format.Font.Color = Espresso;
            var sub = section.AddParagraph($"Operational report  ·  {branchLabel}  ·  {from:MMMM d, yyyy} to {to:MMMM d, yyyy}");
            sub.Format.Font.Size = 11;
            sub.Format.SpaceAfter = Unit.FromPoint(12);
            sub.Format.Borders.Bottom.Color = Amber;
            sub.Format.Borders.Bottom.Width = 2;

            // ---------- 1. Interactions by type and status ----------
            Heading(section, "1. Interactions by type and status");
            var t1 = NewTable(section, ("Type", 4.5), ("Status", 5.5), ("Count", 2.5));
            foreach (var s in InquiryStatus.All)
                Row(t1, "Inquiry", s, (inquiries.FirstOrDefault(x => x.Key == s)?.Count ?? 0).ToString());
            foreach (var s in ComplaintStatus.All)
                Row(t1, "Complaint", s, (complaints.FirstOrDefault(x => x.Key == s)?.Count ?? 0).ToString());
            Row(t1, "Feedback", feedback.Count == 0 ? "No ratings" : $"Average rating {feedback.Average():0.0} / 5",
                feedback.Count.ToString());
            TotalRow(t1, "Total interactions", "",
                (inquiries.Sum(x => x.Count) + complaints.Sum(x => x.Count) + feedback.Count).ToString());

            Heading(section, "Inquiries by channel");
            var t1c = NewTable(section, ("Channel", 6.0), ("Inquiries", 3.0));
            t1c.Columns[1].Format.Alignment = ParagraphAlignment.Right;
            foreach (var ch in InquiryChannels.All)
                Row(t1c, ch, (inquiriesByChannel.FirstOrDefault(x => x.Key == ch)?.Count ?? 0).ToString());
            TotalRow(t1c, "Total inquiries", inquiriesByChannel.Sum(x => x.Count).ToString());

            // ---------- 2. Open complaints ----------
            Heading(section, $"2. Open complaints ({openComplaints.Count}, as of today)");
            if (openComplaints.Count == 0)
                section.AddParagraph("There are no open complaints.");
            else
            {
                var t2 = NewTable(section, ("#", 1.0), ("Logged", 2.2), ("Customer", 3.6), ("Type", 3.0),
                    ("Priority", 1.8), ("Status", 2.2), ("Details", 3.6));
                foreach (var c in openComplaints)
                    Row(t2, c.ComplaintId.ToString(), c.CreatedAt.ToString("yyyy-MM-dd"), c.Customer, c.Type,
                        c.Priority, c.Status, Shorten(c.Details, 70));
            }

            // ---------- 3. Sales, one row per receipt ----------
            var live = sales.Where(s => !s.Voided).ToList();
            Heading(section, $"3. Sales ({sales.Count} receipts: {live.Count} recorded, {sales.Count - live.Count} voided)");
            if (sales.Count == 0)
                section.AddParagraph("No sales in this period.");
            else
            {
                var t3 = NewTable(section, ("Date", 2.0), ("OR number", 2.4), ("Customer", 3.2), ("Items", 4.2),
                    ("Payment", 2.0), ("Total (PHP)", 2.4), ("Status", 1.8));
                t3.Columns[5].Format.Alignment = ParagraphAlignment.Right;
                foreach (var s in sales)
                {
                    var r = Row(t3, s.PurchaseDate.ToString("yyyy-MM-dd"), s.ReceiptNo, s.CustomerName, s.Items, s.PaymentMethod,
                        s.Total.ToString("N2", Ph), s.Status);
                    if (s.Voided) r.Format.Font.Color = Color.FromRgb(0xB4, 0x23, 0x18);
                }
                TotalRow(t3, "", "", "", "Total of recorded sales", "", live.Sum(s => s.RecordedTotal).ToString("N2", Ph), "");

                Heading(section, "Totals by payment method");
                var t4 = NewTable(section, ("Payment method", 5.0), ("Sales", 3.0), ("Amount (PHP)", 4.0));
                t4.Columns[2].Format.Alignment = ParagraphAlignment.Right;
                foreach (var g in live.GroupBy(s => s.PaymentMethod).OrderBy(g => g.Key))
                    Row(t4, g.Key, g.Count().ToString(), g.Sum(s => s.RecordedTotal).ToString("N2", Ph));
                TotalRow(t4, "Total", live.Count.ToString(), live.Sum(s => s.RecordedTotal).ToString("N2", Ph));
            }

            return Lock(doc, ownerPassword);
        }

        /// <summary>
        /// Renders and locks a report (L1-R6; the BI report uses the same lock): an owner password and modification off, so
        /// the reader shows "Changing the document: Not allowed". Printing and copying text stay allowed.
        /// </summary>
        internal static byte[] Lock(Document doc, string? ownerPassword)
        {
            var renderer = new PdfDocumentRenderer { Document = doc };
            renderer.RenderDocument();
            var pdf = renderer.PdfDocument;

            var security = pdf.SecuritySettings;
            security.OwnerPassword = string.IsNullOrWhiteSpace(ownerPassword)
                ? Convert.ToBase64String(RandomNumberGenerator.GetBytes(24))
                : ownerPassword;
            security.PermitModifyDocument = false;     // "Changing the document: Not allowed"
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

        // ---------- small table helpers (DRY) ----------
        internal static void Heading(Section section, string text)
        {
            var p = section.AddParagraph(text);
            p.Format.Font.Size = 12;
            p.Format.Font.Bold = true;
            p.Format.SpaceBefore = Unit.FromPoint(14);
            p.Format.SpaceAfter = Unit.FromPoint(6);
        }

        internal static Table NewTable(Section section, params (string Header, double WidthCm)[] columns)
        {
            var table = section.AddTable();
            table.Borders.Color = Color.FromRgb(0xD1, 0xD0, 0xCF);
            table.Borders.Width = 0.5;
            table.LeftPadding = table.RightPadding = Unit.FromPoint(4);
            table.TopPadding = table.BottomPadding = Unit.FromPoint(2);
            foreach (var c in columns) table.AddColumn(Unit.FromCentimeter(c.WidthCm));
            var header = table.AddRow();
            header.HeadingFormat = true;
            header.Shading.Color = Card;
            header.Format.Font.Bold = true;
            for (var i = 0; i < columns.Length; i++) header.Cells[i].AddParagraph(columns[i].Header);
            return table;
        }

        internal static Row Row(Table table, params string[] cells)
        {
            var row = table.AddRow();
            for (var i = 0; i < cells.Length; i++) row.Cells[i].AddParagraph(cells[i] ?? "");
            return row;
        }

        internal static void TotalRow(Table table, params string[] cells)
        {
            var row = Row(table, cells);
            row.Format.Font.Bold = true;
            row.Shading.Color = Color.FromRgb(0xFD, 0xF6, 0xEC);
        }

        internal static string Shorten(string text, int max) =>
            string.IsNullOrEmpty(text) || text.Length <= max ? text : text.Substring(0, max - 1) + "…";
    }
}
