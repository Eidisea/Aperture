using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using Aperture_CRM.Models.Rows;
using Aperture_CRM.Models;
using Aperture_CRM.Services.Offline;
using Aperture_CRM.Services;
using Aperture_CRM.Themes;
using Aperture_CRM.Views.Shared.Base;
using Aperture_CRM.Views.Shared;
using Aperture_CRM.Views.Shared.Components;

namespace Aperture_CRM.Views.Manage_Customers
{
    /// <summary>
    /// Customers (plan 5.4, UI Guide S2): Name with initials, Mobile number, Contact/Customer pill, Last sale and
    /// Lifetime value. Search by name, mobile, email or custom field; filter by Status. One click on a name opens
    /// the customer panel; Add contact opens the empty contact panel.
    /// U5 (redesign spec, Customers): a split view. The selected row shows in a 440 px pane docked at the right (the row's
    /// data at once, the record and history after a 250 ms pause); the arrow keys move the selection, Enter goes into the
    /// pane, F2 records a sale for that customer. Status and Segment are pills under the search.
    /// </summary>
    public partial class ManageCustomersView : ViewBase
    {
        private readonly ManageCustomersClient _client = new ManageCustomersClient();

        private static readonly string[] Statuses = { "All", "Contact", "Customer", "Inactive" };
        private static readonly string[] Segments = { "All", "New", "Active", "At risk", "Lost" };
        // U5 pills: what they say, and the filter value each sends
        private static readonly (string Text, string Value)[] StatusPills = { ("All", null), ("Customers", "Customer"), ("Contacts", "Contact"), ("Inactive", "Inactive") };
        private static readonly (string Text, string Value)[] SegmentPills = { ("Any segment", null), ("New", "New"), ("Active", "Active"), ("At risk", "At risk"), ("Lost", "Lost") };

        private CustomerPanel _pane;
        private FlowLayoutPanel _pills, _statusPills, _segmentPills;
        private bool _settingPills;

        public ManageCustomersView()
        {
            InitializeComponent();
            AppEvents.Changed += OnChanged;
            Disposed += (s, e) => AppEvents.Changed -= OnChanged;
        }

        protected override string CountNoun => "people";

        protected override Task OnFirstShownAsync()
        {
            cboStatus.BindStrings(Statuses);
            cboSegment.BindStrings(Segments, "All");
            lblSegment.Visible = cboSegment.Visible = _client.ShowsSegments;   // Basic stores have no segments
            if (!_client.ShowsSegments)   // close the gap the Segment filter leaves
            {
                var dx = chkMissing.Left - lblSegment.Left;
                chkMissing.Left -= dx;
                lblCount.Left -= dx;
            }
            BuildPills();
            dgvMain.SelectionChanged += (s, e) => FollowSelection();
            return RefreshAsync();
        }

