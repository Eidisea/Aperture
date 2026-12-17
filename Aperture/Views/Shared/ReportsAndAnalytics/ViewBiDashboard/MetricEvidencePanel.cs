using System;
using System.Drawing;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using Aperture_CRM.Models.Shared.ReportsAndAnalytics;
using Aperture_CRM.Services;
using Aperture_CRM.Themes;
using Aperture_CRM.Views.Shared.Base;

namespace Aperture_CRM.Views.Shared.ReportsAndAnalytics.ViewBiDashboard
{
    /// <summary>
    /// Phase E (Note 4): Slide-over evidence drawer for every BI KPI tile and Graph card.
    /// Renders the semantic catalog entry (question, why chosen, decision, formula, sources, filters, grain, method),
    /// runtime counts/exclusions, amber low-sample warning, and live KPI row drill-through via GET /tenant/bi/kpis/{key}/records.
    /// </summary>
    public sealed class MetricEvidencePanel : SidePanelBase
    {
        private readonly ViewBiDashboardClient _client = new ViewBiDashboardClient();
        private readonly MetricEvidenceView _evidence;
        private readonly DateTime _from;
        private readonly DateTime _to;
        private readonly Action _openGraphList;

        private readonly Panel _pnlBody = new Panel();
        private readonly Label _lblSampleBanner = new Label();
        private readonly TextBox _txtDetails = new TextBox();
        private readonly Button _btnLoadRows = new Button();
        private readonly Label _lblRowsStatus = new Label();
        private readonly DataGridView _dgvRows = new DataGridView();

        public MetricEvidencePanel(MetricEvidenceView evidence, DateTime from, DateTime to, Action openGraphList = null)
        {
            _evidence = evidence;
            _from = from;
            _to = to;
            _openGraphList = openGraphList;
            Width = UiTheme.Px(this, Tokens.WSidePanelWide);
            BuildBody();
        }

        private void BuildBody()
        {
            var def = _evidence?.Definition;
            SetHeader(def?.Name ?? "Metric evidence", def?.Kind ?? "Evidence",
                $"Read {_evidence?.ReadAt:MMM d, yyyy HH:mm} · Period {_from:MMM d} – {_to:MMM d, yyyy}");
            btnSave.Visible = false;
            btnCancel.Text = "Close";

            _pnlBody.Dock = DockStyle.Fill;
            _pnlBody.Padding = new Padding(16, 12, 16, 12);
            _pnlBody.AutoScroll = true;

            var innerW = Math.Max(340, Width - 52);
            var y = 8;
            if (_evidence != null && _evidence.LowSample)
            {
                _lblSampleBanner.Text = $"Small sample (n = {_evidence.Counted ?? 0}; min {def?.MinSample ?? 0}) — {_evidence.SampleNote ?? "interpret carefully until more records accumulate."}";
                _lblSampleBanner.BackColor = Color.FromArgb(254, 243, 199);
                _lblSampleBanner.ForeColor = Color.FromArgb(146, 64, 14);
                _lblSampleBanner.Font = new Font(Tokens.Inter, 9f, FontStyle.Bold);
                _lblSampleBanner.Padding = new Padding(10, 6, 10, 6);
                _lblSampleBanner.Location = new Point(12, y);
                _lblSampleBanner.Size = new Size(innerW, 44);
                _lblSampleBanner.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
                _pnlBody.Controls.Add(_lblSampleBanner);
                y += 52;
            }

            _txtDetails.Multiline = true;
            _txtDetails.ReadOnly = true;
            _txtDetails.ScrollBars = ScrollBars.Vertical;
            _txtDetails.BorderStyle = BorderStyle.FixedSingle;
            _txtDetails.BackColor = Tokens.Page;
            _txtDetails.ForeColor = Tokens.Text;
            _txtDetails.Font = new Font(Tokens.Inter, 9.0f);
            _txtDetails.Location = new Point(12, y);
            _txtDetails.Size = new Size(innerW, 286);
            _txtDetails.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            _txtDetails.Text = FormatDetails();
            _pnlBody.Controls.Add(_txtDetails);
            y += 296;

            _btnLoadRows.Text = def?.Kind == "KPI" ? "View underlying rows" : "Open full list";
            _btnLoadRows.Tag = "primary";
            _btnLoadRows.Location = new Point(12, y);
            _btnLoadRows.Size = new Size(176, 34);
            _btnLoadRows.Click += async (s, e) => await LoadRowsOrOpenAsync();
            _pnlBody.Controls.Add(_btnLoadRows);

            _lblRowsStatus.Location = new Point(196, y + 8);
            _lblRowsStatus.Size = new Size(Math.Max(140, innerW - 184), 20);
            _lblRowsStatus.ForeColor = Tokens.Muted;
            _lblRowsStatus.Font = new Font(Tokens.Inter, 8.8f);
            _pnlBody.Controls.Add(_lblRowsStatus);
            y += 42;

            _dgvRows.Location = new Point(12, y);
            _dgvRows.Size = new Size(innerW, 224);
            _dgvRows.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            _dgvRows.ReadOnly = true;
            _dgvRows.AllowUserToAddRows = false;
            _dgvRows.AllowUserToDeleteRows = false;
            _dgvRows.RowHeadersVisible = false;
            _dgvRows.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            _dgvRows.BackgroundColor = Tokens.Surface;
            _dgvRows.BorderStyle = BorderStyle.FixedSingle;
            _dgvRows.Visible = false;
            _pnlBody.Controls.Add(_dgvRows);

            pnlBody.Controls.Add(_pnlBody);
            UiTheme.Apply(this);
        }

