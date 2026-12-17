using System;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using Aperture_CRM.Services;
using Aperture_CRM.Themes;
using Aperture_CRM.Views.Shared.Base;
using Aperture_CRM.Views.Shared.Components;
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
    /// Reports (plan 5.10; UI Guide P6): Report (chips: Operational; BI on Standard and Premium) · Period (chips: This month,
    /// Last month, This year, Custom with two dates). A preview line shows what the PDF will contain. Export PDF saves the
    /// locked PDF to Documents\Aperture Reports: "Saved to Documents\Aperture Reports. Editing is locked." with Open.
    /// The BI report (Lab 2, Phase 14) uses the same period chips, preview line, export and message.
    /// U7 (redesign spec, Reports): options on the left (report, period, branch, file name), the preview on the right. The
    /// page asks the API for the PDF when the options change and keeps those bytes; Export PDF saves the same bytes, so the
    /// preview is the file that gets saved. WebView2 (decision 3) shows the pages; where its runtime is missing the preview
    /// card shows the summary, the page count and Open in PDF viewer, which opens the previewed bytes.
    /// </summary>
    public partial class GeneratePdfReportView : ViewBase
    {
        private readonly GeneratePdfReportClient _client = new GeneratePdfReportClient();

        private const string Operational = GeneratePdfReportClient.Operational, Bi = GeneratePdfReportClient.Bi;
        private bool _ready;
        private int _previewTicket;
        private string _savedPath;

        // U7: the previewed PDF, and the options it was made for
        private byte[] _pdf;
        private string _pdfKey;
        private System.Windows.Forms.Timer _fetchDelay;
        private Panel _card, _sheet;
        private Label _cardTitle, _pages, _branchLabel, _branch, _nameLabel, _state;
        private TextBox _name;
        private Button _openPreview;
        private bool _nameEdited, _settingName;
        private Microsoft.Web.WebView2.WinForms.WebView2 _web;
        private bool _webTried, _webReady;
        private const string PreviewHost = "report.preview.aperture";

        /// <summary>Whether the pages show in WebView2 (false: the text fallback).</summary>
        public bool ShowsPages => _webReady;

        private static string PreviewFolder => Path.Combine(Path.GetTempPath(), "Aperture report preview");

        /// <summary>Where Export PDF saves (Documents\Aperture Reports); the screenshot check points it at a scratch folder.</summary>
        public string SaveFolder { get; set; }

        /// <summary>The bytes the preview shows (the check compares them with the saved file).</summary>
        public byte[] PreviewBytes => _pdf;

        /// <summary>Whether the preview holds the PDF for the current options.</summary>
        public bool PreviewReady => _pdf != null && _pdfKey == Key();

        public GeneratePdfReportView()
        {
            InitializeComponent();
            AppEvents.Changed += OnChanged;
            Disposed += (s, e) => AppEvents.Changed -= OnChanged;
        }

        /// <summary>Where every export goes (plan 5.10).</summary>
        public static string Folder => GeneratePdfReportClient.Folder;

        /// <summary>The last exported file (for the Open link, and for checking it).</summary>
        public string SavedPath => _savedPath;

        protected override async Task OnFirstShownAsync()
        {
            chipBIReport.Visible = _client.Reports.Contains(Bi);   // the BI report is Lab 2: Standard plan and up
            dtpFrom.MaxDate = dtpTo.MaxDate = DateTime.Today;
            dtpFrom.Value = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
            dtpTo.Value = DateTime.Today;
            BuildPreview();
            _ready = true;
            await ShowPreviewAsync();
        }

        private async void OnChanged(string what)
        {
            if (_ready && !IsDisposed && (AppEvents.Is(what, AppEvents.Sales) || AppEvents.Is(what, AppEvents.Interactions))) await RefreshWhenShownAsync(ShowPreviewAsync);
        }

        /// <summary>The dashboard's Export BI report: Reports with BI picked and the dashboard's period (Lab 2, Phase 14).</summary>
        public async void PickBi((DateTime From, DateTime To) range)
        {
            if (!_ready) await OnFirstShownAsync();
            dtpFrom.Value = range.From < dtpFrom.MinDate ? dtpFrom.MinDate : range.From;
            dtpTo.Value = range.To > dtpTo.MaxDate ? dtpTo.MaxDate : range.To;
            ChipGroup.SelectChip(flpPeriod, "Custom");
            if (_client.Reports.Contains(Bi)) ChipGroup.SelectChip(flpReport, Bi);
        }

        /// <summary>Nothing to page here: the preview line is the screen's content.</summary>
        protected override Task<int> LoadPageAsync(string query, int page, int size, CancellationToken ct) => Task.FromResult(1);

        public string Report => ChipGroup.SelectedChip(flpReport) ?? Operational;
        public string Period => ChipGroup.SelectedChip(flpPeriod) ?? "This month";

        /// <summary>The dates the period covers, ending today at the latest.</summary>
        public (DateTime From, DateTime To) Range() => _client.Range(Period, dtpFrom.Value, dtpTo.Value);

        /// <summary>Another report or period refreshes the preview, once the screen has loaded.</summary>
        private async void chip_CheckedChanged(object sender, EventArgs e)
        {
            if (_ready && ((RadioButton)sender).Checked) await ShowPreviewAsync();
        }

        private async Task ShowPreviewAsync()
        {
            if (!_ready) return;
            pnlCustom.Visible = Period == "Custom";
            Relayout();
            SuggestName();
            QueueFetch();
            lblReportHelp.Text = _client.ReportHelp(Report);
            var (from, to) = Range();
            UiTheme.ShowMessage(lblMessage, "", isError: false);
            var ticket = ++_previewTicket;
            lblPreview.Text = "Counting…";
            try
            {
                var (line, help) = await _client.PreviewAsync(Report, from, to);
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
            if (_card == null)   // before U7's layout is built (designer)
            {
                var y0 = (pnlCustom.Visible ? pnlCustom.Bottom : flpPeriod.Bottom) + px(16);
                lblSecPreview.Top = y0;
                lblPreview.Top = lblSecPreview.Bottom + px(6);
                lblPreviewHelp.Top = lblPreview.Bottom + px(2);
                btnExport.Top = lblPreviewHelp.Bottom + px(20);
                lblMessage.Top = btnExport.Top + (btnExport.Height - lblMessage.Height) / 2;
                pnlSaved.Top = btnExport.Bottom + px(16);
                pnlForm.Height = (pnlSaved.Visible ? pnlSaved.Bottom : btnExport.Bottom) + px(24);
                return;
            }
            LayoutPage();
        }

        // ---------------- U7: options left, preview right ----------------
        private void BuildPreview()
        {
            _branchLabel = new Label { Name = "lblBranch", Text = "Branch", AutoSize = true, Tag = "field-label" };
            _branch = new Label { Name = "lblBranchValue", Text = Session.BranchName, AutoSize = true };
            _nameLabel = new Label { Name = "lblFileName", Text = "File name", AutoSize = true, Tag = "field-label" };
            _name = new TextBox { Name = "txtFileName" };
            _name.TextChanged += (s, e) => { if (!_settingName) _nameEdited = _name.Text.Trim().Length > 0; };
            foreach (var c in new Control[] { _branchLabel, _branch, _nameLabel, _name }) pnlForm.Controls.Add(c);

            _card = new Panel { Name = "pnlReportPreview", Tag = "card" };
            _cardTitle = new Label { Name = "lblPreviewTitle", Text = "Preview", AutoSize = true, Tag = "card-title" };
            _pages = new Label { Name = "lblPreviewPages", Text = "", AutoSize = true, Tag = "hint" };
            _sheet = new Panel { Name = "pnlPdfHost", BackColor = Tokens.Mist };   // WebView2 goes here (decision 3)
            _sheet.Paint += Sheet_Paint;
            _state = new Label { Name = "lblPreviewState", Text = "", AutoSize = false, Tag = "hint", TextAlign = ContentAlignment.MiddleCenter };
            _openPreview = new Button { Name = "btnOpenPreview", Text = "Open in PDF viewer", Tag = "secondary", Enabled = false };
            _openPreview.Click += (s, e) => OpenPreview();
            lblSecPreview.Text = "This report contains";
            foreach (var c in new Control[] { lblSecPreview, lblPreview, lblPreviewHelp, _state, _openPreview }) { c.Parent = _sheet; }
            _card.Controls.Add(_cardTitle);
            _card.Controls.Add(_pages);
            _card.Controls.Add(_sheet);
            Controls.Add(_card);
            _card.BringToFront();
            UiTheme.Apply(_card);
            foreach (var c in new Control[] { _branchLabel, _branch, _nameLabel, _name }) UiTheme.Apply(c);
            pnlForm.Dock = DockStyle.None;
            Resize += (s, e) => LayoutPage();
            _fetchDelay = new System.Windows.Forms.Timer { Interval = 400 };
            _fetchDelay.Tick += async (s, e) => { _fetchDelay.Stop(); await FetchAsync(); };
            Disposed += (s, e) => _fetchDelay.Dispose();
            LayoutPage();
        }

        private void LayoutPage()
        {
            if (_card == null) return;
            int px(float v) => UiTheme.Px(this, v);
            var pad = px(20);
            var inner = px(300);
            foreach (var c in new Control[] { flpReport, flpPeriod, lblReportHelp, lblPreview, lblPreviewHelp, pnlCustom }) c.Width = inner;
            foreach (var flp in new[] { flpReport, flpPeriod }) flp.Height = flp.GetPreferredSize(new Size(inner, 0)).Height;
            lblReportHelp.AutoSize = false;
            lblReportHelp.Height = TextRenderer.MeasureText(lblReportHelp.Text, lblReportHelp.Font, new Size(inner, 0), TextFormatFlags.WordBreak).Height;
            var x = lblReport.Left;
            lblReport.Top = px(18);
            flpReport.Top = lblReport.Bottom + px(6);
            lblReportHelp.Top = flpReport.Bottom + px(4);
            lblPeriod.Top = lblReportHelp.Bottom + px(14);
            flpPeriod.Top = lblPeriod.Bottom + px(6);
            pnlCustom.Top = flpPeriod.Bottom + px(6);
            pnlCustom.Height = dtpTo.Bottom + px(2);
            dtpFrom.Width = dtpTo.Width = (inner - px(12)) / 2;
            dtpTo.Left = lblTo.Left = dtpFrom.Right + px(12);
            var y = (pnlCustom.Visible ? pnlCustom.Bottom : flpPeriod.Bottom) + px(14);
            _branchLabel.Location = new Point(x, y);
            _branch.Location = new Point(x, _branchLabel.Bottom + px(4));
            // File name is as wide as the name it suggests ("Lens & Light operational report 2026-12-01 to 2026-12-13"),
            // up to 460 px; the options column widens with it
            var longest = _client.DefaultName(GeneratePdfReportClient.Operational, new DateTime(2026, 12, 31), new DateTime(2026, 12, 31));   // "operational" is the longer word
            var nameW = Math.Max(inner, Math.Min(px(460), TextRenderer.MeasureText(longest, _name.Font).Width + UiTheme.InputMetrics(_name).Pad * 2 + px(12)));
            var nameBottom = UiTheme.PlaceField(_nameLabel, _name, x, _branch.Bottom + px(14), nameW);
            btnExport.Location = new Point(x, nameBottom + px(18));
            lblMessage.AutoSize = false;
            lblMessage.SetBounds(x, btnExport.Bottom + px(8), inner, TextRenderer.MeasureText(lblMessage.Text + " ", lblMessage.Font, new Size(inner, 0), TextFormatFlags.WordBreak).Height);
            pnlSaved.SetBounds(x, lblMessage.Bottom + px(6), inner, pnlSaved.Height);
            lblSaved.Width = inner - lnkOpen.Width - px(30);
            lnkOpen.Left = inner - lnkOpen.Width - px(10);
            pnlForm.SetBounds(pnlForm.Left, pnlForm.Top, Math.Max(inner, nameW) + x * 2, (pnlSaved.Visible ? pnlSaved.Bottom : lblMessage.Bottom) + px(20));

            var left = pnlForm.Right + px(Tokens.S4);
            var bottom = ClientSize.Height - Padding.Bottom - px(4);
            _card.SetBounds(left, pnlForm.Top, Math.Max(px(300), ClientSize.Width - Padding.Right - left), Math.Max(px(300), bottom - pnlForm.Top));
            _cardTitle.Location = new Point(pad, px(16));
            _pages.Location = new Point(_card.Width - pad - _pages.Width, _cardTitle.Top + (_cardTitle.Height - _pages.Height) / 2);
            _sheet.SetBounds(pad, _cardTitle.Bottom + px(12), _card.Width - pad * 2, _card.Height - _cardTitle.Bottom - px(12) - pad);
            LayoutSheet();
        }

        /// <summary>The fallback sheet: a page outline with the summary, the page count and Open in PDF viewer.</summary>
        private Rectangle Paper()
        {
            int px(float v) => UiTheme.Px(this, v);
            var h = _sheet.Height - px(40);
            var w = Math.Min(_sheet.Width - px(40), (int)(h / 1.414));   // A4
            return new Rectangle((_sheet.Width - w) / 2, px(20), w, h);
        }

        private void LayoutSheet()
        {
            int px(float v) => UiTheme.Px(this, v);
            var paper = Paper();
            var inner = paper.Width - px(56);
            var x = paper.Left + px(28);
            foreach (var l in new[] { lblPreview, lblPreviewHelp })
            {
                l.AutoSize = false;
                l.Width = inner;
                l.Height = TextRenderer.MeasureText(l.Text + " ", l.Font, new Size(inner, 0), TextFormatFlags.WordBreak).Height;
                l.Left = x;
            }
            lblSecPreview.Location = new Point(x, paper.Top + px(28));
            lblPreview.Top = lblSecPreview.Bottom + px(8);
            lblPreviewHelp.Top = lblPreview.Bottom + px(4);
            _openPreview.SetBounds(x, lblPreviewHelp.Bottom + px(20), Math.Min(inner, px(170)), px(Tokens.HButton));
            _state.SetBounds(x, _openPreview.Bottom + px(10), inner, px(36));
            _state.TextAlign = ContentAlignment.TopLeft;
            _sheet.Invalidate();
        }

        private void Sheet_Paint(object sender, PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            var paper = Paper();
            using (var shadow = new SolidBrush(Color.FromArgb(18, 0, 0, 0))) g.FillRectangle(shadow, new Rectangle(paper.X, paper.Y + UiTheme.Px(this, 2), paper.Width, paper.Height));
            using (var fill = new SolidBrush(Tokens.Surface)) g.FillRectangle(fill, paper);
            using (var pen = new Pen(Tokens.Line)) g.DrawRectangle(pen, paper);
            // grey lines stand for the report's own text below the summary
            var px = (Func<float, int>)(v => UiTheme.Px(this, v));
            var y = _state.Bottom + px(24);
            using (var line = new SolidBrush(Tokens.Mist))
                for (var i = 0; y + px(8) < paper.Bottom - px(28); i++, y += px(i % 4 == 3 ? 26 : 16))
                    g.FillRectangle(line, paper.Left + px(28), y, (paper.Width - px(56)) * (i % 4 == 3 ? 55 : 100 - (i * 7) % 25) / 100, px(7));
        }

        // ---------------- U7: the PDF behind the preview ----------------
        private string Key()
        {
            var (from, to) = Range();
            return $"{Report}|{from:yyyy-MM-dd}|{to:yyyy-MM-dd}";
        }

        private void SuggestName()
        {
            if (_name == null || _nameEdited) return;
            try
            {
                var (from, to) = Range();
                _settingName = true;
                _name.Text = _client.DefaultName(Report, from, to);
            }
            catch (InputException) { }
            finally { _settingName = false; }
        }

        private void QueueFetch()
        {
            if (_fetchDelay == null) return;
            _fetchDelay.Stop();
            _fetchDelay.Start();
        }

        private int _fetchTicket;

        /// <summary>Asks the API for the PDF for the current options; the newest request wins.</summary>
        public async Task FetchAsync()
        {
            if (_card == null) return;
            var key = Key();
            if (_pdf != null && _pdfKey == key) return;
            var ticket = ++_fetchTicket;
            _openPreview.Enabled = false;
            _state.Text = "Making the preview…";
            if (_web != null) _web.Visible = false;   // never show pages for other options
            _pages.Text = "";
            try
            {
                var (from, to) = Range();
                var pdf = await _client.FetchAsync(Report, from, to);
                if (ticket != _fetchTicket || IsDisposed) return;
                _pdf = pdf;
                _pdfKey = key;
                var pages = GeneratePdfReportClient.PageCount(pdf);
                _pages.Text = (pages > 0 ? $"{pages} page{(pages == 1 ? "" : "s")} · " : "") + $"{Math.Max(1, pdf.Length / 1024):N0} KB";
                _state.Text = "This is the file Export PDF saves.";
                _openPreview.Enabled = true;
                await ShowPagesAsync(pdf, ticket);
            }
            catch (InputException ex) { if (ticket == _fetchTicket) _state.Text = ex.Message; }
            catch (ApiException ex) { if (ticket == _fetchTicket) _state.Text = "Couldn't make the preview. " + ex.Message; }
            LayoutPage();
        }

        // ---------------- U7: the pages, in WebView2 ----------------
        /// <summary>
        /// Starts WebView2 once. Its data stays under %LOCALAPPDATA%\Aperture CRM\WebView2, and the preview folder is served as
        /// https://report.preview.aperture/ so the viewer loads the file from there. No runtime: the fallback sheet stays.
        /// </summary>
        private async Task<bool> EnsureWebAsync()
        {
            if (_webTried) return _webReady;
            _webTried = true;
            try
            {
                Directory.CreateDirectory(PreviewFolder);
                var data = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Aperture CRM", "WebView2");
                var env = await Microsoft.Web.WebView2.Core.CoreWebView2Environment.CreateAsync(null, data);
                _web = new Microsoft.Web.WebView2.WinForms.WebView2 { Name = "webPdf", Dock = DockStyle.Fill, Visible = false, DefaultBackgroundColor = Tokens.Mist };
                _sheet.Controls.Add(_web);
                _web.BringToFront();
                await _web.EnsureCoreWebView2Async(env);
                var core = _web.CoreWebView2;
                core.SetVirtualHostNameToFolderMapping(PreviewHost, PreviewFolder, Microsoft.Web.WebView2.Core.CoreWebView2HostResourceAccessKind.DenyCors);
                core.Settings.AreDevToolsEnabled = false;
                core.Settings.AreDefaultContextMenusEnabled = false;
                core.Settings.IsStatusBarEnabled = false;
                core.NewWindowRequested += (s, e) => e.Handled = true;   // links in the report stay put
                _webReady = true;
            }
            catch (Exception ex) when (ex is Microsoft.Web.WebView2.Core.WebView2RuntimeNotFoundException || ex is IOException
                                       || ex is UnauthorizedAccessException || ex is System.Runtime.InteropServices.COMException || ex is InvalidOperationException)
            {
                _web?.Dispose();
                _web = null;
                _webReady = false;
            }
            return _webReady;
        }

        /// <summary>Writes the previewed bytes to the preview folder and shows that file; older preview files are removed.</summary>
        private async Task ShowPagesAsync(byte[] pdf, int ticket)
        {
            if (!await EnsureWebAsync() || ticket != _fetchTicket || IsDisposed) return;
            try
            {
                foreach (var old in Directory.GetFiles(PreviewFolder, "page-preview-*.pdf"))
                    try { File.Delete(old); } catch (IOException) { } catch (UnauthorizedAccessException) { }
                var file = $"page-preview-{ticket}.pdf";
                File.WriteAllBytes(Path.Combine(PreviewFolder, file), pdf);
                _web.CoreWebView2.Navigate($"https://{PreviewHost}/{file}#view=FitH&navpanes=0");
                _web.Visible = true;
                _web.BringToFront();
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                _web.Visible = false;   // the fallback sheet underneath still has the summary and Open in PDF viewer
            }
        }

        /// <summary>Opens the previewed bytes in the computer's PDF viewer, from a temporary copy.</summary>
        private void OpenPreview()
        {
            if (_pdf == null) return;
            try
            {
                var folder = Path.Combine(Path.GetTempPath(), "Aperture report preview");
                var path = _client.Save(_pdf, (_name?.Text ?? "Report") + " (preview)", folder);
                Process.Start(new ProcessStartInfo(path) { UseShellExecute = true });
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is System.ComponentModel.Win32Exception)
            {
                UiTheme.ShowMessage(lblMessage, "No PDF reader is set up. Export the PDF and open it from Documents\\Aperture Reports.", isError: true);
            }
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
                // the previewed bytes when they match the options; otherwise the PDF is made now
                if (!PreviewReady) { _fetchDelay?.Stop(); _pdf = null; await FetchAsync(); }
                var pdf = PreviewReady ? _pdf : await _client.FetchAsync(Report, from, to);
                _savedPath = _client.Save(pdf, _name != null && _name.Text.Trim().Length > 0 ? _name.Text : _client.DefaultName(Report, from, to), SaveFolder);
                lblSaved.Text = SaveFolder == null ? $"Saved to Documents\\Aperture Reports as {Path.GetFileName(_savedPath)}. Editing is locked." : $"Saved as {Path.GetFileName(_savedPath)}.";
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
