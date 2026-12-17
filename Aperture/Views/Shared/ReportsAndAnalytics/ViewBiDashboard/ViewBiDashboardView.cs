using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using Aperture.Charts;
using ScottPlot.WinForms;
using Aperture_CRM.Services;
using Aperture_CRM.Themes;
using Aperture_CRM.Views.Shared.Base;
using Aperture_CRM.Views.Shared.Components;
using Aperture_CRM.Views.Shared;
using Aperture_CRM.Models.AdminClient.StoreAdministration;
using Aperture_CRM.Models.Manager.ReportsAndAnalytics;
using Aperture_CRM.Models.Shared.Auth;
using Aperture_CRM.Models.Shared.Common;
using Aperture_CRM.Models.Shared.MessageStaff;
using Aperture_CRM.Models.Shared.ReportsAndAnalytics;
using Aperture_CRM.Models.SuperAdmin.PlatformAdministration;
using Aperture_CRM.Views.Shared.CustomerManagement.ManageCustomers;
using Aperture_CRM.Views.Shared.ReportsAndAnalytics.GeneratePdfReport;

namespace Aperture_CRM.Views.Shared.ReportsAndAnalytics.ViewBiDashboard
{
    /// <summary>
    /// The BI dashboard (UC-06; Lab 2 plan, Phase 13; UI Guide S7). Header with the store and the period; period chips (Last 30
    /// days, Last 3 months, Last 12 months by default, This year, Custom) and Export BI report; 7 quiet KPI tiles, each with a
    /// change line against the previous period of the same length; the final six graphs (Revisions R2), Graph 1 big on the top
    /// left. Revisions R3: each card says what it shows and how to read it, and ends with its Insight line; hovering a part shows
    /// a card with its exact value; clicking it opens the graph detail panel with the records behind the number. Revisions R5: six
    /// different kinds of chart (stacked area, doughnut, horizontal bar, heatmap, line, scatter), each card labelled with its type;
    /// a scatter dot opens its customer.
    /// Standard and up, Manager and Admin Client.
    /// </summary>
    public partial class ViewBiDashboardView : ViewBase
    {
        private readonly ViewBiDashboardClient _client = new ViewBiDashboardClient();

        private static readonly CultureInfo En = CultureInfo.InvariantCulture;
        private BiSummary _data;
        private bool _ready;
        private int _ticket;

        public ViewBiDashboardView()
        {
            InitializeComponent();
            AppEvents.Changed += OnChanged;
            Disposed += (s, e) => AppEvents.Changed -= OnChanged;
        }

        /// <summary>The summary on screen (for checks).</summary>
        public BiSummary Data => _data;

