using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using Aperture_CRM.Properties;
using Aperture_CRM.Services;
using Aperture_CRM.Themes;
using Aperture_CRM.Views.Shared.Base;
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
using Aperture_CRM.Views.Manager.ReportsAndAnalytics.ManageRetentionActions;
using Aperture_CRM.Views.Shared.CustomerManagement.LogCustomerInteraction;
using Aperture_CRM.Views.Shared.CustomerManagement.RecordCustomerTransaction;

namespace Aperture_CRM.Views.Shared
{
    /// <summary>
    /// Follow-ups (plan 5.3, UI Guide S4): everything that needs a person to act, in three groups with counts, overdue
    /// first then oldest. My items only (Staff's default) or Everyone. Row actions: Resolve; Mark contacted, then Sold
    /// (Record sale with the customer and item filled in) or Not interested; Mark converted or Close.
    /// U4 (redesign spec): two tabs, To do and Interactions (the Interactions list moves here from the sidebar). To do has
    /// filter pills with counts (All, Complaints, Ready to call, Inquiries, Retention due) beside My items only / Everyone.
    /// Selecting a row opens its record in a 400 px pane docked beside the list. Every action has a letter key; one-click
    /// changes wait 5 seconds behind Undo; ages past 60 days show the month and year in the warning style.
    /// </summary>
    public partial class FollowUpsView : ViewBase
    {
        private readonly HomeClient _client = new HomeClient();
        private readonly LogCustomerInteractionClient _interactions = new LogCustomerInteractionClient();
        private readonly RecordCustomerTransactionClient _sales = new RecordCustomerTransactionClient();

        public const string GroupComplaints = FollowUpGroups.Complaints, GroupReady = FollowUpGroups.Ready, GroupInquiries = FollowUpGroups.Inquiries,
                            GroupRetention = FollowUpGroups.Retention;

        private bool _loadingScope;
        private TabStrip _tabs;
        private TabPage _todo, _log;
        private LogCustomerInteractionView _logView;
        private FlowLayoutPanel _chips;
        private string _chip = ChipAll;
        private SidePanelBase _pane;
        private readonly Dictionary<DataGridView, int> _hover = new Dictionary<DataGridView, int>();

        private const string ChipAll = "All";
        private static readonly string[] ChipNames = { ChipAll, "Complaints", "Ready to call", "Inquiries", "Retention due" };

        public FollowUpsView()
        {
            InitializeComponent();
            AppEvents.Changed += OnChanged;
            Disposed += (s, e) => AppEvents.Changed -= OnChanged;
        }

        private async void OnChanged(string what)
        {
            if (!IsDisposed && (AppEvents.Is(what, AppEvents.Interactions) || AppEvents.Is(what, AppEvents.Sales) || AppEvents.Is(what, AppEvents.Stock) || AppEvents.Is(what, AppEvents.Retention))) await RefreshWhenShownAsync();
        }

        protected override Task OnFirstShownAsync()
        {
            _loadingScope = true;
            (_client.DefaultsToMine ? rbMine : rbEveryone).Checked = true;   // Staff default to their own items
            _loadingScope = false;
            foreach (var grid in new[] { dgvComplaints, dgvReady, dgvInquiries, dgvRetention })
                grid.AutoGenerateColumns = false;   // the designer's columns only
            pnlRetention.Visible = _client.ShowsRetention;   // Lab 2: retention actions due
            pnlStack.Resize += (s, e) => LayoutCards();
            BuildTabs();
            BuildChips();
            foreach (var grid in Grids) WireGrid(grid);
            return RefreshAsync();
        }

        private DataGridView[] Grids => new[] { dgvComplaints, dgvReady, dgvInquiries, dgvRetention };

