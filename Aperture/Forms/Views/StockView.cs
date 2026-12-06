using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using Aperture_CRM.Core;
using Aperture_CRM.Core.Api;
using Aperture_CRM.Core.Ui;
using Aperture_CRM.Forms.Base;
using Aperture_CRM.Forms.Dialogs;
using Aperture_CRM.Forms.Panels;

namespace Aperture_CRM.Forms.Views
{
    /// <summary>
    /// Stock (plan 5.9; UI Guide S6): what is on the shelf at this branch. Item, Category, On hand, Status (In stock,
    /// Low stock, Out of stock), Waiting. Search item or category; filter Status. Count stock (Staff and Manager) and
    /// Add item (Manager). Services have no stock and are not listed. A row opens the item panel.
    /// No prices, suppliers or reorder levels.
    /// </summary>
    public partial class StockView : ViewBase
    {
        private static readonly string[] Statuses = { "All", "In stock", "Low stock", "Out of stock" };

        private sealed class Row
        {
            public int ProductId { get; set; }
            public string ProductName { get; set; }
            public string CategoryName { get; set; }
            public int QuantityOnHand { get; set; }
            public string Status { get; set; }
            public string Waiting { get; set; }
            public AvailabilityView Item { get; set; }
        }

        public StockView()
        {
            InitializeComponent();
            AppEvents.Changed += OnChanged;
            Disposed += (s, e) => AppEvents.Changed -= OnChanged;
        }

        protected override string CountNoun => "items";

        protected override Task OnFirstShownAsync()
        {
            cboStatus.BindStrings(Statuses, "All");
            btnAddItem.Visible = Session.IsInRole(Roles.Manager);   // Manager only; Staff count stock
            return RefreshAsync();
        }

        private async void OnChanged(string what)
        {
            if ((what == AppEvents.Stock || what == AppEvents.Sales || what == AppEvents.Interactions) && !IsDisposed) await RefreshAsync();
        }

        protected override async Task<int> LoadPageAsync(string query, int page, int size, CancellationToken ct)
        {
            var result = await Lookups.PageAsync<AvailabilityView>("tenant/availability", query, page, size, ct,
                ("availability", FilterValue("status")));
            dgvMain.ShowRows(result.Items.Select(a => new Row
                {
                    ProductId = a.ProductId, ProductName = a.ProductName, CategoryName = a.CategoryName, QuantityOnHand = a.QuantityOnHand,
                    Status = Lookups.StatusLabel(a.Availability), Waiting = a.WaitingCustomers == 0 ? "—" : a.WaitingCustomers.ToString(), Item = a
                }).ToList(),
                new Col(nameof(Row.ProductName), "Item", weight: 210),
                new Col(nameof(Row.CategoryName), "Category", weight: 110),
                new Col(nameof(Row.QuantityOnHand), "On hand", weight: 60),
                new Col(nameof(Row.Status), "Status", weight: 90),
                new Col(nameof(Row.Waiting), "Waiting", weight: 60));
            foreach (var name in new[] { nameof(Row.QuantityOnHand), nameof(Row.Waiting) })
                if (dgvMain.Columns["col" + name] is DataGridViewColumn c) c.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            return result.Total;
        }

        protected override string EmptyText() => !string.IsNullOrEmpty(Query)
            ? $"No items match \"{Query}\". Check the spelling, or search the category."
            : FilterValue("status") != null ? "No items with this status." : "No items yet. A manager adds them with Add item.";

        // ---------------- filter ----------------
        private void cboStatus_SelectionChangeCommitted(object sender, EventArgs e)
        {
            var label = (string)cboStatus.SelectedItem;
            var value = label == "In stock" ? "In Stock" : label == "Low stock" ? "Low Stock" : label == "Out of stock" ? "Out of Stock" : null;
            SetFilter("status", "Status: " + label, value);
        }

        protected override void OnFilterRemoved(string key)
        {
            if (key == "status") cboStatus.SelectedIndex = 0;
        }

        // ---------------- a row opens the item panel ----------------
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
            if (dgvMain.Selected<Row>() is Row row) MainShellForm.Current?.OpenPanel(new ItemPanel(row.ProductId));
        }

        private void btnCount_Click(object sender, EventArgs e) => CountStockDialog.Run(FindForm(), (dgvMain.Selected<Row>())?.Item);

        private void btnAddItem_Click(object sender, EventArgs e) => MainShellForm.Current?.OpenPanel(new AddItemPanel());
    }
}
