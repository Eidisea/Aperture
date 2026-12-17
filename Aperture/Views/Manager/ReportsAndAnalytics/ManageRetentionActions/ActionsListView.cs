using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using Aperture_CRM.Services;
using Aperture_CRM.Themes;
using Aperture_CRM.Views.Shared.Base;
using Aperture_CRM.Views.Shared;
using Aperture_CRM.Views.Shared.Components;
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
using Aperture_CRM.Views.Shared.CustomerManagement.ManageCustomers;

namespace Aperture_CRM.Views.Manager.ReportsAndAnalytics.ManageRetentionActions
{
    /// <summary>
    /// Retention → Actions (Lab 2 plan, Phase 12; UI Guide S9): Date, Customer, Action, Based on, Assigned to, Due, Status
    /// (Pending amber, Retained green, No response grey, Lost red). Filters: Status, and My actions or Everyone.
    /// A row opens the action panel, where the outcome is recorded.
    /// U6 (redesign spec, Retention): a List / Board switch. The Board shows the same filters' actions (newest 100) in four
    /// columns; dragging a Pending card to an outcome opens Record outcome with it chosen.
    /// </summary>
    public partial class ActionsListView : ViewBase
    {
        private readonly ManageRetentionActionsClient _client = new ManageRetentionActionsClient();

        private bool _loadingWhose;
        private readonly RetentionEmailClient _email = new RetentionEmailClient();
        private ActionBoard _board;
        private FlowLayoutPanel _views;
        private const int BoardSize = 100;   // the API's page limit

        public bool ShowsBoard => _board != null && _board.Visible;

        public ActionsListView()
        {
            InitializeComponent();
        }

        /// <summary>Listens for changes only at run time (the designer never subscribes), and stops when disposed.</summary>
        protected override void OnLoad(EventArgs e)
        {
            if (IsRuntime)
            {
                AppEvents.Changed -= OnChanged;
                AppEvents.Changed += OnChanged;
                Disposed -= StopListening;
                Disposed += StopListening;
            }
            base.OnLoad(e);
        }

        private void StopListening(object sender, EventArgs e) => AppEvents.Changed -= OnChanged;

        protected override string CountNoun => "actions";

        protected override Task OnFirstShownAsync()
        {
            cboStatus.BindStrings(ManageRetentionActionsClient.Statuses, "All");
            _loadingWhose = true;
            rbEveryone.Checked = !_client.StartsOnMine;
            rbMine.Checked = _client.StartsOnMine;
            _loadingWhose = false;
            lblHint.Text = "Newest first · click an action to record its outcome";
            BuildBoard();
            return RefreshAsync();
        }

        // ---------------- U6: the Board view ----------------
        private void BuildBoard()
        {
            int px(float v) => UiTheme.Px(this, v);
            _views = new FlowLayoutPanel { Tag = "chips", Name = "flpActionViews", AutoSize = true, WrapContents = false };
            pnlTools.Controls.Add(_views);
            ChipGroup.SetChips(_views, new[] { "List", "Board" }, "List");
            foreach (var rb in _views.Controls.OfType<RadioButton>())
                rb.CheckedChanged += async (s, e) => { if (rb.Checked) await ShowViewAsync(rb.Text == "Board"); };
            UiTheme.Apply(_views);
            _board = new ActionBoard { Name = "boardActions", Dock = DockStyle.Fill, Visible = false, Padding = new Padding(px(12)) };
            _board.DetailLoader = DetailAsync;
            _board.Opened += row => MainShellForm.Current?.OpenPanel(new ActionPanel(row.ActionId));
            _board.OutcomeDropped += (row, outcome) => MainShellForm.Current?.OpenPanel(new ActionPanel(row.ActionId, outcome));
            var host = new Panel { Name = "pnlBoard", Dock = DockStyle.Fill, Visible = false, Padding = new Padding(px(12), px(12), px(12), px(8)) };
            host.Controls.Add(_board);
            Controls.Add(host);
            host.BringToFront();
            pnlTools.Resize += (s, e) => PlaceViews();
            foreach (var rb in _views.Controls.OfType<RadioButton>()) rb.SizeChanged += (s, e) => PlaceViews();
            PlaceViews();
        }