        // ---------------- U4: To do and Interactions ----------------
        private void BuildTabs()
        {
            int px(float v) => UiTheme.Px(this, v);
            _tabs = new TabStrip { Dock = DockStyle.Fill, Name = "tabFollowUps" };
            _todo = new TabPage("To do") { Padding = new Padding(0, px(10), 0, 0) };
            _log = new TabPage("Interactions") { Padding = new Padding(0, px(10), 0, 0) };
            _tabs.TabPages.Add(_todo);
            if (Features.Has(Feature.Interactions)) _tabs.TabPages.Add(_log);
            var index = Controls.GetChildIndex(pnlStack);
            Controls.Remove(pnlStack);
            Controls.Remove(pnlTools);
            _todo.Controls.Add(pnlStack);
            _todo.Controls.Add(pnlTools);
            Controls.Add(_tabs);
            Controls.SetChildIndex(_tabs, index);
            _tabs.SelectedIndexChanged += (s, e) => { if (_tabs.SelectedTab == _log) EnsureLog(); };
            UiTheme.Apply(_tabs);

            var log = new Button { Text = "Log interaction", Tag = "secondary", Name = "btnLogInteraction", Size = new Size(px(140), px(Tokens.HButton)) };
            log.Click += (s, e) => MainShellForm.Current?.OpenPanel(new LogInteractionPanel((PickItem)null));
            flpActions.Controls.Add(log);
            UiTheme.Apply(log);
        }

        private void EnsureLog()
        {
            if (_logView != null) return;
            _logView = new LogCustomerInteractionView { Dock = DockStyle.Fill };
            _logView.HideHeader();   // this screen's title row stays the only one
            _log.Controls.Add(_logView);
            _logView.Padding = Padding.Empty;
        }

        /// <summary>The Interactions tab, for links that open the interaction log (the dashboard's graph detail).</summary>
        public LogCustomerInteractionView ShowInteractions()
        {
            if (_tabs == null || _log.Parent == null) return null;
            _tabs.SelectedTab = _log;
            EnsureLog();
            return _logView;
        }

        // ---------------- U4: filter pills with counts ----------------
        private void BuildChips()
        {
            _chips = new FlowLayoutPanel { Tag = "chips", Name = "flpFollowUpChips", AutoSize = false };
            pnlTools.Controls.Add(_chips);
            lblToDo.Visible = false;   // the counts are on the pills
            flpScope.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            pnlTools.Resize += (s, e) => LayoutTools();
            UiTheme.Apply(_chips);
            LayoutTools();
        }

        private void LayoutTools()
        {
            int px(float v) => UiTheme.Px(this, v);
            // the pills wrap to a second line when the pane leaves too little room; the row grows to fit them
            // one row when the pills and the scope switch fit side by side; otherwise the pills take the row and the
            // switch moves under them (the docked pane leaves the list narrow)
            _chips.WrapContents = true;   // ChipGroup styling turns wrapping on too
            // the tab strip around this row ends a pixel or two before the row does: lay out to what is actually visible,
            // so the scope toggle's right end is never cut off
            var full = pnlTools.ClientSize.Width;
            if (pnlTools.IsHandleCreated)
            {
                var right = pnlTools.RectangleToScreen(pnlTools.ClientRectangle).Right;
                for (Control c = pnlTools.Parent; c != null && !(c is Form); c = c.Parent)
                    if (c.IsHandleCreated) full = Math.Min(full, pnlTools.ClientSize.Width - (right - c.RectangleToScreen(c.ClientRectangle).Right));
            }
            var line = _chips.Controls.Cast<Control>().Sum(c => c.Width + c.Margin.Horizontal) + px(4);
            var oneRow = line + px(12) + flpScope.Width <= full;
            var width = oneRow ? full - flpScope.Width - px(12) : full;
            var height = Math.Max(px(Tokens.HChip + Tokens.ChipGap), _chips.GetPreferredSize(new Size(width, 0)).Height);
            _chips.SetBounds(0, px(7), width, height);
            if (oneRow) flpScope.SetBounds(full - flpScope.Width, px(4), flpScope.Width, flpScope.Height);
            else flpScope.SetBounds(0, _chips.Bottom + px(2), flpScope.Width, flpScope.Height);
            var tools = Math.Max(flpScope.Bottom + px(6), _chips.Bottom + px(4));
            if (pnlTools.Height != tools) pnlTools.Height = tools;
        }

