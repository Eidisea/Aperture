using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using Aperture_CRM.Models;
using Aperture_CRM.Services;
using Aperture_CRM.Themes;
using Aperture_CRM.Views.Log_Customer_Interaction;
using Aperture_CRM.Views.Manage_Customers;
using Aperture_CRM.Views.Manage_Retention_Actions;
using Aperture_CRM.Views.Record_Customer_Transaction;
using Aperture_CRM.Views.Shared;
using Aperture_CRM.Views.Shared.Base;
using Aperture_CRM.Views.Shared.Components;

namespace Aperture_CRM.Views.View_BI_Dashboard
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
        private static readonly CultureInfo En = CultureInfo.InvariantCulture;
        private readonly GraphPart _part;
        private readonly BiGraphNote _note;
        private readonly DateTime _from, _to;
        private int _page;
        private int _size = Tokens.PageSizeDefault;
        private BiRecordsPage _records;

        private sealed class Row
        {
            public BiRecord Source { get; set; }
            public string Date { get; set; }
            public string Ref { get; set; }
            public string Customer { get; set; }
            public string Detail { get; set; }
            public decimal? Amount { get; set; }
            public string Days { get; set; }
            public string Status { get; set; }
        }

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
            btnLogAction.Visible = Session.IsInRole(Roles.Manager);   // a manager logs retention actions (UC-07)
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
                var page = await ApiClient.GetAsync<BiRecordsPage>(
                    $"tenant/bi/graphs/{_part.Graph}/records?key={Uri.EscapeDataString(_part.Key)}&from={_from:yyyy-MM-dd}&to={_to:yyyy-MM-dd}&page={_page}&size={_size}");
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
            string Day(DateTime? d) => d == null ? "" : d.Value.ToString(d.Value.Year == DateTime.Today.Year ? "MMM d" : "MMM d, yyyy", En);
            var rows = page.Items.Select(r => new Row
            {
                Source = r, Date = Day(r.Date), Ref = r.Ref, Customer = r.CustomerName, Detail = r.Detail, Amount = r.Value,
                Days = r.Value?.ToString("0.0", En), Status = r.Status
            }).ToList();
            switch (page.Kind)
            {
                case "sale":
                    dgvRecords.ShowRows(rows, new Col(nameof(Row.Date), "Date", weight: 70), new Col(nameof(Row.Ref), "OR number", weight: 78),
                        new Col(nameof(Row.Customer), "Customer", weight: 132), new Col(nameof(Row.Detail), "Items", weight: 140),
                        new Col(nameof(Row.Amount), "Total", UiBinding.Money, 98));
                    break;
                case "inquiry":
                    dgvRecords.ShowRows(rows, new Col(nameof(Row.Date), "Logged", weight: 70), new Col(nameof(Row.Customer), "Customer", weight: 132),
                        new Col(nameof(Row.Detail), "Subject", weight: 150), new Col(nameof(Row.Ref), "Product", weight: 100),
                        new Col(nameof(Row.Status), "Status", weight: 92));
                    break;
                case "complaint" when page.Graph == 5:
                    dgvRecords.ShowRows(rows, new Col(nameof(Row.Date), "Logged", weight: 70), new Col(nameof(Row.Customer), "Customer", weight: 132),
                        new Col(nameof(Row.Ref), "Type", weight: 100), new Col(nameof(Row.Detail), "Details", weight: 140),
                        new Col(nameof(Row.Days), "Days", weight: 52));
                    break;
                case "complaint":
                    dgvRecords.ShowRows(rows, new Col(nameof(Row.Date), "Logged", weight: 70), new Col(nameof(Row.Customer), "Customer", weight: 132),
                        new Col(nameof(Row.Detail), "Details", weight: 128), new Col(nameof(Row.Ref), "Priority", weight: 76),
                        new Col(nameof(Row.Status), "Status", weight: 96));
                    break;
                case "action":
                    dgvRecords.ShowRows(rows, new Col(nameof(Row.Date), "Outcome on", weight: 84), new Col(nameof(Row.Customer), "Customer", weight: 132),
                        new Col(nameof(Row.Detail), "Why this action", weight: 180), new Col(nameof(Row.Status), "Outcome", weight: 104));
                    break;
                default:   // customer
                    dgvRecords.ShowRows(rows, new Col(nameof(Row.Customer), "Customer", weight: 132), new Col(nameof(Row.Amount), "Lifetime value", UiBinding.Money, 108),
                        new Col(nameof(Row.Date), "Last sale", weight: 76), new Col(nameof(Row.Detail), "Why at risk", weight: 128),
                        new Col(nameof(Row.Status), "Segment", weight: 86));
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
            if (e.RowIndex < 0 || !(dgvRecords.Rows[e.RowIndex].DataBoundItem is Row row)) return;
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
        public async Task<List<LogActionPanel.CustomerChoice>> CustomersAsync()
        {
            var seen = new HashSet<int>();
            var choices = new List<LogActionPanel.CustomerChoice>();
            for (var page = 1; page <= 20; page++)
            {
                var r = await ApiClient.GetAsync<BiRecordsPage>(
                    $"tenant/bi/graphs/{_part.Graph}/records?key={Uri.EscapeDataString(_part.Key)}&from={_from:yyyy-MM-dd}&to={_to:yyyy-MM-dd}&page={page}&size=100");
                foreach (var x in r.Items.Where(x => x.CustomerId != null && seen.Add(x.CustomerId.Value)))
                    choices.Add(new LogActionPanel.CustomerChoice
                    {
                        CustomerId = x.CustomerId.Value,
                        Display = r.Kind == "customer" ? $"{x.CustomerName} · {x.Status} · {GraphParts.Peso(x.Value ?? 0)}" : x.CustomerName
                    });
                if (page * 100 >= r.Total) break;
            }
            return choices;
        }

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