        protected override async Task OnFirstShownAsync()
        {
            dtpFrom.MaxDate = dtpTo.MaxDate = DateTime.Today;
            dtpFrom.Value = DateTime.Today.AddMonths(-12).AddDays(1);
            dtpTo.Value = DateTime.Today;
            foreach (var p in Plots)
            {
                ChartTheme.StyleChart(p);
                // FormsPlot passes on only MouseDown, MouseUp and MouseMove from the SKControl that fills it, so a click and the mouse
                // leaving the graph come from that child (DASH-01). Subscribed here, at run time, so the designer never sees it.
                if (p.Controls.Count > 0)
                {
                    p.Controls[0].MouseClick += plot_MouseClick;
                    p.Controls[0].MouseLeave += plot_MouseLeave;
                }
            }
            // a tile opens the list behind its number (Phase 7, Task 7.1): the whole tile, its caption, value and change alike
            foreach (var tile in Tiles)
            {
                tile.Click += kpi_Click;
                foreach (Control c in tile.Controls) { c.Click += kpi_Click; c.MouseEnter += tile_MouseEnter; c.MouseLeave += tile_MouseLeave; }
                tile.MouseEnter += tile_MouseEnter;
                tile.MouseLeave += tile_MouseLeave;
                // focusable, so Tab reaches it and Enter or Space opens it; a Panel isn't selectable by default
                typeof(Control).GetMethod("SetStyle", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
                    .Invoke(tile, new object[] { ControlStyles.Selectable, true });
                tile.PreviewKeyDown += (s, e) => { if (e.KeyCode == Keys.Enter || e.KeyCode == Keys.Space) e.IsInputKey = true; };
                tile.KeyDown += tile_KeyDown;
                tile.GotFocus += (s, e) => ((Control)s).Invalidate();
                tile.LostFocus += (s, e) => ((Control)s).Invalidate();
                tile.Paint += tile_Paint;
            }
            // "View records" + "Evidence" in each card's footer (Phase 7 + Phase E Note 4)
            for (var i = 0; i < 6; i++)
            {
                var n = i + 1;
                // its own row under the Insight, on the right, so the Insight keeps the card's whole width
                var row = new System.Windows.Forms.Panel { Name = $"pnlChart{n}Records", Dock = DockStyle.Bottom, BackColor = System.Drawing.Color.Transparent };
                var link = new Label { Name = $"lnkChart{n}Records", Text = "View records", Tag = "link", Dock = DockStyle.Right, AutoSize = false, TextAlign = System.Drawing.ContentAlignment.BottomRight };
                var evLink = new Label { Name = $"lnkChart{n}Evidence", Text = "Evidence", Tag = "link", Dock = DockStyle.Left, AutoSize = false, TextAlign = System.Drawing.ContentAlignment.BottomLeft, Cursor = Cursors.Hand };
                row.Controls.Add(evLink);
                row.Controls.Add(link);
                Foots[i].Controls.Add(row);
                UiTheme.Apply(link);
                UiTheme.Apply(evLink);
                var size = TextRenderer.MeasureText(link.Text, link.Font);
                link.Width = size.Width + UiTheme.Px(this, Tokens.S1);
                evLink.Width = TextRenderer.MeasureText(evLink.Text, evLink.Font).Width + UiTheme.Px(this, Tokens.S2);
                row.Height = size.Height + UiTheme.Px(this, Tokens.S2);
                link.Click += (s, e) => OpenGraph(n);
                evLink.Click += (s, e) => OpenGraphEvidence(n);
                link.Visible = CanOpenGraph(n);
                row.Visible = true;
                Insights[i].BringToFront();   // the Insight fills what the row leaves
                _records[i] = link;
            }
            // Subtle "ⓘ" evidence affordance appended to each of the 7 KPI tiles (after Controls[0..2] so tile index order stays unchanged)
            for (var i = 0; i < Tiles.Length; i++)
            {
                var idx = i;
                var tile = Tiles[i];
                var info = new Label
                {
                    Name = $"lblKpiEvidence{i + 1}",
                    Text = "ⓘ",
                    AutoSize = true,
                    ForeColor = Tokens.Muted,
                    BackColor = System.Drawing.Color.Transparent,
                    Cursor = Cursors.Hand,
                    Anchor = AnchorStyles.Bottom | AnchorStyles.Right,
                    Location = new System.Drawing.Point(Math.Max(4, tile.ClientSize.Width - 22), Math.Max(4, tile.ClientSize.Height - 22))
                };
                info.Click += (s, e) => OpenKpiEvidence(idx);
                tile.Controls.Add(info);
                info.BringToFront();
                _kpiEvidenceBtns[i] = info;
            }
            // the cards need room for their texts and a readable graph: below this height the page scrolls
            AutoScroll = true;
            AutoScrollMinSize = new System.Drawing.Size(0, UiTheme.Px(this, MinPageHeight));
            for (var i = 0; i < 6; i++)
            {
                var n = i + 1;
                Foots[i].Padding = new Padding(0, UiTheme.Px(this, Tokens.S2), 0, 0);
                Cards[i].Resize += (s, e) => FitCard(n);
            }
            _ready = true;
            await LoadAsync();
        }

        /// <summary>The page's smallest height (logical px) before it scrolls: header, KPI row and three rows of cards.</summary>
        public const int MinPageHeight = 1240;

        private FormsPlot[] Plots => new[] { plot1, plot2, plot3, plot4, plot5, plot6 };
        private readonly Label[] _records = new Label[6];
        private readonly Label[] _kpiEvidenceBtns = new Label[7];

        private void OpenKpiEvidence(int index)
        {
            if (_data == null || index < 0 || index >= _data.Kpis.Count) return;
            var ev = _data.Kpis[index].Evidence;
            if (ev == null) return;
            MainShellForm.Current?.OpenPanel(new MetricEvidencePanel(ev, _data.From, _data.To));
        }

        private void OpenGraphEvidence(int graph)
        {
            if (_data == null || graph < 1 || graph > _data.Graphs.Notes.Count) return;
            var ev = _data.Graphs.Notes[graph - 1].Evidence;
            if (ev == null) return;
            MainShellForm.Current?.OpenPanel(new MetricEvidencePanel(ev, _data.From, _data.To, () => OpenGraph(graph)));
        }

        /// <summary>A card's "View records" link (1 to 6), for checks.</summary>
        public Label RecordsLink(int graph) => _records[graph - 1];
        private Panel[] Cards => new[] { pnlChart1, pnlChart2, pnlChart3, pnlChart4, pnlChart5, pnlChart6 };
        private Panel[] Foots => new[] { pnlChart1Foot, pnlChart2Foot, pnlChart3Foot, pnlChart4Foot, pnlChart5Foot, pnlChart6Foot };
        private Label[] Titles => new[] { lblChart1Title, lblChart2Title, lblChart3Title, lblChart4Title, lblChart5Title, lblChart6Title };
        private Label[] Descriptions => new[] { lblChart1Desc, lblChart2Desc, lblChart3Desc, lblChart4Desc, lblChart5Desc, lblChart6Desc };
        private Label[] Insights => new[] { lblChart1Insight, lblChart2Insight, lblChart3Insight, lblChart4Insight, lblChart5Insight, lblChart6Insight };

        /// <summary>A graph's plot (1 to 6), for checks.</summary>
        public FormsPlot PlotOf(int graph) => Plots[graph - 1];

        /// <summary>What a card says: title, what it shows and how to read it, and its Insight line (for checks).</summary>
        public (string Title, string Description, string Insight) CardText(int graph) =>
            (Titles[graph - 1].Text, Descriptions[graph - 1].Text, Insights[graph - 1].Text);

        private async void OnChanged(string what)
        {
            if (_ready && !IsDisposed && (AppEvents.Is(what, AppEvents.Sales) || AppEvents.Is(what, AppEvents.Interactions) || AppEvents.Is(what, AppEvents.Retention)))
                await RefreshWhenShownAsync(LoadAsync);
        }

        /// <summary>Nothing to page: a refresh loads the summary again through LoadAsync.</summary>
        protected override async Task<int> LoadPageAsync(string query, int page, int size, CancellationToken ct)
        {
            await LoadAsync();   // a refresh (the connection coming back) reloads the summary
            return 1;
        }

        public string Period => ChipGroup.SelectedChip(flpPeriod) ?? "Last 12 months";

        /// <summary>The dates the period covers, ending today.</summary>
        public (DateTime From, DateTime To) Range()
        {
            var t = DateTime.Today;
            switch (Period)
            {
                case "Last 30 days": return (t.AddDays(-29), t);
                case "Last 3 months": return (t.AddMonths(-3).AddDays(1), t);
                case "This year": return (new DateTime(t.Year, 1, 1), t);
                case "Custom": return (dtpFrom.Value.Date, dtpTo.Value.Date);
                default: return (t.AddMonths(-12).AddDays(1), t);
            }
        }

        public void SelectPeriod(string period) => ChipGroup.SelectChip(flpPeriod, period);

        private async void dtpRange_CloseUp(object sender, EventArgs e)
        {
            if (dtpTo.Value < dtpFrom.Value) dtpTo.Value = dtpFrom.Value;
            await LoadAsync();
        }

        /// <summary>Loads the summary for the period and draws every tile and graph.</summary>
        private async void chipPeriod_CheckedChanged(object sender, EventArgs e)
        {
            if (((RadioButton)sender).Checked) await LoadAsync();
        }

        public async Task LoadAsync()
        {
            if (!_ready) return;
            pnlCustom.Visible = Period == "Custom" || lblLoading.Text.Length > 0;
            var (from, to) = Range();
            var ticket = ++_ticket;
            UseWaitCursor = true;
            try
            {
                var data = await _client.SummaryAsync(from, to);
                if (ticket != _ticket || IsDisposed) return;
                _data = data;
                lblLoading.Text = "";
                lblSubtitle.Text = $"{data.Store} · {data.From.ToString("MMM d, yyyy", En)} to {data.To.ToString("MMM d, yyyy", En)}";
                lblCompare.Text = "Compared with " + Previous(Period);
                ShowKpis(data);
                ShowNotes(data);
                DrawGraphs(data);
            }
            catch (ApiException ex)
            {
                if (ticket != _ticket) return;
                lblLoading.Text = ex.Message;
                pnlCustom.Visible = true;
            }
            finally
            {
                if (ticket == _ticket && !IsDisposed) { UseWaitCursor = false; pnlCustom.Visible = Period == "Custom" || lblLoading.Text.Length > 0; }
            }
        }

        // ---------------- the 7 tiles ----------------
        private void ShowKpis(BiSummary d)
        {
            var values = new[] { lblKpi1Value, lblKpi2Value, lblKpi3Value, lblKpi4Value, lblKpi5Value, lblKpi6Value, lblKpi7Value };
            var changes = new[] { lblKpi1Change, lblKpi2Change, lblKpi3Change, lblKpi4Change, lblKpi5Change, lblKpi6Change, lblKpi7Change };
            for (var i = 0; i < 7 && i < d.Kpis.Count; i++)
            {
                var k = d.Kpis[i];
                values[i].Text = Format(k, k.Value);
                changes[i].Text = Change(k);
                // better in green, worse in red (every period KPI is better when higher); "as of today" stays grey
                var diff = k.AsOfToday || k.Value == null || k.Previous == null ? 0 : k.Value.Value - k.Previous.Value;
                changes[i].ForeColor = diff > 0 ? Tokens.Good.Fore : diff < 0 ? Tokens.Bad.Fore : Tokens.Muted;
                // the designer's one ToolTip: the definition shows over the whole tile, its caption, value and change alike
                var tip = k.Definition + (k.AsOfToday ? "" : $" ({k.Numerator:N0} of {k.Denominator:N0})")
                    + (SmallBase(k) ? $". Only {k.PreviousBase:N0} in the earlier period, too few to compare." : ".")
                    + (CanOpen(k.Name) ? "\nClick to see " + ListName(k.Name) + "." : "");
                // a hand only where the list is this role's to open (an Admin Client has no Customers, Interactions or Retention)
                var cursor = CanOpen(k.Name) ? Cursors.Hand : Cursors.Default;
                values[i].Parent.Cursor = cursor;
                foreach (Control label in values[i].Parent.Controls) label.Cursor = cursor;
                ttKpi.SetToolTip(values[i].Parent, tip);
                foreach (Control label in values[i].Parent.Controls) ttKpi.SetToolTip(label, tip);
            }
        }

        public static string Format(BiKpi k, decimal? v)
        {
            if (v == null) return "—";
            switch (k.Unit)
            {
                case "percent": return v.Value.ToString("0.#", En) + "%";
                case "rating": return v.Value.ToString("0.0", En);
                default: return v.Value.ToString("N0", En);
            }
        }

        /// <summary>
        /// "▲ 4.2 pts", "▼ 0.4", "as of today", "no earlier data", or "n = 23" with no arrow when the earlier period had
        /// under 30 records (Phase 7, Task 7.2). The period row says what the change compares with.
        /// </summary>
        public static string Change(BiKpi k)
        {
            if (k.AsOfToday) return "as of today";
            if (k.Value == null) return "no data in this period";
            if (SmallBase(k)) return $"n = {k.PreviousBase:N0}";
            if (k.Previous == null) return "no earlier data";
            var diff = k.Value.Value - k.Previous.Value;
            var arrow = diff > 0 ? "▲" : "▼";
            var amount = k.Unit == "percent" ? Math.Abs(diff).ToString("0.#", En) + " pts" : Math.Abs(diff).ToString("0.0", En);
            return diff == 0 ? "no change" : $"{arrow} {amount}";
        }

        /// <summary>The earlier period is too small to compare: the tile shows its size, not a trend.</summary>
        public static bool SmallBase(BiKpi k) => !k.AsOfToday && !k.ChangeShown && k.PreviousBase != null;

        // ---------------- a tile opens its list (Phase 7, Task 7.1) ----------------
        private System.Windows.Forms.Panel[] Tiles => new[] { pnlKpi1, pnlKpi2, pnlKpi3, pnlKpi4, pnlKpi5, pnlKpi6, pnlKpi7 };

        /// <summary>The screen a tile's list is on.</summary>
        public static Feature? FeatureOf(string kpi)
        {
            switch (kpi)
            {
                case "Active customers": case "Repeat customer rate": return Feature.Customers;
                case "Inquiry conversion": case "Complaint resolution": case "Average rating": return Feature.Interactions;
                case "At-risk customers": case "Retention success": return Feature.Retention;
                default: return null;
            }
        }

        /// <summary>The signed-in role and plan have the tile's list.</summary>
        public static bool CanOpen(string kpi) => FeatureOf(kpi) is Feature f && Features.Has(f);

        /// <summary>What the tile's tooltip says a click shows.</summary>
        public static string ListName(string kpi)
        {
            switch (kpi)
            {
                case "Active customers": return "these customers";
                case "Repeat customer rate": return "the repeat buyers";
                case "Inquiry conversion": return "the converted inquiries";
                case "Complaint resolution": return "the period's complaints, open first";
                case "Average rating": return "the period's feedback, lowest rating first";
                case "At-risk customers": return "who is at risk";
                case "Retention success": return "the actions given an outcome";
                default: return "the list";
            }
        }

        // ---------------- a tile as a button: amber outline on hover, a focus ring, Enter or Space ----------------
        private System.Windows.Forms.Panel _hoverTile;

        private bool TileOpens(Control tile)
        {
            var i = Array.IndexOf(Tiles, tile as System.Windows.Forms.Panel);
            return i >= 0 && _data != null && i < _data.Kpis.Count && CanOpen(_data.Kpis[i].Name);
        }

        private void tile_MouseEnter(object sender, EventArgs e)
        {
            var tile = sender as System.Windows.Forms.Panel ?? ((Control)sender).Parent as System.Windows.Forms.Panel;
            if (_hoverTile == tile) return;
            _hoverTile?.Invalidate();
            _hoverTile = TileOpens(tile) ? tile : null;
            _hoverTile?.Invalidate();
        }

        private void tile_MouseLeave(object sender, EventArgs e)
        {
            var tile = sender as System.Windows.Forms.Panel ?? ((Control)sender).Parent as System.Windows.Forms.Panel;
            if (tile == null || tile != _hoverTile || tile.ClientRectangle.Contains(tile.PointToClient(Cursor.Position))) return;
            _hoverTile = null;
            tile.Invalidate();
        }

        private void tile_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode != Keys.Enter && e.KeyCode != Keys.Space) return;
            e.Handled = e.SuppressKeyPress = true;
            kpi_Click(sender, EventArgs.Empty);
        }