        private void ShowChips(FollowUpPage f)
        {
            var counts = new[] { f.Total, f.Complaints.Total, f.ReadyToCall.Total, f.Inquiries.Total, f.RetentionDue.Total };
            var names = ChipNames.Take(_client.ShowsRetention ? 5 : 4).ToList();
            var texts = names.Select((n, i) => $"{n}  {counts[i]:N0}").ToList();
            ChipGroup.SetChips(_chips, texts, texts[Math.Max(0, names.IndexOf(_chip))]);
            foreach (var rb in _chips.Controls.OfType<RadioButton>())
            {
                rb.AccessibleName = rb.Text.Replace("  ", ", ");
                rb.CheckedChanged += (s, e) =>
                {
                    if (!rb.Checked) return;
                    _chip = names[_chips.Controls.OfType<RadioButton>().ToList().IndexOf(rb)];
                    ApplyChip();
                };
            }
            LayoutTools();
            ApplyChip();
        }

        private void ApplyChip()
        {
            pnlComplaints.Visible = _chip == ChipAll || _chip == "Complaints";
            pnlReady.Visible = _chip == ChipAll || _chip == "Ready to call";
            pnlInquiries.Visible = _chip == ChipAll || _chip == "Inquiries";
            pnlRetention.Visible = _client.ShowsRetention && (_chip == ChipAll || _chip == "Retention due");
            pnlStack.AutoScrollPosition = Point.Empty;
            LayoutCards();
        }

        private async void rbScope_CheckedChanged(object sender, EventArgs e)
        {
            if (_loadingScope || !((RadioButton)sender).Checked) return;
            await RefreshAsync();
            AppEvents.Raise(AppEvents.FollowUpScope);   // the sidebar badge and Shortcuts switch with the list
        }

        protected override async Task<int> LoadPageAsync(string query, int page, int size, CancellationToken ct)
        {
            var scope = rbMine.Checked ? "mine" : "everyone";
            if (MainShellForm.Current != null) MainShellForm.Current.FollowUpScope = scope;   // the sidebar shows the same counts
            var groups = await _client.FollowUpsAsync(scope, ct);
            var f = groups.Page;
            var (complaints, ready, inquiries, due) = (groups.ComplaintRows, groups.ReadyRows, groups.InquiryRows, groups.RetentionRows);
            Fill(dgvRetention, lblRetentionCount, due, f.RetentionDue.Total);
            dgvRetention.AccessibleDescription = "No retention actions due.";
            lblRetentionFoot.Text = More(f.RetentionDue.Total, due.Count) ?? "Record the outcome once you've followed up";
            Fill(dgvComplaints, lblComplaintsCount, complaints, f.Complaints.Total);
            Fill(dgvReady, lblReadyCount, ready, f.ReadyToCall.Total);
            Fill(dgvInquiries, lblInquiriesCount, inquiries, f.Inquiries.Total);
            dgvComplaints.AccessibleDescription = "No complaints waiting. Good.";
            dgvReady.AccessibleDescription = "Nobody to call: no waited-for item is back in stock.";
            dgvInquiries.AccessibleDescription = "No inquiries waiting past the follow-up time.";
            lblComplaintsHelp.Text = f.Complaints.Overdue > 0 ? $"{f.Complaints.Overdue} past the {f.Settings.ComplaintTimeLimitDays}-day time limit" : "";
            lblInquiriesHelp.Text = $"Still open after {f.Settings.InquiryFollowUpDays} days";
            lblComplaintsFoot.Text = More(f.Complaints.Total, complaints.Count) ?? "Overdue first, then High, then oldest";
            lblReadyFoot.Text = More(f.ReadyToCall.Total, ready.Count) ?? "Mark contacted when you've called; Sold opens Record sale";
            lblInquiriesFoot.Text = (More(f.Inquiries.Total, inquiries.Count) is string m ? m + " · " : "")
                + $"Change the {f.Settings.InquiryFollowUpDays} days in Store settings";
            lblToDo.Text = f.Total == 0 ? "You're all caught up."
                : $"{f.Total} to do · overdue first, then oldest";
            ShowChips(f);
            return f.Total;
        }

