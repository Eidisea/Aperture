using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using Aperture_CRM.Controllers;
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
        private readonly GeneratePdfReportController _controller = new GeneratePdfReportController();

        private const string Operational = GeneratePdfReportController.Operational, Bi = GeneratePdfReportController.Bi;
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
        public static string Folder => GeneratePdfReportController.Folder;

        /// <summary>The last exported file (for the Open link, and for checking it).</summary>
        public string SavedPath => _savedPath;

        protected override async Task OnFirstShownAsync()
        {
            ChipGroup.SetChips(flpReport, _controller.Reports, Operational);
            ChipGroup.SetChips(flpPeriod, GeneratePdfReportController.Periods, "This month");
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
        public (DateTime From, DateTime To) Range() => _controller.Range(Period, dtpFrom.Value, dtpTo.Value);

        private async Task ShowPreviewAsync()
        {
            if (!_ready) return;
            pnlCustom.Visible = Period == "Custom";
            Relayout();
            lblReportHelp.Text = _controller.ReportHelp(Report);
            var (from, to) = Range();
            UiTheme.ShowMessage(lblMessage, "", isError: false);
            var ticket = ++_previewTicket;
            lblPreview.Text = "Counting…";
            try
            {
                var (line, help) = await _controller.PreviewAsync(Report, from, to);
                if (ticket != _previewTicket || IsDisposed) return;
                lblPreview.Text = line;
                lblPreviewHelp.Text = help;
            }
            catch (InputException ex)   // the start date is after the end date
            {
                lblPreview.Text = "";
                UiTheme.ShowMessage(lblMessage, ex.Message, isError: true);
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
            btnExport.Enabled = false;
            UiTheme.ShowMessage(lblMessage, "Making the PDF…", isError: false);
            try
            {
                _savedPath = await _controller.ExportAsync(Report, from, to);
                UiTheme.ShowMessage(lblMessage, "", isError: false);
                pnlSaved.Visible = true;
                Relayout();
                return true;
            }
            catch (InputException ex) { UiTheme.ShowMessage(lblMessage, ex.Message, isError: true); return false; }   // the start date is after the end date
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
