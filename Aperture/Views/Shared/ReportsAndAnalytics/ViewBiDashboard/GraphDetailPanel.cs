using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using Aperture_CRM.Services;
using Aperture_CRM.Themes;
using Aperture_CRM.Views.Shared.Base;
using Aperture_CRM.Views.Shared.Components;
using Aperture_CRM.Views.Shared;
using Aperture_CRM.Models.AdminClient.StoreAdministration;
using Aperture_CRM.Models.Manager.ReportsAndAnalytics;
using Aperture_CRM.Models.Shared.Auth;
using Aperture_CRM.Models.Shared.Common;
using Aperture_CRM.Models.Shared.CustomerManagement;
using Aperture_CRM.Models.Shared.FollowUps;
using Aperture_CRM.Models.Shared.Home;
using Aperture_CRM.Models.Shared.MessageStaff;
using Aperture_CRM.Models.Shared.ReportsAndAnalytics;
using Aperture_CRM.Models.Shared.Sync;
using Aperture_CRM.Models.SuperAdmin.PlatformAdministration;
using Aperture_CRM.Views.Manager.ReportsAndAnalytics.ManageRetentionActions;
using Aperture_CRM.Views.Shared.CustomerManagement.LogCustomerInteraction;
using Aperture_CRM.Views.Shared.CustomerManagement.ManageCustomers;
using Aperture_CRM.Views.Shared.CustomerManagement.RecordCustomerTransaction;

namespace Aperture_CRM.Views.Shared.ReportsAndAnalytics.ViewBiDashboard
{
    /// <summary>
    /// The graph detail panel (Revisions R3), opened by clicking a part of a dashboard graph. 560 px wide because it holds a table.
    /// Header: the graph's question, then the part and its number ("Delay · 44 complaints"). Where this comes from: the table
    /// and the rule in plain words, from the API, matching its query. The records counted: exactly the rows behind the number,
    /// paged; each opens its own panel (customer, sale, inquiry, complaint or action) with a Back button to this one. What
    /// this suggests: the graph's insight and suggestions. Log retention action (Managers) opens Log action with Based on =
    /// this graph and the customers behind the number to pick from; Open full list opens the matching list, filtered.
    /// </summary>
    public partial class GraphDetailPanel : SidePanelBase, IListHost
    {
        private readonly ViewBiDashboardClient _client = new ViewBiDashboardClient();

        private static readonly CultureInfo En = CultureInfo.InvariantCulture;
        private readonly GraphPart _part;
        private readonly BiGraphNote _note;
        private readonly DateTime _from, _to;
        private int _page;
        private int _size = Tokens.PageSizeDefault;
        private BiRecordsPage _records;

        public GraphDetailPanel() : this(null, null, DateTime.Today, DateTime.Today) { }

        /// <param name="part">The clicked part: its key for GET /bi/graphs/{n}/records and the number the list must match.</param>
        /// <param name="note">The graph's description, insight and suggestions from GET /bi/summary.</param>
        public GraphDetailPanel(GraphPart part, BiGraphNote note, DateTime from, DateTime to, int page = 1)
        {
            InitializeComponent();
            _part = part;
            _note = note;
            _from = from;
            _to = to;
            _page = Math.Max(1, page);
        }

        protected override int PanelWidth => Tokens.WSidePanelWide;

        /// <summary>The records page on screen (for checks).</summary>
        public BiRecordsPage Records => _records;

        /// <summary>The part this panel shows (for checks).</summary>
        public GraphPart Part => _part;

        /// <summary>What the panel says (for checks): header, where this comes from, insight, suggestions.</summary>
        public (string Title, string Subtitle, string Source, string Insight, string Suggestions) Texts =>
            (lblTitle.Text, lblSubtitle.Text, lblSource.Text, lblInsight.Text, lblSuggestions.Text);

