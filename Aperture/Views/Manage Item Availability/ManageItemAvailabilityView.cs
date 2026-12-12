using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using Aperture_CRM.Models.Rows;
using Aperture_CRM.Models;
using Aperture_CRM.Services;
using Aperture_CRM.Views.Shared.Base;
using Aperture_CRM.Views.Shared.Components;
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
        private readonly ManageItemAvailabilityClient _client = new ManageItemAvailabilityClient();

        public ManageItemAvailabilityView()
        {
            InitializeComponent();
            AppEvents.Changed += OnChanged;
            Disposed += (s, e) => AppEvents.Changed -= OnChanged;
        }

        protected override string CountNoun => "items";

        protected override Task OnFirstShownAsync()
        {
            cboStatus.BindStrings(ManageItemAvailabilityClient.StatusLabels, "All");
            btnAddItem.Visible = _client.CanAddItem;   // Manager only; Staff count stock
            FilterPills.Build(pnlTools, txtSearch, lblCount,   // U10: Status as pills
                new FilterPills.Group { Combo = cboStatus, Label = lblFilter, Commit = () => cboStatus_SelectionChangeCommitted(cboStatus, EventArgs.Empty) });
            return RefreshAsync();
        }

        private async void OnChanged(string what)
        {
            if ((AppEvents.Is(what, AppEvents.Stock) || AppEvents.Is(what, AppEvents.Sales) || AppEvents.Is(what, AppEvents.Interactions)) && !IsDisposed) await RefreshWhenShownAsync();
        }

        protected override async Task<int> LoadPageAsync(string query, int page, int size, CancellationToken ct)
        {
            var (rows, total) = await _client.PageAsync(query, page, size, ct, FilterValue("status"));
            dgvMain.ShowRows(rows);
            return total;
        }

        protected override string EmptyText() => !string.IsNullOrEmpty(Query)
            ? $"No items match \"{Query}\"."
            : IsFiltered ? "No items with this status." : "No items yet.";

        // ---------------- filter ----------------
        private void cboStatus_SelectionChangeCommitted(object sender, EventArgs e)
        {
            var label = (string)cboStatus.SelectedItem;
            SetFilter("status", "Status: " + label, _client.StatusValue(label));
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