        private string FormatDetails()
        {
            if (_evidence?.Definition == null)
                return "Evidence metadata is not available for this metric.";

            var d = _evidence.Definition;
            var excl = _evidence.Excluded == null || _evidence.Excluded.Count == 0
                ? "None"
                : string.Join("; ", _evidence.Excluded.Select(x => $"{x.Reason}: {x.Count:N0}"));
            var countedText = _evidence.Counted.HasValue ? $"{_evidence.Counted.Value:N0} eligible row(s)" : "Point-in-time snapshot";
            if (_evidence.Counted == 0)
                countedText = $"0 eligible rows in this period ({excl} excluded)";

            return string.Join(Environment.NewLine, new[]
            {
                $"QUESTION: {d.Question}",
                "",
                $"WHY CHOSEN: {d.WhyChosen}",
                "",
                $"DECISION IT SUPPORTS: {d.Decision}",
                "",
                $"FORMULA: {d.Formula}",
                $"GRAIN: {d.Grain}  |  MIN SAMPLE: {d.MinSample}",
                $"THIS RUN: {countedText}",
                $"EXCLUDED: {excl}",
                "",
                $"SOURCES: {string.Join(", ", d.Sources ?? new System.Collections.Generic.List<string>())}",
                $"FILTERS: {string.Join(" · ", d.Filters ?? new System.Collections.Generic.List<string>())}",
                "",
                $"METHOD / CITATION: {d.Method}"
            });
        }

        private async Task LoadRowsOrOpenAsync()
        {
            if (_evidence?.Definition == null) return;
            if (_evidence.Definition.Kind != "KPI")
            {
                ClosePanel();
                _openGraphList?.Invoke();
                return;
            }

            _btnLoadRows.Enabled = false;
            _lblRowsStatus.Text = "Loading underlying rows...";
            try
            {
                var page = await _client.KpiRecordsAsync(_evidence.Definition.Key, _from, _to, 1, 50);
                if (IsDisposed) return;
                if (page == null || page.Items == null || page.Items.Count == 0)
                {
                    var excl = _evidence.Excluded == null || _evidence.Excluded.Count == 0
                        ? ""
                        : " · " + string.Join(", ", _evidence.Excluded.Select(x => $"{x.Count:N0} {x.Reason.ToLowerInvariant()}"));
                    _lblRowsStatus.Text = $"0 eligible rows in this period{excl}";
                    _dgvRows.Visible = false;
                    return;
                }
                _lblRowsStatus.Text = $"Showing {page.Items.Count} of {page.Total:N0} rows";
                _dgvRows.DataSource = page.Items.Select(r => new
                {
                    Ref = r.Ref ?? "",
                    Customer = r.CustomerName ?? "",
                    Date = r.Date.HasValue ? r.Date.Value.ToString("MMM d, yyyy") : "",
                    Detail = r.Detail ?? "",
                    Status = r.Status ?? ""
                }).ToList();
                _dgvRows.Visible = true;
            }
            catch (ApiException ex)
            {
                if (IsDisposed) return;
                _lblRowsStatus.Text = ex.Message;
            }
            finally { if (!IsDisposed) _btnLoadRows.Enabled = true; }
        }
    }
}