        private int _searchWidth;

        private void PlaceViews()
        {
            if (_views == null) return;
            int px(float v) => UiTheme.Px(this, v);
            // sized from its chips, not AutoSize (which measured it before the chips were styled and pushed it above the row)
            _views.AutoSize = false;
            var chips = _views.Controls.OfType<RadioButton>().ToList();
            int w(Control c) => Math.Max(c.Width, c.PreferredSize.Width);   // a chip styled after this ran grows later
            int h(Control c) => Math.Max(c.Height, c.PreferredSize.Height);
            var chipH = chips.Count == 0 ? px(Tokens.HChip) : chips.Max(c => h(c) + c.Margin.Vertical);
            _views.Size = new Size(chips.Sum(c => w(c) + c.Margin.Horizontal) + _views.Padding.Horizontal + px(2), chipH + _views.Padding.Vertical);
            // List or Board after the scope switch; when the row is too narrow, the search box gives up the space
            if (_searchWidth == 0) _searchWidth = txtSearch.Width;
            var shift = txtSearch.Width - _searchWidth;   // undo an earlier squeeze before measuring again
            foreach (var c in new Control[] { lblStatus, cboStatus, flpWhose }) c.Left -= shift;
            txtSearch.Width = _searchWidth;
            var over = flpWhose.Right + px(12) + _views.Width + px(12) - pnlTools.ClientSize.Width;
            if (over > 0)
            {
                var take = Math.Min(over, Math.Max(0, _searchWidth - px(160)));
                txtSearch.Width -= take;
                foreach (var c in new Control[] { lblStatus, cboStatus, flpWhose }) c.Left -= take;
            }
            _views.Left = flpWhose.Right + px(12);
            _views.Top = flpWhose.Top + (flpWhose.Height - _views.Height) / 2;
            lblCount.Left = Math.Max(_views.Right + px(12), lblCount.Left);
        }

        private async Task ShowViewAsync(bool board)
        {
            var host = _board.Parent;
            host.Visible = _board.Visible = board;
            pnlGrid.Visible = !board;
            if (board) { await LoadBoardAsync(); _board.Focus(); }
            else await RefreshAsync();
        }

        /// <summary>Shows the board view (the harness and the dashboard's doors may use it).</summary>
        public Task ShowBoardAsync()
        {
            var rb = _views?.Controls.OfType<RadioButton>().FirstOrDefault(r => r.Text == "Board");
            if (rb == null) return Task.CompletedTask;
            if (rb.Checked) return LoadBoardAsync();
            rb.Checked = true;   // CheckedChanged loads it
            return Task.CompletedTask;
        }

        private async Task LoadBoardAsync()
        {
            try
            {
                var (rows, total) = await _client.ActionsPageAsync(Query, 1, BoardSize, CancellationToken.None, FilterValue("status"), rbMine.Checked, Sort,
                    FilterValue("outcome") as Tuple<DateTime, DateTime>);
                if (IsDisposed) return;
                _board.SetRows(rows, total > rows.Count ? $"Showing the newest {rows.Count} of {total} actions. Use List or a filter to see the rest." : null);
                lblCount.Text = $"{total:N0} actions";
            }
            catch (ApiException ex) { ShowError(ex.Message); }
        }

        /// <summary>The selected card's extra lines: the risk reason, what it was based on, any email sent for it.</summary>
        private async Task<string[]> DetailAsync(int actionId)
        {
            var a = await _client.ActionAsync(actionId);
            var lines = new List<string>
            {
                string.IsNullOrEmpty(a.RiskReasons) ? "Not flagged by the at-risk rules when logged" : "Why: " + a.RiskReasons,
                "Based on: " + InsightSources.ChipFor(a.InsightSource) + (a.InsightSource != null && a.InsightSource.StartsWith("Graph") ? $" ({a.InsightSource})" : ""),
            };
            if (_email.ShowsEmail && _email.IsOnline)
            {
                try
                {
                    foreach (var m in await _email.SendsForActionAsync(actionId))
                        lines.Add($"Email {m.Status.ToLowerInvariant()} {m.SentAt.ToString("MMM d", CultureInfo.InvariantCulture)}: {m.Subject}");
                }
                catch (ApiException) { }
            }
            return lines.ToArray();
        }