        /// <summary>A card's action column (each card's grid has its own columns, bound to the same row fields).</summary>
        private static DataGridViewColumn ActionColumn(DataGridView g, string field) =>
            g.Columns.Cast<DataGridViewColumn>().First(c => c.DataPropertyName == field);

        private void Fill(DataGridView g, Label count, List<FollowUpRow> rows, int total)
        {
            g.DataSource = rows;
            ActionColumn(g, nameof(FollowUpRow.Action2)).Visible = rows.Any(r => !string.IsNullOrEmpty(r.Action2));   // no empty second action column
            g.ScrollBars = ScrollBars.None;   // the card is as tall as its rows; the page scrolls, never the grid
            g.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.None;   // share the width again now a column may have appeared
            g.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            g.ClearSelection();
            count.Text = total.ToString("N0");
        }

        private static string More(int total, int shown) => total > shown ? $"{total - shown} more" : null;

        protected override string EmptyText() => "You're all caught up.";

        /// <summary>The three cards stack, each as tall as its rows.</summary>
        private void LayoutCards()
        {
            int px(float v) => UiTheme.Px(this, v);
            var y = 0;
            var width = pnlStack.ClientSize.Width - (pnlStack.VerticalScroll.Visible ? 0 : 1);
            foreach (var (card, grid, head, foot) in new[]
            {
                (pnlComplaints, dgvComplaints, lblComplaintsTitle, lblComplaintsFoot), (pnlReady, dgvReady, lblReadyTitle, lblReadyFoot),
                (pnlInquiries, dgvInquiries, lblInquiriesTitle, lblInquiriesFoot), (pnlRetention, dgvRetention, lblRetentionTitle, lblRetentionFoot)
            })
            {
                if (!card.Visible) continue;
                var rows = Math.Max(grid.Rows.Count, 0);
                var gridHeight = grid.ColumnHeadersHeight + Math.Max(1, rows) * px(Tokens.HRow) + (rows == 0 ? px(24) : 2);
                card.SetBounds(0, y - pnlStack.VerticalScroll.Value, width, px(48) + gridHeight + px(40));
                grid.SetBounds(px(12), px(48), card.Width - px(24), gridHeight);
                foot.Top = grid.Bottom + px(10);
                var count = card.Controls.OfType<Label>().First(l => l.Name.EndsWith("Count"));
                count.Left = head.Right + px(Tokens.S2);
                var help = card.Controls.OfType<Label>().First(l => l.Name.EndsWith("Help"));
                help.Left = count.Right + px(Tokens.S3);
                y += card.Height + px(Tokens.S4);
            }
        }

        /// <summary>Opens at one group (the sidebar's Shortcuts).</summary>
        public void ShowGroup(string group)
        {
            if (_tabs != null) _tabs.SelectedTab = _todo;
            _chip = group == GroupReady ? "Ready to call" : group == GroupInquiries ? "Inquiries" : group == GroupRetention ? "Retention due" : "Complaints";
            var rb = _chips?.Controls.OfType<RadioButton>().FirstOrDefault(r => r.Text.StartsWith(_chip + "  ", StringComparison.Ordinal));
            if (rb != null) rb.Checked = true; else ApplyChip();
        }