        private void tile_Paint(object sender, PaintEventArgs e)
        {
            var tile = (Control)sender;
            var focused = tile.Focused && TileOpens(tile);
            if (!focused && tile != _hoverTile) return;
            var width = focused ? UiTheme.Px(tile, Tokens.FocusEdge) : 1;
            var inset = width / 2f;
            e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            using (var path = UiTheme.Rounded(new System.Drawing.RectangleF(inset, inset, tile.Width - 1 - 2 * inset, tile.Height - 1 - 2 * inset), UiTheme.Px(tile, Tokens.RCard)))
            using (var pen = new System.Drawing.Pen(focused ? Tokens.FocusRingColor : Tokens.InputBorder, width))
                e.Graphics.DrawPath(pen, path);
        }

        private void kpi_Click(object sender, EventArgs e)
        {
            var tile = sender as System.Windows.Forms.Panel ?? ((Control)sender).Parent as System.Windows.Forms.Panel;
            var i = Array.IndexOf(Tiles, tile);
            if (i >= 0 && _data != null && i < _data.Kpis.Count) OpenKpi(_data.Kpis[i].Name);
        }

        /// <summary>
        /// Opens the list behind a tile with the period on screen (the click, and checks): customers in New or Active, the
        /// period's repeat buyers, Converted inquiries, complaints open first, feedback lowest first, the At risk list, or
        /// the actions given an outcome. Returns the list shown, or null when this role or plan has none.
        /// </summary>
        public ViewBase OpenKpi(string kpi)
        {
            var shell = MainShellForm.Current;
            if (shell == null || _data == null || !CanOpen(kpi)) return null;
            var from = _data.From.Date;
            var to = _data.To.Date;
            switch (kpi)
            {
                case "Active customers":
                case "Repeat customer rate":
                    var customers = shell.Open(Feature.Customers) as Aperture_CRM.Views.Shared.CustomerManagement.ManageCustomers.ManageCustomersView;
                    if (kpi == "Active customers") customers?.ShowSegments("New,Active", "New or Active");
                    else customers?.ShowRepeatBuyers(from, to);
                    return customers;
                case "Inquiry conversion":
                case "Complaint resolution":
                case "Average rating":
                    var log = shell.Open(Feature.Interactions) as Aperture_CRM.Views.Shared.CustomerManagement.LogCustomerInteraction.LogCustomerInteractionView;
                    if (kpi == "Inquiry conversion") log?.ShowKpi("Inquiry", "Converted", from, to);
                    else if (kpi == "Complaint resolution") log?.ShowKpi("Complaint", null, from, to, "status", "asc");   // In progress, Open, then Resolved
                    else log?.ShowKpi("Feedback", null, from, to, "rating", "asc");
                    return log;
                case "At-risk customers":
                case "Retention success":
                    var retention = shell.Open(Feature.Retention) as Aperture_CRM.Views.Manager.ReportsAndAnalytics.ManageRetentionActions.ManageRetentionActionsView;
                    if (retention == null) return null;
                    if (kpi == "At-risk customers") { retention.ShowTab("At risk"); retention.AtRisk.ShowSegment("At risk"); return retention.AtRisk; }
                    retention.ShowTab("Actions");
                    retention.Actions.ShowOutcomes(from, to);
                    return retention.Actions;
                default: return null;
            }
        }

