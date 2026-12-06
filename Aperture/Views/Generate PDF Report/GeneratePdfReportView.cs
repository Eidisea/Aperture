using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using Aperture_CRM.Models;
using Aperture_CRM.Services;
using Aperture_CRM.Themes;
using Aperture_CRM.Views.Shared.Base;
using Aperture_CRM.Views.Shared.Components;

namespace Aperture_CRM.Views.Generate_PDF_Report
{
    /// <summary>
    /// Reports (plan 5.10; UI Guide P6): Report (chips: Operational; BI on Standard and Premium) · Period (chips: This month,
    /// Last month, This year, Custom with two dates). A preview line shows what the PDF will contain. Export PDF saves the
    /// locked PDF to Documents\Aperture Reports: "Saved to Documents\Aperture Reports. Editing is locked." with Open.
    /// The BI report (Lab 2, Phase 14) uses the same period chips, preview line, export and message.
    /// </summary>
    public partial class GeneratePdfReportView : ViewBase
    {
        private const string Operational = "Operational report", Bi = "BI report";
        private static readonly string[] Periods = { "This month", "Last month", "This year", "Custom" };
        private static readonly CultureInfo En = CultureInfo.InvariantCulture;
        private bool _ready;
        private int _previewTicket;
        private string _savedPath;

        public GeneratePdfReportView()
        {
            InitializeComponent();
            AppEvents.Changed += OnChanged;
            Disposed += (s, e) => AppEvents.Changed -= OnChanged;
        }

        /// <summary>Where every export goes (plan 5.10).</summary>
        public static string Folder => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "Aperture Reports");

        /// <summary>The last exported file (for the Open link, and for checking it).</summary>
        public string SavedPath => _savedPath;

        protected override async Task OnFirstShownAsync()
        {
            var reports = Features.InPlan(Feature.BusinessIntelligence) ? new[] { Operational, Bi } : new[] { Operational };
            ChipGroup.SetChips(flpReport, reports, Operational);
            ChipGroup.SetChips(flpPeriod, Periods, "This month");
            foreach (var rb in flpReport.Controls.OfType<RadioButton>()) rb.CheckedChanged += async (s, e) => { if (((RadioButton)s).Checked) await ShowPreviewAsync(); };
            foreach (var rb in flpPeriod.Controls.OfType<RadioButton>()) rb.CheckedChanged += async (s, e) => { if (((RadioButton)s).Checked) await ShowPreviewAsync(); };
            dtpFrom.MaxDate = dtpTo.MaxDate = DateTime.Today;
            dtpFrom.Value = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
            dtpTo.Value = DateTime.Today;
            _ready = true;
            await ShowPreviewAsync();
        }

        private async void OnChanged(string what)
        {
            if (_ready && !IsDisposed && (what == AppEvents.Sales || what == AppEvents.Interactions)) await ShowPreviewAsync();
        }

        /// <summary>The dashboard's Export BI report: Reports with BI picked and the dashboard's period (Lab 2, Phase 14).</summary>
        public async void PickBi((DateTime From, DateTime To) range)
        {
            if (!_ready) await OnFirstShownAsync();
            dtpFrom.Value = range.From < dtpFrom.MinDate ? dtpFrom.MinDate : range.From;
            dtpTo.Value = range.To > dtpTo.MaxDate ? dtpTo.MaxDate : range.To;
            ChipGroup.SelectChip(flpPeriod, "Custom");
            if (flpReport.Controls.OfType<RadioButton>().Any(r => r.Text == Bi)) ChipGroup.SelectChip(flpReport, Bi);
        }

        /// <summary>Nothing to page here: the preview line is the screen's content.</summary>
        protected override Task<int> LoadPageAsync(string query, int page, int size, CancellationToken ct) => Task.FromResult(1);

        public string Report => ChipGroup.SelectedChip(flpReport) ?? Operational;
        public string Period => ChipGroup.SelectedChip(flpPeriod) ?? "This month";

        /// <summary>The dates the period covers, ending today at the latest.</summary>
        public (DateTime From, DateTime To) Range()
        {
            var today = DateTime.Today;
            var month = new DateTime(today.Year, today.Month, 1);
            switch (Period)
            {
                case "Last month": return (month.AddMonths(-1), month.AddDays(-1));
                case "This year": return (new DateTime(today.Year, 1, 1), today);
                case "Custom": return (dtpFrom.Value.Date, dtpTo.Value.Date);
                default: return (month, today);
            }
        }