        protected override async Task OnLoadDataAsync()
        {
            if (_part == null) return;
            SetViewOnly();
            SetHeader(_note?.Title ?? $"Graph {_part.Graph}", null, _part.Header);
            btnLogAction.Visible = _client.CanLogAction;   // a manager logs retention actions (UC-07)
            lblInsight.Text = _note?.Insight ?? "";
            lblSuggestions.Text = _note == null ? "" : string.Join("\n", _note.Suggestions.Select(t => "•  " + t));
            lblSource.Text = "Loading…";
            Relayout();
            await LoadPageAsync();
        }

        private async Task LoadPageAsync()
        {
            UiTheme.SetLoading(dgvRecords, true);
            Pager.UpdatePager(flpPager, _page, _size, _records?.Total ?? 0, loading: true);
            try
            {
                var page = await _client.RecordsAsync(_part, _from, _to, _page, _size);
                if (IsDisposed) return;
                _records = page;
                lblSource.Text = page.SourceText;
                lblCount.Text = page.Total == _part.Count
                    ? $"{GraphParts.Plural(page.Total, "record", "records")} · matches the graph"
                    : $"{GraphParts.Plural(page.Total, "record", "records")} · the graph shows {_part.Count}";   // the data changed since the graph loaded
                ShowRows(page);
            }
            finally
            {
                if (!IsDisposed)
                {
                    UiTheme.SetLoading(dgvRecords, false);
                    Pager.UpdatePager(flpPager, _page, _size, _records?.Total ?? 0, loading: false);
                    Relayout();
                }
            }
        }

        /// <summary>The columns follow what the records are.</summary>
        private void ShowRows(BiRecordsPage page)
        {
            var rows = _client.RecordRows(page);
            switch (page.Kind)
            {
                case "sale":
                    dgvRecords.ShowRows(rows, new Col(nameof(GraphRecordRow.Date), "Date", weight: 70), new Col(nameof(GraphRecordRow.Ref), "OR number", weight: 78),
                        new Col(nameof(GraphRecordRow.Customer), "Customer", weight: 132), new Col(nameof(GraphRecordRow.Detail), "Items", weight: 140),
                        new Col(nameof(GraphRecordRow.Amount), "Total", UiBinding.Money, 98));
                    break;
                case "inquiry":
                    dgvRecords.ShowRows(rows, new Col(nameof(GraphRecordRow.Date), "Logged", weight: 70), new Col(nameof(GraphRecordRow.Customer), "Customer", weight: 132),
                        new Col(nameof(GraphRecordRow.Detail), "Subject", weight: 150), new Col(nameof(GraphRecordRow.Ref), "Product", weight: 100),
                        new Col(nameof(GraphRecordRow.Status), "Status", weight: 92));
                    break;
                case "complaint" when page.Graph == 5:
                    dgvRecords.ShowRows(rows, new Col(nameof(GraphRecordRow.Date), "Logged", weight: 70), new Col(nameof(GraphRecordRow.Customer), "Customer", weight: 132),
                        new Col(nameof(GraphRecordRow.Ref), "Type", weight: 100), new Col(nameof(GraphRecordRow.Detail), "Details", weight: 140),
                        new Col(nameof(GraphRecordRow.Days), "Days", weight: 52));
                    break;
                case "complaint":
                    dgvRecords.ShowRows(rows, new Col(nameof(GraphRecordRow.Date), "Logged", weight: 70), new Col(nameof(GraphRecordRow.Customer), "Customer", weight: 132),
                        new Col(nameof(GraphRecordRow.Detail), "Details", weight: 128), new Col(nameof(GraphRecordRow.Ref), "Priority", weight: 76),
                        new Col(nameof(GraphRecordRow.Status), "Status", weight: 96));
                    break;
                case "action":
                    dgvRecords.ShowRows(rows, new Col(nameof(GraphRecordRow.Date), "Outcome on", weight: 84), new Col(nameof(GraphRecordRow.Customer), "Customer", weight: 132),
                        new Col(nameof(GraphRecordRow.Detail), "Why this action", weight: 180), new Col(nameof(GraphRecordRow.Status), "Outcome", weight: 104));
                    break;
                default:   // customer
                    dgvRecords.ShowRows(rows, new Col(nameof(GraphRecordRow.Customer), "Customer", weight: 132), new Col(nameof(GraphRecordRow.Amount), "Lifetime value", UiBinding.Money, 108),
                        new Col(nameof(GraphRecordRow.Date), "Last sale", weight: 76), new Col(nameof(GraphRecordRow.Detail), "Why at risk", weight: 128),
                        new Col(nameof(GraphRecordRow.Status), "Segment", weight: 86));
                    break;
            }
        }