        /// <summary>The screen a graph's "View records" opens.</summary>
        public static Feature GraphFeature(int graph) =>
            graph == 1 ? Feature.Transactions : graph == 4 || graph == 6 ? Feature.Retention : Feature.Interactions;

        /// <summary>The signed-in role and plan have the graph's list.</summary>
        public static bool CanOpenGraph(int graph) => Features.Has(GraphFeature(graph));

        /// <summary>
        /// A card's "View records": the whole graph's records for the period on screen, in the list they belong to. The
        /// period's receipts (1), inquiries (2), complaints (3 and 5), the actions given an outcome (4), and who is at risk
        /// or lost (6). Returns the list shown, or null when this role or plan has none.
        /// </summary>
        public ViewBase OpenGraph(int graph)
        {
            var shell = MainShellForm.Current;
            if (shell == null || _data == null || !CanOpenGraph(graph)) return null;
            var from = _data.From.Date;
            var to = _data.To.Date;
            switch (graph)
            {
                case 1:
                    var sales = shell.Open(Feature.Transactions) as Aperture_CRM.Views.Shared.CustomerManagement.RecordCustomerTransaction.RecordCustomerTransactionView;
                    sales?.ShowRange(from, to);
                    return sales;
                case 2:
                case 3:
                case 5:
                    var log = shell.Open(Feature.Interactions) as Aperture_CRM.Views.Shared.CustomerManagement.LogCustomerInteraction.LogCustomerInteractionView;
                    log?.ShowFiltered(graph == 2 ? "Inquiry" : "Complaint", from, to);
                    return log;
                default:
                    var retention = shell.Open(Feature.Retention) as Aperture_CRM.Views.Manager.ReportsAndAnalytics.ManageRetentionActions.ManageRetentionActionsView;
                    if (retention == null) return null;
                    if (graph == 4) { retention.ShowTab("Actions"); retention.Actions.ShowOutcomes(from, to); return retention.Actions; }
                    retention.ShowTab("At risk");
                    retention.AtRisk.ShowSegment("Both");
                    return retention.AtRisk;
            }
        }