        private async Task ShowPreviewAsync()
        {
            if (!_ready) return;
            pnlCustom.Visible = Period == "Custom";
            Relayout();
            var bi = Report == Bi;
            lblReportHelp.Text = bi ? "The 7 KPIs and 6 graphs, at-risk customers and the retention actions in the period."
                : "Interactions, open complaints and sales with their totals.";
            var (from, to) = Range();
            if (from > to)
            {
                lblPreview.Text = "";
                UiTheme.ShowMessage(lblMessage, "The start date must be on or before the end date.", isError: true);
                return;
            }
            UiTheme.ShowMessage(lblMessage, "", isError: false);
            var ticket = ++_previewTicket;
            lblPreview.Text = "Counting…";
            try
            {
                if (bi)
                {
                    var b = await ApiClient.GetAsync<BiReportPreview>($"tenant/reports/bi/preview?from={from:yyyy-MM-dd}&to={to:yyyy-MM-dd}");
                    if (ticket != _previewTicket || IsDisposed) return;
                    lblPreview.Text = $"{b.Kpis} KPIs · {b.Graphs} graphs · {b.AtRisk.ToString("N0", En)} at risk · {b.Lost.ToString("N0", En)} lost · {Plural(b.Actions, "action")}";
                    lblPreviewHelp.Text = $"{RangeText(from, to)} · at-risk and lost customers as of today";
                    return;
                }
                var p = await ApiClient.GetAsync<ReportPreview>($"tenant/reports/operational/preview?from={from:yyyy-MM-dd}&to={to:yyyy-MM-dd}");
                if (ticket != _previewTicket || IsDisposed) return;
                lblPreview.Text = $"{Plural(p.Interactions, "interaction")} · {Plural(p.Sales, "sale")}{(p.VoidedSales > 0 ? $" ({p.VoidedSales} voided)" : "")} · ₱{p.SalesTotal.ToString("#,##0.00", En)}";
                lblPreviewHelp.Text = $"{RangeText(from, to)} · {Plural(p.OpenComplaints, "complaint")} open today";
            }
            catch (ApiException ex)
            {
                if (ticket != _previewTicket) return;
                lblPreview.Text = "";
                UiTheme.ShowMessage(lblMessage, ex.Message, isError: true);
            }
        }

        private void Relayout()
        {
            int px(float v) => UiTheme.Px(this, v);
            var y = (pnlCustom.Visible ? pnlCustom.Bottom : flpPeriod.Bottom) + px(16);
            lblSecPreview.Top = y;
            lblPreview.Top = lblSecPreview.Bottom + px(6);
            lblPreviewHelp.Top = lblPreview.Bottom + px(2);
            btnExport.Top = lblPreviewHelp.Bottom + px(20);
            lblMessage.Top = btnExport.Top + (btnExport.Height - lblMessage.Height) / 2;
            pnlSaved.Top = btnExport.Bottom + px(16);
            pnlForm.Height = (pnlSaved.Visible ? pnlSaved.Bottom : btnExport.Bottom) + px(24);
        }

        private static string Plural(int n, string word) => $"{n.ToString("N0", En)} {word}{(n == 1 ? "" : "s")}";

        private static string RangeText(DateTime from, DateTime to) => from.Year == to.Year
            ? $"{from.ToString("MMM d", En)} to {to.ToString("MMM d, yyyy", En)}"
            : $"{from.ToString("MMM d, yyyy", En)} to {to.ToString("MMM d, yyyy", En)}";

        private async void dtpRange_CloseUp(object sender, EventArgs e)
        {
            if (dtpTo.Value < dtpFrom.Value) dtpTo.Value = dtpFrom.Value;
            await ShowPreviewAsync();
        }

        // ---------------- Export PDF ----------------
        private async void btnExport_Click(object sender, EventArgs e) => await ExportAsync();

        /// <summary>Saves the locked PDF to Documents\Aperture Reports and shows the saved message with Open.</summary>
        public async Task<bool> ExportAsync()
        {
            UiTheme.ShowMessage(lblMessage, "", isError: false);
            pnlSaved.Visible = false;
            var (from, to) = Range();
            if (from > to) { UiTheme.ShowMessage(lblMessage, "The start date must be on or before the end date.", isError: true); return false; }

            btnExport.Enabled = false;
            UiTheme.ShowMessage(lblMessage, "Making the PDF…", isError: false);
            try
            {
                var bi = Report == Bi;
                var pdf = await ApiClient.GetBytesAsync($"tenant/reports/{(bi ? "bi" : "operational")}?from={from:yyyy-MM-dd}&to={to:yyyy-MM-dd}");
                Directory.CreateDirectory(Folder);
                var name = $"{Session.CompanyName} {(bi ? "BI" : "operational")} report {from:yyyy-MM-dd} to {to:yyyy-MM-dd}";
                name = new string(name.Where(c => !Path.GetInvalidFileNameChars().Contains(c)).ToArray());
                var path = Path.Combine(Folder, name + ".pdf");
                for (var n = 2; File.Exists(path); n++) path = Path.Combine(Folder, $"{name} ({n}).pdf");
                File.WriteAllBytes(path, pdf);
                _savedPath = path;
                UiTheme.ShowMessage(lblMessage, "", isError: false);
                pnlSaved.Visible = true;
                Relayout();
                return true;
            }
            catch (ApiException ex) { UiTheme.ShowMessage(lblMessage, ex.Message, isError: true); return false; }
            catch (IOException ex) { UiTheme.ShowMessage(lblMessage, "Couldn't save the PDF: " + ex.Message, isError: true); return false; }
            catch (UnauthorizedAccessException) { UiTheme.ShowMessage(lblMessage, "Couldn't save to Documents\\Aperture Reports. Check the folder's permissions.", isError: true); return false; }
            finally { if (!IsDisposed) btnExport.Enabled = true; }
        }

        private void lnkOpen_Click(object sender, EventArgs e)
        {
            if (_savedPath == null || !File.Exists(_savedPath)) return;
            try { Process.Start(new ProcessStartInfo(_savedPath) { UseShellExecute = true }); }
            catch (Exception) { UiTheme.ShowMessage(lblMessage, "No PDF reader is set up. The file is in Documents\\Aperture Reports.", isError: true); }
        }
    }
}
