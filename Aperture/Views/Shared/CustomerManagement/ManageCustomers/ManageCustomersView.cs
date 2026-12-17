using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using Aperture_CRM.Services.Offline;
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

namespace Aperture_CRM.Views.Shared.CustomerManagement.ManageCustomers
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

        private CustomerPanel _pane;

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
            BuildToolbar();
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

        // ---------------- one toolbar row: search, Status, Segment, Details ----------------
        private ComboBox _cboMissing;
        private static readonly string[] MissingChoices = { "Details", "Missing info" };

        private void BuildToolbar()
        {
            lblFilter.Visible = lblSegment.Visible = chkMissing.Visible = false;   // the checkbox stays (hidden) as the filter's switch
            // each box names its filter until one is picked ("Status", "Segment", "Details")
            FilterBar.Use(cboStatus, t => t == "All" ? "Status" : t == "Contact" ? "Contacts" : t == "Customer" ? "Customers" : t);
            if (_client.ShowsSegments) FilterBar.Use(cboSegment, t => t == "All" ? "Segment" : t);
            else cboSegment.Visible = false;
            _cboMissing = new ComboBox { Name = "cboMissing", DropDownStyle = ComboBoxStyle.DropDownList, AccessibleName = "Details missing" };
            pnlTools.Controls.Add(_cboMissing);
            UiTheme.Apply(_cboMissing);
            _cboMissing.BindStrings(MissingChoices, MissingChoices[0]);
            FilterBar.Use(_cboMissing);
            _cboMissing.SelectionChangeCommitted += (s, e) => chkMissing.Checked = _cboMissing.SelectedIndex == 1;
            FilterBar.CountInStrip(flpFilters, lblCount);
            pnlTools.Resize += (s, e) => LayoutTools();
            LayoutTools();
        }

        private int _searchWidth;

        /// <summary>One row. With the pane docked the row is narrow: the search box gives up room first.</summary>
        private void LayoutTools()
        {
            int px(float v) => UiTheme.Px(this, v);
            if (_searchWidth == 0) _searchWidth = txtSearch.Width;
            var filters = new Control[] { cboStatus, cboSegment, _cboMissing };
            var need = filters.Where(c => c != null && c.Visible).Sum(c => c.Width + px(8));
            txtSearch.Width = Math.Max(px(88), Math.Min(_searchWidth, pnlTools.ClientSize.Width - txtSearch.Left - need - px(14)));
            FilterBar.Row(txtSearch, filters);
            colContactNumber.Visible = _pane == null || _pane.IsDisposed;   // the docked pane shows the mobile number
            var height = txtSearch.Bottom + px(Tokens.S2);
            if (pnlTools.Height != height) pnlTools.Height = height;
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
            if (key == "status") cboStatus.SelectedIndex = 0;
            if (key == "segment") cboSegment.SelectedIndex = 0;
            if (key == "missing") { _settingMissing = true; chkMissing.Checked = false; _settingMissing = false; if (_cboMissing != null) _cboMissing.SelectedIndex = 0; }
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