        // ---------------- U4: painting, hover and keys on each group's grid ----------------
        private void WireGrid(DataGridView grid)
        {
            _hover[grid] = -1;
            grid.CellPainting += Grid_CellPainting;
            grid.CellMouseEnter += (s, e) => SetHover(grid, e.RowIndex);
            grid.MouseLeave += (s, e) => SetHover(grid, -1);
            grid.SelectionChanged += (s, e) => grid.Invalidate();
            grid.KeyDown += Grid_KeyDown;
        }

        private void SetHover(DataGridView grid, int row)
        {
            var old = _hover[grid];
            if (old == row) return;
            _hover[grid] = row;
            if (old >= 0 && old < grid.RowCount) grid.InvalidateRow(old);
            if (row >= 0 && row < grid.RowCount) grid.InvalidateRow(row);
        }

        private void Grid_CellPainting(object sender, DataGridViewCellPaintingEventArgs e)
        {
            var grid = (DataGridView)sender;
            if (e.RowIndex < 0 || e.ColumnIndex < 0 || !(grid.Rows[e.RowIndex].DataBoundItem is FollowUpRow row)) return;
            var field = grid.Columns[e.ColumnIndex].DataPropertyName;
            var selected = (e.State & DataGridViewElementStates.Selected) != 0;
            var current = selected || e.RowIndex == _hover[grid];
            if (field == nameof(FollowUpRow.Action1) || field == nameof(FollowUpRow.Action2))
            {
                if (!selected && e.RowIndex == _hover[grid]) e.CellStyle.BackColor = Tokens.RowHover;
                e.PaintBackground(e.CellBounds, selected);
                RowActions.Paint(e.Graphics, e.CellBounds, field == nameof(FollowUpRow.Action1) ? row.Action1 : row.Action2, current, this);
                e.Handled = true;
            }
            else if (field == nameof(FollowUpRow.Age) && row.AgeOld)
            {
                if (!selected && e.RowIndex == _hover[grid]) e.CellStyle.BackColor = Tokens.RowHover;
                e.PaintBackground(e.CellBounds, selected);
                var font = UiTheme.Font(Tokens.CaptionStrong, this);
                var size = TextRenderer.MeasureText(row.Age, font);
                var h = UiTheme.Px(this, Tokens.HPill);
                var w = Math.Min(e.CellBounds.Width - UiTheme.Px(this, Tokens.S3), size.Width + UiTheme.Px(this, Tokens.S3));
                UiTheme.DrawPill(e.Graphics, new Rectangle(e.CellBounds.X + UiTheme.Px(this, Tokens.S2), e.CellBounds.Y + (e.CellBounds.Height - h) / 2, w, h), row.Age, Tokens.Warn, this);
                e.Handled = true;
            }
        }

        private void Grid_KeyDown(object sender, KeyEventArgs e)
        {
            var grid = (DataGridView)sender;
            if (e.Modifiers != Keys.None || !(grid.CurrentRow?.DataBoundItem is FollowUpRow row)) return;
            string action;
            if (e.KeyCode == Keys.Enter) action = null;
            else if (e.KeyCode == RowActions.KeyOf(row.Action1)) action = row.Action1;
            else if (!string.IsNullOrEmpty(row.Action2) && e.KeyCode == RowActions.KeyOf(row.Action2)) action = row.Action2;
            else return;
            e.Handled = e.SuppressKeyPress = true;
            _ = RunAsync(grid, row, action);
        }

        // ---------------- U4: the docked pane ----------------
        private void OpenPane(SidePanelBase panel)
        {
            _pane?.ClosePanel();
            _pane = panel;
            panel.Closed += (s, e) => { if (_pane == panel) _pane = null; BeginInvoke(new Action(LayoutTools)); };
            panel.ShowDocked(_todo ?? (Control)this);
            LayoutTools();
        }

        private SidePanelBase RecordPanel(FollowUpRow row) =>
            row.Group == GroupRetention ? new ActionPanel(row.RecordId)
            : (SidePanelBase)new InteractionPanel(row.Group == GroupComplaints ? InteractionPanel.Complaint : InteractionPanel.Inquiry, row.RecordId);