        /// <summary>What the tiles' changes compare with, for the period row.</summary>
        public static string Previous(string period)
        {
            switch (period)
            {
                case "Last 30 days": return "the previous 30 days";
                case "Last 3 months": return "the previous 3 months";
                case "Last 12 months": return "the previous 12 months";
                default: return "the same number of days before";
            }
        }

        // ---------------- the cards' texts (Revisions R3; R5 adds the chart type) ----------------
        private Label[] Types => new[] { lblChart1Type, lblChart2Type, lblChart3Type, lblChart4Type, lblChart5Type, lblChart6Type };

        /// <summary>A card's chart-type label (for checks): "Stacked area", "Doughnut"…</summary>
        public string ChartTypeLabel(int graph) => Types[graph - 1].Text;

        private void ShowNotes(BiSummary d)
        {
            for (var i = 0; i < 6 && i < d.Graphs.Notes.Count; i++)
            {
                var note = d.Graphs.Notes[i];
                Titles[i].Text = note.Title;
                Types[i].Text = BiChartKit.TypeLabel(note.ChartType);
                Types[i].Visible = false;   // no chart-type pill on the card (the text stays for checks)
                Descriptions[i].Text = Summaries[i];
                InfoFor(i).TipText = note.Description + "\n\n" + note.HowToRead;
                Insights[i].Text = "Insight · " + note.Insight;
                FitCard(i + 1);
            }
            for (var i = 0; i < _kpiEvidenceBtns.Length && i < d.Kpis.Count; i++)
            {
                var btn = _kpiEvidenceBtns[i];
                if (btn == null) continue;
                var ev = d.Kpis[i].Evidence;
                btn.Text = ev != null && ev.LowSample ? "⚠ ⓘ" : "ⓘ";
                btn.ForeColor = ev != null && ev.LowSample ? System.Drawing.Color.FromArgb(180, 83, 9) : Tokens.Muted;
                btn.Location = new System.Drawing.Point(Math.Max(4, Tiles[i].ClientSize.Width - btn.PreferredWidth - 8), Math.Max(4, Tiles[i].ClientSize.Height - btn.PreferredHeight - 8));
            }
        }

        /// <summary>
        /// One short summary line under each graph's title (the longer "what it shows, how to read it" text is in the ⓘ
        /// popover), so the graph starts near the top of its card. In the order of the API's six graphs.
        /// </summary>
        private static readonly string[] Summaries =
        {
            "Returning and new customers per month",
            "Inquiries by product category",
            "Complaints by type",
            "Retention outcomes by action type",
            "Average days to resolve, by month logged",
            "At-risk and lost customers by spend and recency",
        };

        private readonly InfoTip[] _infos = new InfoTip[6];

        /// <summary>The ⓘ beside a graph's title (made once, on the title label).</summary>
        private InfoTip InfoFor(int i)
        {
            if (_infos[i] != null) return _infos[i];
            var tip = new InfoTip { Name = $"infChart{i + 1}", AccessibleName = "About this graph: " + Titles[i].Text };
            Titles[i].Controls.Add(tip);
            return _infos[i] = tip;
        }

        /// <summary>
        /// The card's header: a one-line title with its ⓘ 6 px after the text, one 11 px muted summary line, then the graph.
        /// The Insight line under the graph is as tall as its text (at most 4 lines).
        /// </summary>
        private void FitCard(int graph)
        {
            var i = graph - 1;
            var desc = Descriptions[i];
            var insight = Insights[i];
            var title = Titles[i];
            const TextFormatFlags wrap = TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix;
            int px(float v) => UiTheme.Px(this, v);
            if (title.Width > 0)
            {
                var info = InfoFor(i);
                var icon = px(14);
                var gap = px(6);
                title.AutoEllipsis = true;
                title.Padding = new Padding(0, 0, icon + gap, 0);
                var titleLine = TextRenderer.MeasureText("Ag", title.Font, new System.Drawing.Size(10000, 0), TextFormatFlags.NoPrefix).Height;
                title.Height = titleLine + px(Tokens.S1);
                var textW = TextRenderer.MeasureText(title.Text, title.Font, new System.Drawing.Size(10000, 0), TextFormatFlags.NoPrefix).Width;
                info.Size = new System.Drawing.Size(icon, icon);
                info.Location = new System.Drawing.Point(Math.Min(textW, title.Width - icon - gap) + gap, (titleLine - icon) / 2 + px(1));
                info.AccessibleName = "About this graph: " + title.Text;
            }
            if (desc.Width > 0)
            {
                desc.Font = UiTheme.Font(Tokens.Caption, this);
                desc.ForeColor = Tokens.Muted;
                desc.AutoEllipsis = true;
                desc.Height = TextRenderer.MeasureText("Ag", desc.Font).Height + px(Tokens.S2);
            }
            var room = insight.Width - insight.Padding.Horizontal;
            if (room <= 0) return;
            var line = TextRenderer.MeasureText("Ag", insight.Font, new System.Drawing.Size(room, 0), wrap).Height;
            var text = TextRenderer.MeasureText(insight.Text, insight.Font, new System.Drawing.Size(room, 0), wrap).Height;
            insight.AutoEllipsis = text > line * 4;
            var records = _records[i]?.Parent;
            Foots[i].Height = Math.Min(text, line * 4) + insight.Padding.Vertical + Foots[i].Padding.Top + (records != null && records.Visible ? records.Height : 0);
        }