        /// <summary>Each block as tall as its text; the grid as tall as its rows.</summary>
        private void Relayout()
        {
            int px(float v) => UiTheme.Px(this, v);
            const TextFormatFlags wrap = TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix;
            int Tall(Label l) => Math.Max(px(17), TextRenderer.MeasureText(l.Text.Length == 0 ? " " : l.Text, l.Font, new System.Drawing.Size(l.Width, 0), wrap).Height);
            pnlBody.AutoScrollPosition = new System.Drawing.Point(0, 0);
            // the body's controls are anchored while the base panel is still 440 px wide, so they would stretch past the 560 px
            // panel's edge: every block is set to the body's width (less its scroll bar) here
            var left = px(Tokens.PanelPadX);
            // room for the scroll bar even before it shows (VerticalScroll.Visible can lag behind the client width, so compare widths)
            int Room() => pnlBody.ClientSize.Width - left * 2
                          - (pnlBody.Width - pnlBody.ClientSize.Width >= SystemInformation.VerticalScrollBarWidth - 1 ? 0 : SystemInformation.VerticalScrollBarWidth);
            var width = Room();
            foreach (Control c in new Control[] { lblSource, dgvRecords, flpPager, lblInsight, lblSuggestions }) { c.Left = left; c.Width = width; }
            lblCount.Left = left + width - lblCount.Width;
            var y = px(Tokens.PanelPadTop);
            lblSecSource.Top = y; y = lblSecSource.Bottom + px(6);
            lblSource.Top = y; lblSource.Height = Tall(lblSource); y = lblSource.Bottom + px(18);
            lblSecRecords.Top = y; lblCount.Top = y + (lblSecRecords.Height - lblCount.Height) / 2; y = lblSecRecords.Bottom + px(8);
            // the grid is as tall as its page (up to 25 rows): the panel scrolls, not a grid inside it
            var shown = Math.Max(1, dgvRecords.Rows.Count);
            dgvRecords.Top = y;
            dgvRecords.Height = dgvRecords.ColumnHeadersHeight + shown * dgvRecords.RowTemplate.Height + px(2);
            y = dgvRecords.Bottom + px(2);
            flpPager.Top = y; y = flpPager.Bottom + px(16);
            lblSecSuggest.Top = y; y = lblSecSuggest.Bottom + px(6);
            lblInsight.Top = y; lblInsight.Height = Tall(lblInsight); y = lblInsight.Bottom + px(8);
            lblSuggestions.Top = y; lblSuggestions.Height = Tall(lblSuggestions);
            // the scroll bar appeared (or went) with this layout: once more, at the body's real width
            var real = Room();
            if (real != width && !_relaying)
            {
                _relaying = true;
                try { Relayout(); } finally { _relaying = false; }
            }
        }

        private bool _relaying;