        private async void OnChanged(string what)
        {
            if (!AppEvents.Is(what, AppEvents.Retention) || IsDisposed) return;
            if (ShowsBoard) await LoadBoardAsync();
            else await RefreshWhenShownAsync();
        }


        protected override IReadOnlyDictionary<string, string> SortKeys { get; } = new Dictionary<string, string>
        {
            ["Date"] = "createdAt", ["CustomerName"] = "customerName", ["Due"] = "dueDate", ["Status"] = "status",
        };

        protected override async Task<int> LoadPageAsync(string query, int page, int size, CancellationToken ct)
        {
            var (rows, total) = await _client.ActionsPageAsync(query, page, size, ct, FilterValue("status"), rbMine.Checked, Sort,
                FilterValue("outcome") as Tuple<DateTime, DateTime>);
            dgvMain.ShowRows(rows);
            if (ShowsBoard) _ = LoadBoardAsync();   // a search or filter change reloads the board too
            return total;
        }

        protected override string EmptyText() => !string.IsNullOrEmpty(Query) ? $"No actions match \"{Query}\"."
            : IsFiltered ? "No actions match these filters."
            : rbMine.Checked ? "No actions assigned to you." : "No retention actions yet.";

        private void cboStatus_SelectionChangeCommitted(object sender, EventArgs e)
        {
            var status = (string)cboStatus.SelectedItem;
            SetFilter("status", "Status: " + status, status == "All" ? null : status);
        }

        protected override void OnFilterRemoved(string key)
        {
            if (key == "status") cboStatus.SelectedItem = "All";
        }

        /// <summary>
        /// Opens filtered (Revisions R3: Open full list from the dashboard's Graph 4): an outcome, and the action type as the search,
        /// so the list shows that type's actions with that outcome. Both can be removed like any filter.
        /// </summary>
        public void ShowFiltered(string status, string actionType)
        {
            if (cboStatus.Items.Count == 0) cboStatus.BindStrings(ManageRetentionActionsClient.Statuses, "All");
            ResetFilters();
            if (!_client.StartsOnMine) { _loadingWhose = true; rbMine.Checked = false; rbEveryone.Checked = true; _loadingWhose = false; }
            cboStatus.SelectedItem = status;
            SetFilterSilently("status", "Status: " + status, status);
            txtSearch.Text = actionType;   // the search box runs the search, as when typed
        }

        /// <summary>
        /// Opens from the dashboard's Retention success tile (Phase 7, Task 7.1): everyone's actions given an outcome in the
        /// period (outcomeFrom, outcomeTo), as one removable chip.
        /// </summary>
        public void ShowOutcomes(DateTime from, DateTime to)
        {
            if (cboStatus.Items.Count == 0) cboStatus.BindStrings(ManageRetentionActionsClient.Statuses, "All");
            ResetFilters();
            if (!_client.StartsOnMine) { _loadingWhose = true; rbMine.Checked = false; rbEveryone.Checked = true; _loadingWhose = false; }
            SetFilterSilently("outcome", "Outcome given: " + Formats.Period(from, to), Tuple.Create(from.Date, to.Date));
            _ = RefreshAsync();
        }

        private async void rbWhose_CheckedChanged(object sender, EventArgs e)
        {
            if (_loadingWhose || !((RadioButton)sender).Checked) return;
            if (ShowsBoard) await LoadBoardAsync(); else await RefreshAsync();
        }

        private void dgvMain_CellClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex >= 0 && dgvMain.Rows[e.RowIndex].DataBoundItem is ActionListRow row)
                MainShellForm.Current?.OpenPanel(new ActionPanel(row.ActionId));
        }
    }
}