        // ---------------- the 6 graphs (Revisions R5: six kinds of chart, drawn by Shared\BiChartKit.cs as in the BI PDF) ----------------
        private List<Slice> _slices = new List<Slice>();
        private List<Dot> _dots = new List<Dot>();
        private List<BandStripe> _stripes = new List<BandStripe>();

        private void DrawGraphs(BiSummary d)
        {
            var g = d.Graphs;
            var c = ChartTheme.ChartPalette;

            // Graph 1, stacked area: returning customers' receipts below (amber), new customers' on top (sand), all receipts as the top edge
            Reset(plot1);
            BiChartKit.DrawStackedArea(plot1.Plot, c, g.ReturningVsNew.Select(m => (double)m.Returning).ToArray(), g.ReturningVsNew.Select(m => (double)m.New).ToArray());
            ChartTheme.StyleChart(plot1);
            MonthAxis(plot1, g.ReturningVsNew.Select(m => m.Month), d.To);
            MarkPartialMonth(plot1, g.ReturningVsNew.Select(m => m.Month).ToList(), d.To, c);
            plot1.Refresh();

            // Graph 2, doughnut: at most six slices (the smallest as "Other"), the total in the middle
            Reset(plot2);
            _slices = GraphParts.Slices(g);
            BiChartKit.DrawDoughnut(plot2.Plot, c, _slices, g.InquiryTopics.Sum(t => t.Count).ToString("N0", En), "inquiries");
            ChartTheme.StyleChart(plot2, axes: false);
            plot2.Plot.Axes.Frameless();
            plot2.Plot.HideGrid();
            plot2.Refresh();

            // Graph 3, horizontal bar: the only bar chart; largest on top in red, each with its count and share
            Reset(plot3);
            var all3 = g.ComplaintTypes.Sum(x => x.Count);
            var labels3 = g.ComplaintTypes.Select(x => TwoLines(x.Label)).ToList();
            var texts3 = g.ComplaintTypes.Select(x => $"{x.Count} · {(all3 == 0 ? 0 : Math.Round(100.0 * x.Count / all3)).ToString("0", En)}%").ToList();
            BiChartKit.DrawHBars(plot3.Plot, c, labels3, g.ComplaintTypes.Select(x => (double)x.Count).ToArray(), texts3, BarRoom(plot3, labels3, texts3));
            ChartTheme.StyleChart(plot3);
            NoGrid(plot3);
            plot3.Plot.Axes.Bottom.IsVisible = false;
            plot3.Refresh();

            // Graph 4, heatmap: action types by outcome, each cell shaded by its share of the row; Success on the right
            Reset(plot4);
            BiChartKit.DrawHeatmap(plot4.Plot, c, g.RetentionOutcomes.Select(r => TwoLines(r.Label)).ToList(), g.RetentionOutcomes.Select(r => r.Retained).ToArray(),
                g.RetentionOutcomes.Select(r => r.NoResponse).ToArray(), g.RetentionOutcomes.Select(r => r.Lost).ToArray());
            ChartTheme.StyleChart(plot4);
            NoGrid(plot4);
            plot4.Plot.Axes.Bottom.IsVisible = false;
            plot4.Refresh();

            // Graph 5, line: average days per month, the time limit dashed, months over it red
            Reset(plot5);
            BiChartKit.DrawLine(plot5.Plot, c, g.ResolutionSpeed.Select(m => m.Average == null ? (double?)null : (double)m.Average.Value).ToArray(),
                g.ComplaintTimeLimitDays, $"limit {g.ComplaintTimeLimitDays} days");
            ChartTheme.StyleChart(plot5);
            MonthAxis(plot5, g.ResolutionSpeed.Select(m => m.Month), d.To);
            MarkPartialMonth(plot5, g.ResolutionSpeed.Select(m => m.Month).ToList(), d.To, c);
            plot5.Refresh();

            // Graph 6, scatter: one dot per customer at risk or lost, by days away and lifetime value, on the value bands' stripes
            Reset(plot6);
            _dots = GraphParts.Dots(g);
            _stripes = GraphParts.Stripes(g);
            BiChartKit.DrawScatter(plot6.Plot, c, _dots, _stripes);
            ChartTheme.StyleChart(plot6);
            plot6.Refresh();
        }

        /// <summary>A long label on two lines, split at the space nearest its middle ("Sensor cleaning\nreminder"); short ones stay as they are.</summary>
        public static string TwoLines(string label, int longest = 16)
        {
            if (string.IsNullOrEmpty(label) || label.Length <= longest || label.Contains("\n")) return label;
            var middle = label.Length / 2;
            var best = -1;
            for (var i = 0; i < label.Length; i++)
                if (label[i] == ' ' && (best < 0 || Math.Abs(i - middle) < Math.Abs(best - middle))) best = i;
            return best < 0 ? label : label.Substring(0, best) + "\n" + label.Substring(best + 1);
        }

        /// <summary>How far past the longest bar the axis goes, so its value fits: the value's width against the bars' width (the plot less the row labels).</summary>
        private static double BarRoom(FormsPlot p, IList<string> labels, IList<string> texts)
        {
            var s = p.DeviceDpi / 96.0;
            var labelChars = labels.Count == 0 ? 0 : labels.Max(l => l.Split('\n').Max(x => x.Length));
            var bars = Math.Max(60, p.Width - (labelChars * 6.6 + 28) * s);
            var value = ((texts.Count == 0 ? 0 : texts.Max(t => t.Length)) * 7.2 + 12) * s;
            return Math.Max(1.12, bars / Math.Max(30, bars - value));
        }