        // ---------------- a row opens its own panel, with Back to this one ----------------
        private void dgvRecords_CellClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0 || !(dgvRecords.Rows[e.RowIndex].DataBoundItem is GraphRecordRow row)) return;
            var next = PanelFor(row.Source);
            if (next == null) return;
            next.BackTo = Back;
            next.BackText = "Back to graph";
            SwitchTo(next);
        }

        /// <summary>The panel a record opens in (for checks too).</summary>
        public SidePanelBase PanelFor(BiRecord r)
        {
            switch (_records?.Kind)
            {
                case "sale": return new SalePanel(r.Ref);
                case "inquiry": return new InteractionPanel(InteractionPanel.Inquiry, r.Id);
                case "complaint": return new InteractionPanel(InteractionPanel.Complaint, r.Id);
                case "action": return new ActionPanel(r.Id);
                case "customer": return new CustomerPanel(r.Id);
                default: return null;
            }
        }

        private SidePanelBase Back() => new GraphDetailPanel(_part, _note, _from, _to, _page);

        // ---------------- Log retention action ----------------
        private async void btnLogAction_Click(object sender, EventArgs e)
        {
            btnLogAction.Enabled = false;
            try
            {
                var next = new LogActionPanel(await CustomersAsync(), $"Graph {_part.Graph}", _part.Header)
                {
                    BackTo = Back, BackText = "Back to graph"
                };
                SwitchTo(next);
            }
            catch (ApiException ex) { Fail(ex.Message); }
            finally { if (!IsDisposed) btnLogAction.Enabled = true; }
        }

        /// <summary>The customers behind the number, in the list's order, each once (every page, not just the one on screen).</summary>
        public Task<List<CustomerChoice>> CustomersAsync() => _client.CustomersAsync(_part, _from, _to);

        // ---------------- Open full list: the existing list, filtered ----------------
        private void btnFullList_Click(object sender, EventArgs e)
        {
            var shell = MainShellForm.Current;
            if (shell == null || _part == null) return;
            var (part, from, to) = (_part, _from, _to);
            ClosePanel();
            // a month's part: that month, inside the period
            DateTime monthFrom = from, monthTo = to;
            if (part.Graph == 1 || part.Graph == 5)
            {
                var start = DateTime.ParseExact(part.Key.Substring(0, 7) + "-01", "yyyy-MM-dd", En);
                monthFrom = start < from ? from : start;
                monthTo = start.AddMonths(1).AddDays(-1) > to ? to : start.AddMonths(1).AddDays(-1);
            }
            switch (part.Graph)
            {
                case 1: (shell.Open(Feature.Transactions) as RecordCustomerTransactionView)?.ShowRange(monthFrom, monthTo); break;
                case 2 when part.Key == "other":   // several categories: the period's inquiries
                    (shell.Open(Feature.Interactions) as LogCustomerInteractionView)?.ShowFiltered("Inquiry", from, to);
                    break;
                case 2:
                    (shell.Open(Feature.Interactions) as LogCustomerInteractionView)?.ShowFiltered("Inquiry", from, to,
                        categoryId: part.Key == "none" ? (int?)null : int.Parse(part.Key, En), chip: part.Label);
                    break;
                case 3: (shell.Open(Feature.Interactions) as LogCustomerInteractionView)?.ShowFiltered("Complaint", from, to, complaintType: part.Label); break;
                case 4:
                {
                    var retention = shell.Open(Feature.Retention) as ManageRetentionActionsView;
                    retention?.ShowTab("Actions");
                    var split = part.Label.LastIndexOf(" · ", StringComparison.Ordinal);
                    retention?.Actions.ShowFiltered(part.Label.Substring(split + 3), part.Label.Substring(0, split));
                    break;
                }
                case 5: (shell.Open(Feature.Interactions) as LogCustomerInteractionView)?.ShowFiltered("Complaint", monthFrom, monthTo); break;
                default:
                {
                    var retention = shell.Open(Feature.Retention) as ManageRetentionActionsView;
                    retention?.ShowTab("At risk");
                    retention?.AtRisk.ShowSegment("Both");
                    break;
                }
            }
        }

        // ---------------- the pager ----------------
        string IListHost.Query => "";
        void IListHost.OnSearch(string query) { }
        async void IListHost.OnPage(int page) { _page = Math.Max(1, page); await LoadPageAsync(); }
        async void IListHost.OnPageSize(int size) { _size = size; _page = 1; await LoadPageAsync(); }
        void IListHost.OnRemoveFilter(string key) { }
        void IListHost.OnClearFilters() { }
    }
}
