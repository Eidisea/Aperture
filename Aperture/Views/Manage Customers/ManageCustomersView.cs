using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using Aperture_CRM.Models;
using Aperture_CRM.Services;
using Aperture_CRM.Services.Offline;
using Aperture_CRM.Views.Shared;
using Aperture_CRM.Views.Shared.Base;

namespace Aperture_CRM.Views.Manage_Customers
{
    /// <summary>
    /// Customers (plan 5.4, UI Guide S2): Name with initials, Mobile number, Contact/Customer pill, Last sale and
    /// Lifetime value. Search by name, mobile, email or custom field; filter by Status. One click on a name opens
    /// the customer panel; Add contact opens the empty contact panel.
    /// </summary>
    public partial class ManageCustomersView : ViewBase
    {
        private static readonly string[] Statuses = { "All", "Contact", "Customer", "Inactive" };
        private static readonly string[] Segments = { "All", "New", "Active", "At risk", "Lost" };

        /// <summary>A list row: the summary plus "Today" / "Nov 2" for the last sale.</summary>
        private sealed class Row
        {
            public int CustomerId { get; set; }
            public string CustomerName { get; set; }
            public string ContactNumber { get; set; }
            public string Status { get; set; }
            public string Segment { get; set; }
            public string LastSale { get; set; }
            public decimal LifetimeValue { get; set; }
        }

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
            lblSegment.Visible = cboSegment.Visible = Features.StandardOrUp;   // Basic stores have no segments
            if (!Features.StandardOrUp)   // close the gap the Segment filter leaves
            {
                var dx = chkMissing.Left - lblSegment.Left;
                chkMissing.Left -= dx;
                lblCount.Left -= dx;
            }
            return RefreshAsync();
        }

        private async void OnChanged(string what)
        {
            if (what == AppEvents.Customers && !IsDisposed) await RefreshAsync();
        }

        protected override async Task<int> LoadPageAsync(string query, int page, int size, CancellationToken ct)
        {
            Paged<CustomerSummary> result;
            try
            {
                result = await Lookups.PageAsync<CustomerSummary>("tenant/customers", query, page, size, ct, ("status", FilterValue("status")),
                    ("detailsMissing", FilterValue("missing")), ("segment", FilterValue("segment")));
            }
            catch (ApiException ex) when (ex.IsUnreachable) { result = new Paged<CustomerSummary>(); }   // offline: only this computer's rows
            var rows = result.Items.ConvertAll(c => new Row
            {
                CustomerId = c.CustomerId, CustomerName = c.CustomerName, ContactNumber = c.ContactNumber, Status = c.Status,
                Segment = c.Segment, LastSale = CustomerPanel.ShortDate(c.LastPurchaseDate), LifetimeValue = c.LifetimeValue
            });
            // Revisions R1: contacts saved offline, with a grey Not synced pill until they upload (first page, no filters)
            var local = page != 1 || FilterValue("status") != null || FilterValue("segment") != null || FilterValue("missing") != null
                ? new List<Row>()
                : Services.Offline.Offline.Unsynced(Services.Offline.OfflineStore.Contacts).Select(o => (o, s: Services.Offline.Offline.SummaryOf(o)))
                    .Where(x => string.IsNullOrEmpty(query) || ((string)x.s["name"] ?? "").IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0
                                || ((string)x.s["mobile"] ?? "").Contains(query))
                    .Select(x => new Row { CustomerId = -(int)x.o.Id, CustomerName = (string)x.s["name"], ContactNumber = (string)x.s["mobile"], Status = Services.Offline.Offline.NotSynced })
                    .ToList();
            rows.InsertRange(0, local);
            var cols = new List<Col>
            {
                new Col(nameof(Row.CustomerName), "Name", weight: 160),
                new Col(nameof(Row.ContactNumber), "Mobile number", weight: 115),
                new Col(nameof(Row.Status), "Status", weight: 95)
            };
            if (Features.StandardOrUp) cols.Add(new Col(nameof(Row.Segment), "Segment", weight: 90));   // Lab 2: not on Basic
            cols.Add(new Col(nameof(Row.LastSale), "Last sale", weight: 90));
            cols.Add(new Col(nameof(Row.LifetimeValue), "Lifetime value", UiBinding.Money, 110));
            dgvMain.ShowRows(rows, cols.ToArray());
            return result.Total + local.Count;
        }

        protected override string EmptyText() => string.IsNullOrEmpty(Query)
            ? (FilterValue("status") == null ? "No one here yet. Add a contact from the button above." : "No one with this status. Remove the filter to see everyone.")
            : $"No one matches \"{Query}\". Check the spelling or add them as a contact.";

        private void cboStatus_SelectionChangeCommitted(object sender, EventArgs e)
        {
            var status = cboStatus.SelectedIndex <= 0 ? null : (string)cboStatus.SelectedItem;
            SetFilter("status", "Status: " + status, status);
        }

        protected override void OnFilterRemoved(string key)
        {
            if (key == "status") cboStatus.SelectedIndex = 0;
            if (key == "segment") cboSegment.SelectedIndex = 0;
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
        private void dgvMain_CellClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex >= 0) OpenSelected();
        }

        private void dgvMain_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode != Keys.Enter) return;
            e.SuppressKeyPress = true;
            OpenSelected();
        }

        private void OpenSelected()
        {
            if (!(dgvMain.Selected<Row>() is Row row)) return;
            // a row saved offline has no record in the cloud yet: Sync issues shows where it stands
            MainShellForm.Current?.OpenPanel(row.CustomerId < 0 ? (SidePanelBase)new SyncIssuesPanel() : new CustomerPanel(row.CustomerId));
        }

        private void btnAdd_Click(object sender, EventArgs e) => MainShellForm.Current?.OpenPanel(new ContactPanel((int?)null));
    }
}