        private static void Reset(FormsPlot p)
        {
            p.Plot.Clear();
            p.Plot.Axes.Rules.Clear();
            p.Plot.Axes.Bottom.TickGenerator = new ScottPlot.TickGenerators.NumericAutomatic();
            p.Plot.Axes.Left.TickGenerator = new ScottPlot.TickGenerators.NumericAutomatic();
            p.Plot.Axes.Bottom.IsVisible = true;
            p.Plot.Axes.Top.IsVisible = false;
            p.Plot.Legend.ManualItems.Clear();
            p.Plot.HideLegend();
        }

        /// <summary>Bars and cells: no grid lines across the rows.</summary>
        private static void NoGrid(FormsPlot p)
        {
            p.Plot.Grid.YAxisStyle.MajorLineStyle.Width = 0;
            p.Plot.Grid.XAxisStyle.MajorLineStyle.Width = 0;
        }

        /// <summary>Month labels: at most about 7, fewer in a narrow card (one per 64 px), evenly spaced from the first month.</summary>
        private static void MonthAxis(FormsPlot p, IEnumerable<string> months, DateTime? partialTo = null)
        {
            var room = Math.Max(3, Math.Min(7, p.Width / Math.Max(1, UiTheme.Px(p, 64))));
            var list = months.ToList();
            var (positions, _) = BiChartKit.MonthTicks(list, room);
            var labels = MonthLabels(list, positions);
            if (partialTo is DateTime to && PartialMonth(list, to))
            {
                // the last month is cut short: its tick says how far it goes ("Dec 1–12"), so a low last point reads as unfinished
                var last = list.Count - 1;
                var ticks = positions.ToList();
                var names = labels.ToList();
                var step = ticks.Count > 1 ? ticks[1] - ticks[0] : 1;
                if (ticks.Last() != last)
                {
                    if (last - ticks.Last() < step * 0.75 && ticks.Count > 1) { ticks.RemoveAt(ticks.Count - 1); names.RemoveAt(names.Count - 1); }
                    ticks.Add(last);
                    names.Add("");
                }
                var before = ticks.Count > 1 ? DateTime.ParseExact(list[(int)ticks[ticks.Count - 2]] + "-01", "yyyy-MM-dd", En).Year : -1;
                names[names.Count - 1] = $"{to:MMM} 1–{to.Day}" + (to.Year != before ? $" {to:yyyy}" : "");
                positions = ticks.ToArray();
                labels = names.ToArray();
            }
            p.Plot.Axes.Bottom.TickGenerator = new ScottPlot.TickGenerators.NumericManual(positions, labels);
        }

        /// <summary>
        /// The month ticks' labels: the first one and the first of each new year with the year ("Dec 2025", "Feb", "Apr", "Jan 2026"),
        /// the others the month alone.
        /// </summary>
        public static string[] MonthLabels(IList<string> yyyyMM, IList<double> positions)
        {
            var labels = new string[positions.Count];
            var year = -1;
            for (var k = 0; k < positions.Count; k++)
            {
                var d = DateTime.ParseExact(yyyyMM[(int)positions[k]] + "-01", "yyyy-MM-dd", En);
                labels[k] = d.Year != year ? d.ToString("MMM yyyy", En) : d.ToString("MMM", En);
                year = d.Year;
            }
            return labels;
        }

        /// <summary>The last month is cut short when the period ends before that month does (this month, so far).</summary>
        public static bool PartialMonth(IList<string> yyyyMM, DateTime to) =>
            yyyyMM.Count > 0 && yyyyMM[yyyyMM.Count - 1] == to.ToString("yyyy-MM", En) && to.Day < DateTime.DaysInMonth(to.Year, to.Month);

        /// <summary>Graphs 1 and 5: a light band behind a partial last month (its tick reads "Dec 1–12").</summary>
        private static void MarkPartialMonth(FormsPlot p, IList<string> yyyyMM, DateTime to, ChartColors c)
        {
            if (!PartialMonth(yyyyMM, to)) return;
            var last = yyyyMM.Count - 1;
            var band = p.Plot.Add.HorizontalSpan(last - 0.5, last + 0.5);
            band.FillStyle.Color = c.Grey.WithAlpha(0.14);
            band.LineStyle.Width = 0;
            p.Plot.MoveToBack(band);
            // a little room past the last point: the band shows the month isn't over, and the "Dec 1–12" tick isn't cut off
            var limits = p.Plot.Axes.GetLimits();
            p.Plot.Axes.SetLimitsX(limits.Left, last + 0.45);
        }

        // ---------------- hover: the card with the exact value (Revisions R3; R5: found per chart type) ----------------
        /// <summary>The part of a graph under a mouse point on its plot, or null.</summary>
        public GraphPart PartAt(int graph, System.Drawing.Point mouse)
        {
            if (_data == null) return null;
            var p = Plots[graph - 1];
            var c = ToCoordinates(p, mouse);
            return c == null ? null : GraphParts.Hit(_data.Graphs, graph, c.Value.X, c.Value.Y, (x, y) => PixelOf(p, x, y),
                new System.Drawing.PointF(mouse.X, mouse.Y), UiTheme.Px(p, 12), UiTheme.Px(p, 10));
        }

        /// <summary>Data units to the control's pixels (the chart's last drawn size against the control's size gives the scale).</summary>
        private static System.Drawing.PointF PixelOf(FormsPlot p, double x, double y)
        {
            var px = p.Plot.GetPixel(new ScottPlot.Coordinates(x, y));
            var figure = p.Plot.RenderManager.LastRender.FigureRect;
            var k = figure.Width <= 0 ? 1 : p.Width / figure.Width;
            return new System.Drawing.PointF((float)(px.X * k), (float)(px.Y * k));
        }