        // ---------------- U4: one-click changes wait behind Undo ----------------
        private void OneClick(DataGridView grid, FollowUpRow row, string action, Func<Task> call)
        {
            var rows = ((IEnumerable<FollowUpRow>)grid.DataSource).ToList();
            var index = rows.IndexOf(row);
            rows.Remove(row);
            Rebind(grid, rows, -1);
            var done = action == "Close" ? "closed" : action == "Not interested" ? "marked not interested" : "marked " + action.Substring(5).ToLowerInvariant();
            UndoToast.Show(FindForm(), $"{row.CustomerName} {done}.",
                async () =>
                {
                    if (IsDisposed) { try { await call(); } catch (ApiException) { } return; }
                    await ChangeAsync(call);
                },
                () =>
                {
                    if (IsDisposed) return;
                    var back = ((IEnumerable<FollowUpRow>)grid.DataSource).ToList();
                    back.Insert(Math.Min(Math.Max(0, index), back.Count), row);
                    Rebind(grid, back, +1);
                });
        }

        private void Rebind(DataGridView grid, List<FollowUpRow> rows, int change)
        {
            grid.DataSource = rows;
            grid.ClearSelection();
            var count = grid.Parent.Controls.OfType<Label>().First(l => l.Name.EndsWith("Count"));
            if (int.TryParse(count.Text.Replace(",", ""), out var n)) count.Text = Math.Max(0, n + change).ToString("N0");
            LayoutCards();
        }

        // ---------------- row actions; the rest of the row opens the record's panel ----------------
        private async void dgvGroup_CellClick(object sender, DataGridViewCellEventArgs e)
        {
            var grid = (DataGridView)sender;
            if (e.RowIndex < 0 || !(grid.Rows[e.RowIndex].DataBoundItem is FollowUpRow row)) return;
            var column = grid.Columns[e.ColumnIndex].DataPropertyName;
            var action = column == nameof(FollowUpRow.Action1) ? row.Action1 : column == nameof(FollowUpRow.Action2) ? row.Action2 : null;
            await RunAsync(grid, row, action);
        }

        /// <summary>A row's action, or (null) opening its record in the docked pane.</summary>
        private async Task RunAsync(DataGridView grid, FollowUpRow row, string action)
        {
            var shell = MainShellForm.Current;
            switch (action)
            {
                case null:
                case "Resolve":
                case "Open":
                case "Record outcome":
                    OpenPane(RecordPanel(row));
                    return;
                case "Mark in progress":
                    OneClick(grid, row, action, () => _interactions.SetComplaintStatusAsync(row.RecordId, "In Progress"));
                    return;
                case "Mark contacted":
                    OneClick(grid, row, action, () => _interactions.SetWaitlistStatusAsync(row.RecordId, "Contacted"));
                    return;
                case "Not interested":
                    OneClick(grid, row, action, () => _interactions.SetWaitlistStatusAsync(row.RecordId, "Not interested"));
                    return;
                case "Mark converted":
                    OneClick(grid, row, action, () => _interactions.SetInquiryStatusAsync(row.RecordId, "Converted"));
                    return;
                case "Close":
                    OneClick(grid, row, action, () => _interactions.SetInquiryStatusAsync(row.RecordId, "Closed"));
                    return;
                case "Sold":
                    // Record sale with the customer and the item filled in; saving closes the entry as Sold
                    var item = await _sales.AvailabilityAsync(row.ProductId);
                    shell?.OpenPanel(new RecordSalePanel(new PickItem(row.CustomerId, row.CustomerName, null, "Contact") { ShowInitials = true }, item));
                    return;
            }
        }

        private async Task ChangeAsync(Func<Task> call)
        {
            if (await RunApiAsync(call)) AppEvents.Raise(AppEvents.Interactions);   // this list, Home and the sidebar reload
        }
    }
}
