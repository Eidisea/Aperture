using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using Aperture_CRM.Controllers;
using Aperture_CRM.Models.Rows;
using Aperture_CRM.Models;
using Aperture_CRM.Services;
using Aperture_CRM.Views.Shared.Base;
using Aperture_CRM.Views.Shared;

namespace Aperture_CRM.Views.Manage_Item_Availability
{
    /// <summary>
    /// Stock (plan 5.9; UI Guide S6): what is on the shelf at this branch. Item, Category, On hand, Status (In stock,
    /// Low stock, Out of stock), Waiting. Search item or category; filter Status. Count stock (Staff and Manager) and
    /// Add item (Manager). Services have no stock and are not listed. A row opens the item panel.
    /// No prices, suppliers or reorder levels.
    /// </summary>
    public partial class ManageItemAvailabilityView : ViewBase
    {
        private readonly ManageItemAvailabilityController _controller = new ManageItemAvailabilityController();

        public ManageItemAvailabilityView()
        {
            InitializeComponent();
            AppEvents.Changed += OnChanged;
            Disposed += (s, e) => AppEvents.Changed -= OnChanged;
        }

        protected override string CountNoun => "items";

        protected override Task OnFirstShownAsync()
        {
            cboStatus.BindStrings(ManageItemAvailabilityController.StatusLabels, "All");
            btnAddItem.Visible = _controller.CanAddItem;   // Manager only; Staff count stock
            return RefreshAsync();
        }

        private async void OnChanged(string what)
        {
            if ((what == AppEvents.Stock || what == AppEvents.Sales || what == AppEvents.Interactions) && !IsDisposed) await RefreshAsync();
        }

        protected override async Task<int> LoadPageAsync(string query, int page, int size, CancellationToken ct)
        {
            var (rows, total) = await _controller.PageAsync(query, page, size, ct, FilterValue("status"));
            dgvMain.ShowRows(rows,
                new Col(nameof(ItemListRow.ProductName), "Item", weight: 210),
                new Col(nameof(ItemListRow.CategoryName), "Category", weight: 110),
                new Col(nameof(ItemListRow.QuantityOnHand), "On hand", weight: 60),
                new Col(nameof(ItemListRow.Status), "Status", weight: 90),
                new Col(nameof(ItemListRow.Waiting), "Waiting", weight: 60));
            foreach (var name in new[] { nameof(ItemListRow.QuantityOnHand), nameof(ItemListRow.Waiting) })
                if (dgvMain.Columns["col" + name] is DataGridViewColumn c) c.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            return total;
        }

        protected override string EmptyText() => !string.IsNullOrEmpty(Query)
            ? $"No items match \"{Query}\". Check the spelling, or search the category."
            : FilterValue("status") != null ? "No items with this status." : "No items yet. A manager adds them with Add item.";

        // ---------------- filter ----------------
        private void cboStatus_SelectionChangeCommitted(object sender, EventArgs e)
        {
            var label = (string)cboStatus.SelectedItem;
            SetFilter("status", "Status: " + label, _controller.StatusValue(label));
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
            if (dgvMain.Selected<ItemListRow>() is ItemListRow row) MainShellForm.Current?.OpenPanel(new ItemPanel(row.ProductId));
        }

        private void btnCount_Click(object sender, EventArgs e) => CountStockDialog.Run(FindForm(), (dgvMain.Selected<ItemListRow>())?.Item);

        private void btnAddItem_Click(object sender, EventArgs e) => MainShellForm.Current?.OpenPanel(new AddItemPanel());
    }
}