        /// <summary>Where a part sits on its plot, in mouse pixels: inside its band, slice, bar, cell, marker or dot; for a value band, a spot on its stripe away from every dot (for checks).</summary>
        public System.Drawing.Point PointOf(GraphPart part)
        {
            var g = _data.Graphs;
            var p = Plots[part.Graph - 1];
            double x, y;
            switch (part.Graph)
            {
                case 1:
                {
                    var i = g.ReturningVsNew.FindIndex(m => part.Key.StartsWith(m.Month + ":"));
                    var m = g.ReturningVsNew[i];
                    x = i;
                    y = part.Key.EndsWith(":new") ? m.Returning + m.New / 2.0 : part.Key.EndsWith(":returning") ? m.Returning / 2.0 : m.Total * 1.06 + 0.5;
                    break;
                }
                case 2:
                {
                    var centre = BiChartKit.SliceCentre(_slices, _slices.FindIndex(s => s.Key == part.Key));
                    x = centre.X;
                    y = centre.Y;
                    break;
                }
                case 4:
                {
                    var row = g.RetentionOutcomes.FindIndex(r => part.Key.StartsWith(r.ActionTypeId.ToString(En) + ":"));
                    x = Array.IndexOf(BiChartKit.OutcomeColumns, part.Label.Substring(part.Label.LastIndexOf("· ", StringComparison.Ordinal) + 2));
                    y = g.RetentionOutcomes.Count - 1 - row;
                    break;
                }
                case 5:
                {
                    var i = g.ResolutionSpeed.FindIndex(m => m.Month == part.Key);
                    x = i;
                    y = (double)(g.ResolutionSpeed[i].Average ?? 0);
                    break;
                }
                case 6 when part.CustomerId > 0:
                {
                    var dot = _dots.First(d => d.Id == part.CustomerId);
                    x = dot.Days;
                    y = dot.Value;
                    break;
                }
                case 6:
                {
                    // the stripe's middle, at the spot furthest from any dot (so the click is the band's, not a customer's)
                    var stripe = _stripes.First(s => s.Key == part.Key);
                    var limits = p.Plot.Axes.GetLimits();
                    var top = Math.Min(stripe.Max, limits.Top);
                    y = (stripe.Min + top) / 2;
                    var dots = _dots.Select(d => PixelOf(p, d.Days, d.Value)).ToList();
                    var bestX = limits.Left;
                    var bestGap = -1.0;
                    for (var k = 1; k < 60; k++)
                    {
                        var cx = limits.Left + (limits.Right - limits.Left) * k / 60.0;
                        var at = PixelOf(p, cx, y);
                        var gap = dots.Count == 0 ? double.MaxValue : dots.Min(d => Math.Sqrt((d.X - at.X) * (d.X - at.X) + (d.Y - at.Y) * (d.Y - at.Y)));
                        if (gap > bestGap) { bestGap = gap; bestX = cx; }
                    }
                    x = bestX;
                    break;
                }
                default:
                {
                    var i = g.ComplaintTypes.FindIndex(r => (r.Id ?? 0).ToString(En) == part.Key);
                    x = g.ComplaintTypes[i].Count / 2.0;
                    y = g.ComplaintTypes.Count - 1 - i;
                    break;
                }
            }
            var pixel = PixelOf(p, x, y);
            return new System.Drawing.Point((int)Math.Round(pixel.X), (int)Math.Round(pixel.Y));
        }

        private void plot_MouseMove(object sender, MouseEventArgs e)
        {
            var p = (FormsPlot)sender;
            var part = PartAt(Array.IndexOf(Plots, p) + 1, e.Location);
            p.Cursor = part == null ? Cursors.Default : Cursors.Hand;
            if (part == null) { ChartTheme.HideChartTip(p); return; }
            ChartTheme.ShowChartTip(p, e.Location, part.Label, part.Value, part.Context, part.Meaning);
        }

        private void plot_MouseLeave(object sender, EventArgs e) => ChartTheme.HideChartTip((Control)sender);

        /// <summary>The graph a mouse event belongs to: the FormsPlot itself, or the SKControl inside it (it fills the plot, so its points are the plot's).</summary>
        private static FormsPlot PlotFrom(object sender) => sender as FormsPlot ?? ((Control)sender).Parent as FormsPlot;

        // ---------------- click: the graph detail panel, or a scatter dot's customer (Revisions R3, R5) ----------------
        private void plot_MouseClick(object sender, MouseEventArgs e)
        {
            if (_data == null || e.Button != MouseButtons.Left) return;
            var plot = PlotFrom(sender);
            var graph = Array.IndexOf(Plots, plot) + 1;
            if (graph == 0) return;
            var part = PartAt(graph, e.Location);
            if (part == null) return;
            ChartTheme.HideChartTip(plot);
            if (part.CustomerId > 0) OpenCustomer(part);
            else OpenDetail(part);
        }

        /// <summary>Opens the graph detail panel for one part (the click, and checks).</summary>
        public GraphDetailPanel OpenDetail(GraphPart part)
        {
            var shell = MainShellForm.Current;
            if (shell == null || _data == null) return null;
            var note = _data.Graphs.Notes.FirstOrDefault(n => n.Number == part.Graph);
            var panel = new GraphDetailPanel(part, note, _data.From, _data.To);
            shell.OpenPanel(panel);
            return panel;
        }

        /// <summary>A scatter dot opens that customer's panel directly (Revisions R5; the click, and checks).</summary>
        public CustomerPanel OpenCustomer(GraphPart part)
        {
            var shell = MainShellForm.Current;
            if (shell == null || part.CustomerId <= 0) return null;
            var panel = new CustomerPanel(part.CustomerId);
            shell.OpenPanel(panel);
            return panel;
        }

        /// <summary>
        /// A mouse point in data units. The chart's last drawn size against the control's size gives the scale, so this is right
        /// at any Windows scaling. Null until the chart has been drawn.
        /// </summary>
        public static ScottPlot.Coordinates? ToCoordinates(FormsPlot p, System.Drawing.Point mouse)
        {
            var figure = p.Plot.RenderManager.LastRender.FigureRect;
            if (figure.Width <= 0 || figure.Height <= 0) return null;
            var k = p.Width / figure.Width;
            return p.Plot.GetCoordinates(new ScottPlot.Pixel(mouse.X / k, mouse.Y / k));
        }

        private void btnExport_Click(object sender, EventArgs e)
        {
            var reports = MainShellForm.Current?.Open(Feature.Reports) as GeneratePdfReportView;
            reports?.PickBi(Range());
        }
    }
}