        // ---------------- U5: the pane that follows the selection ----------------
        private void FollowSelection()
        {
            if (!(dgvMain.Selected<CustomerListRow>() is CustomerListRow row) || row.CustomerId < 0 || !Visible) return;
            if (_pane == null || _pane.IsDisposed)
            {
                var pane = CustomerPanel.Following();
                pane.Closed += (s, e) => { if (_pane == pane) { _pane = null; LayoutTools(); } };
                _pane = pane;
                pane.ShowDocked(this, Tokens.WCustomerPane);
                pnlTop.SendToBack();   // the title row keeps the full width; the pane starts under it
            }
            _pane.Preview(row.CustomerId, row.CustomerName, row.Status, _client.ShowsSegments ? row.Segment : null, row.ContactNumber, row.LifetimeValue, row.LastSale);
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (keyData == Keys.F2 && _pane != null && !_pane.IsDisposed && _pane.CustomerId > 0) { _pane.RecordSaleForThis(); return true; }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        // ---------------- U5: Status and Segment pills ----------------
        private void BuildPills()
        {
            foreach (var c in new Control[] { lblFilter, cboStatus, lblSegment, cboSegment }) c.Visible = false;   // kept for the harnesses; the pills replace them
            _pills = new FlowLayoutPanel { Name = "flpCustomerPills", WrapContents = true, BackColor = Color.Transparent };
            _statusPills = new FlowLayoutPanel { Tag = "chips", Name = "flpStatusPills", AutoSize = true, WrapContents = false };
            _pills.Controls.Add(_statusPills);
            ChipGroup.SetChips(_statusPills, StatusPills.Select(p => p.Text), "All");
            Hook(_statusPills, StatusPills, "status", "Status: ");
            if (_client.ShowsSegments)
            {
                _segmentPills = new FlowLayoutPanel { Tag = "chips", Name = "flpSegmentPills", AutoSize = true, WrapContents = false };
                _segmentPills.Margin = new Padding(UiTheme.Px(this, 10), 0, 0, 0);
                _pills.Controls.Add(_segmentPills);
                ChipGroup.SetChips(_segmentPills, SegmentPills.Select(p => p.Text), "Any segment");
                Hook(_segmentPills, SegmentPills, "segment", "Segment: ");
            }
            pnlTools.Controls.Add(_pills);
            UiTheme.Apply(_pills);
            pnlTools.Resize += (s, e) => LayoutTools();
            LayoutTools();
        }

        private void Hook(FlowLayoutPanel host, (string Text, string Value)[] pills, string key, string chip)
        {
            foreach (var rb in host.Controls.OfType<RadioButton>())
                rb.CheckedChanged += (s, e) =>
                {
                    if (!rb.Checked || _settingPills) return;
                    var value = pills.First(p => p.Text == rb.Text).Value;
                    SetFilter(key, chip + rb.Text, value);
                };
        }

        private void SelectPill(FlowLayoutPanel host, string text)
        {
            if (host == null) return;
            _settingPills = true;
            ChipGroup.SelectChip(host, text);
            _settingPills = false;
        }

        /// <summary>Row one: search, Details missing, the count. Row two: the pills, wrapping when the pane leaves little room.</summary>
        private int _searchWidth;

        private void LayoutTools()
        {
            int px(float v) => UiTheme.Px(this, v);
            // with the pane docked the row is narrow: the search box gives up room so the count stays whole
            if (_searchWidth == 0) _searchWidth = txtSearch.Width;
            txtSearch.Width = _searchWidth;
            var over = txtSearch.Right + px(16) + chkMissing.Width + px(12) + lblCount.Width + px(4) - pnlTools.ClientSize.Width;
            if (over > 0) txtSearch.Width = Math.Max(px(180), _searchWidth - over);
            chkMissing.Left = txtSearch.Right + px(16);
            lblCount.Left = Math.Max(chkMissing.Right + px(12), pnlTools.ClientSize.Width - lblCount.Width - px(4));
            colContactNumber.Visible = _pane == null || _pane.IsDisposed;   // the docked pane shows the mobile number
            var top = Math.Max(txtSearch.Bottom, chkMissing.Bottom) + px(8);
            var width = Math.Max(px(200), pnlTools.ClientSize.Width);
            var height = _pills.GetPreferredSize(new Size(width, 0)).Height;
            _pills.SetBounds(txtSearch.Left - px(2), top, width, height);
            var tools = _pills.Bottom + px(6);
            if (pnlTools.Height != tools) pnlTools.Height = tools;
        }

        private async void OnChanged(string what)
        {
            if (AppEvents.Is(what, AppEvents.Customers) && !IsDisposed) await RefreshWhenShownAsync();
        }


        protected override IReadOnlyDictionary<string, string> SortKeys { get; } = new Dictionary<string, string>
        {
            ["CustomerName"] = "name", ["LastSale"] = "lastPurchaseDate", ["LifetimeValue"] = "lifetimeValue",
        };

        protected override async Task<int> LoadPageAsync(string query, int page, int size, CancellationToken ct)
        {
            var (rows, total) = await _client.PageAsync(query, page, size, ct, FilterValue("status"), FilterValue("missing"), FilterValue("segment"), Sort,
                FilterValue("repeat") as Tuple<DateTime, DateTime>);
            colSegment.Visible = _client.ShowsSegments;   // Lab 2: not on Basic
            dgvMain.ShowRows(rows);
            return total;
        }

        protected override string EmptyText() => string.IsNullOrEmpty(Query)
            ? (IsFiltered ? "No one matches these filters." : "No contacts yet.")
            : $"No one matches \"{Query}\".";

        // ---------------- opened from a dashboard tile (Phase 7, Task 7.1) ----------------
        /// <summary>Active customers: segment=New,Active, as one chip ("Segment: New or Active").</summary>
        public void ShowSegments(string segments, string chip)
        {
            Prepare();
            SetFilterSilently("segment", "Segment: " + chip, segments);
            _ = RefreshAsync();
        }

        /// <summary>Repeat customer rate: the period's buyers with 2+ receipts by its end (repeatFrom, repeatTo).</summary>
        public void ShowRepeatBuyers(DateTime from, DateTime to)
        {
            Prepare();
            SetFilterSilently("repeat", $"Repeat buyers: {Formats.Period(from, to)}", Tuple.Create(from.Date, to.Date));
            _ = RefreshAsync();
        }

        private void Prepare()
        {
            if (cboStatus.Items.Count == 0) { cboStatus.BindStrings(Statuses); cboSegment.BindStrings(Segments, "All"); }
            ResetFilters();
        }

        private void cboStatus_SelectionChangeCommitted(object sender, EventArgs e)
        {
            var status = cboStatus.SelectedIndex <= 0 ? null : (string)cboStatus.SelectedItem;
            SetFilter("status", "Status: " + status, status);
        }

        protected override void OnFilterRemoved(string key)
        {
            if (key == "status") { cboStatus.SelectedIndex = 0; SelectPill(_statusPills, "All"); }
            if (key == "segment") { cboSegment.SelectedIndex = 0; SelectPill(_segmentPills, "Any segment"); }
            if (key == "missing") { _settingMissing = true; chkMissing.Checked = false; _settingMissing = false; }
        }

        private void cboSegment_SelectionChangeCommitted(object sender, EventArgs e)
        {
            var segment = cboSegment.SelectedIndex <= 0 ? null : (string)cboSegment.SelectedItem;
            SetFilter("segment", "Segment: " + segment, segment);
        }

        // "Details missing": records without a value for an active Required custom field (Store settings)
        private bool _settingMissing;

        private void chkMissing_CheckedChanged(object sender, EventArgs e)
        {
            if (_settingMissing) return;
            SetFilter("missing", "Details missing", chkMissing.Checked ? (object)true : null);
        }

        // ---------------- one click opens the panel ----------------
        // U5: a click selects (the pane follows); Enter moves into the pane. A row saved offline still opens Sync issues.
        private void dgvMain_CellClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0) return;
            if (dgvMain.Selected<CustomerListRow>() is CustomerListRow row && row.CustomerId < 0) OpenSelected();
            else FollowSelection();
        }

        private void dgvMain_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode != Keys.Enter) return;
            e.SuppressKeyPress = true;
            if (_pane != null && !_pane.IsDisposed) { _pane.Focus(); _pane.SelectNextControl(_pane, true, true, true, true); }
            else OpenSelected();
        }

        private void OpenSelected()
        {
            if (!(dgvMain.Selected<CustomerListRow>() is CustomerListRow row)) return;
            // a row saved offline has no record in the cloud yet: Sync issues shows where it stands
            MainShellForm.Current?.OpenPanel(row.CustomerId < 0 ? (SidePanelBase)new SyncIssuesPanel() : new CustomerPanel(row.CustomerId));
        }

        private void btnAdd_Click(object sender, EventArgs e) => MainShellForm.Current?.OpenPanel(new ContactPanel((int?)null));
    }
}
