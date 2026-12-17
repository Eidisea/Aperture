using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Aperture_CRM.Services;
using Aperture_CRM.Models.AdminClient.StoreAdministration;
using Aperture_CRM.Models.Manager.ReportsAndAnalytics;
using Aperture_CRM.Models.Shared.Auth;
using Aperture_CRM.Models.Shared.Common;
using Aperture_CRM.Models.Shared.MessageStaff;
using Aperture_CRM.Models.Shared.ReportsAndAnalytics;
using Aperture_CRM.Models.SuperAdmin.PlatformAdministration;

namespace Aperture_CRM.Views.Shared.ReportsAndAnalytics.GeneratePdfReport
{
    /// <summary>
    /// UC Generate PDF report: the reports the plan allows (Operational; BI on Standard and Premium), the period, the preview
    /// line, and saving the locked PDF to Documents\Aperture Reports (GeneratePdfReportView).
    /// </summary>
    public sealed class GeneratePdfReportClient
    {
        public GeneratePdfReportClient() { }

        public const string Operational = "Operational report", Bi = "BI report";
        private static readonly CultureInfo En = CultureInfo.InvariantCulture;

        /// <summary>The BI report is Lab 2: Standard plan and up.</summary>
        public string[] Reports => Features.InPlan(Feature.BusinessIntelligence) ? new[] { Operational, Bi } : new[] { Operational };

        /// <summary>Where every export goes (plan 5.10).</summary>
        public static string Folder => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "Aperture Reports");

        public string ReportHelp(string report) => report == Bi
            ? "The 7 KPIs and 6 graphs, at-risk customers and the retention actions in the period."
            : "Interactions, open complaints and sales with their totals.";

        /// <summary>The dates a period covers, ending today at the latest; Custom uses the two dates given.</summary>
        public (DateTime From, DateTime To) Range(string period, DateTime customFrom, DateTime customTo)
        {
            var today = DateTime.Today;
            var month = new DateTime(today.Year, today.Month, 1);
            switch (period)
            {
                case "Last month": return (month.AddMonths(-1), month.AddDays(-1));
                case "This year": return (new DateTime(today.Year, 1, 1), today);
                case "Custom": return (customFrom.Date, customTo.Date);
                default: return (month, today);
            }
        }

        private static void CheckRange(DateTime from, DateTime to)
        {
            if (from > to) throw new InputException("from", "The start date must be on or before the end date.");
        }

        /// <summary>
        /// What the PDF will contain: "12 interactions · 8 sales · ₱24,500.00" and "Nov 1 to Nov 30, 2026 · 2 complaints open
        /// today"; for the BI report the KPIs, graphs, at-risk, lost and actions.
        /// </summary>
        public async Task<(string Line, string Help)> PreviewAsync(string report, DateTime from, DateTime to)
        {
            CheckRange(from, to);
            if (report == Bi)
            {
                var b = await ApiClient.GetAsync<BiReportPreview>($"tenant/reports/bi/preview?from={from:yyyy-MM-dd}&to={to:yyyy-MM-dd}");
                return ($"{b.Kpis} KPIs · {b.Graphs} graphs · {b.AtRisk.ToString("N0", En)} at risk · {b.Lost.ToString("N0", En)} lost · {Plural(b.Actions, "action")}",
                    $"{RangeText(from, to)} · at-risk and lost customers as of today");
            }
            var p = await ApiClient.GetAsync<ReportPreview>($"tenant/reports/operational/preview?from={from:yyyy-MM-dd}&to={to:yyyy-MM-dd}");
            return ($"{Plural(p.Interactions, "interaction")} · {Plural(p.Sales, "sale")}{(p.VoidedSales > 0 ? $" ({p.VoidedSales} voided)" : "")} · ₱{p.SalesTotal.ToString("#,##0.00", En)}",
                $"{RangeText(from, to)} · {Plural(p.OpenComplaints, "complaint")} open today");
        }

        /// <summary>
        /// Gets the locked PDF and saves it as "{store} BI report 2026-11-01 to 2026-11-30.pdf" in Documents\Aperture Reports,
        /// never over an older file. Returns the path. IOException and UnauthorizedAccessException come from saving.
        /// </summary>
        public async Task<string> ExportAsync(string report, DateTime from, DateTime to) =>
            Save(await FetchAsync(report, from, to), DefaultName(report, from, to));

        /// <summary>U7: the PDF the API builds for these options; the preview shows these bytes and Export saves them.</summary>
        public Task<byte[]> FetchAsync(string report, DateTime from, DateTime to)
        {
            CheckRange(from, to);
            return ApiClient.GetBytesAsync($"tenant/reports/{(report == Bi ? "bi" : "operational")}?from={from:yyyy-MM-dd}&to={to:yyyy-MM-dd}");
        }

        /// <summary>"{store} BI report 2026-11-01 to 2026-11-30", the file name the page starts with.</summary>
        public string DefaultName(string report, DateTime from, DateTime to) =>
            $"{Session.CompanyName} {(report == Bi ? "BI" : "operational")} report {from:yyyy-MM-dd} to {to:yyyy-MM-dd}";

        /// <summary>
        /// Saves the bytes as "{name}.pdf" in the folder (Documents\Aperture Reports unless given), never over an older file;
        /// returns the path. An empty or unusable name falls back to "Report".
        /// </summary>
        public string Save(byte[] pdf, string name, string folder = null)
        {
            folder = folder ?? Folder;
            Directory.CreateDirectory(folder);
            name = new string((name ?? "").Trim().Where(c => !Path.GetInvalidFileNameChars().Contains(c)).ToArray());
            if (name.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase)) name = name.Substring(0, name.Length - 4).TrimEnd();
            if (name.Length == 0) name = "Report";
            var path = Path.Combine(folder, name + ".pdf");
            for (var n = 2; File.Exists(path); n++) path = Path.Combine(folder, $"{name} ({n}).pdf");
            File.WriteAllBytes(path, pdf);
            return path;
        }

        /// <summary>The number of pages in a PDF, counted from its page objects (0 when it can't tell).</summary>
        public static int PageCount(byte[] pdf)
        {
            if (pdf == null) return 0;
            var text = System.Text.Encoding.ASCII.GetString(pdf);
            return System.Text.RegularExpressions.Regex.Matches(text, @"/Type\s*/Page(?![a-zA-Z])").Count;
        }

        private static string Plural(int n, string word) => $"{n.ToString("N0", En)} {word}{(n == 1 ? "" : "s")}";

        private static string RangeText(DateTime from, DateTime to) => from.Year == to.Year
            ? $"{from.ToString("MMM d", En)} to {to.ToString("MMM d, yyyy", En)}"
            : $"{from.ToString("MMM d, yyyy", En)} to {to.ToString("MMM d, yyyy", En)}";
    }
}
