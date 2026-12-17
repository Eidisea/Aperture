using System;
using System.Drawing;
using System.Linq;
using System.Threading;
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

namespace Aperture_CRM.Views.Shared.CustomerManagement.ManageItemAvailability
{
    /// <summary>
    /// Stock (plan 5.9; UI Guide S6): what is on the shelf at this branch. Item, Category, On hand, Status (In stock,
    /// Low stock, Out of stock), Waiting. Search item or category; filter Status. Count stock (Staff and Manager) and
    /// Add item (Manager). Services have no stock and are not listed. A row opens the item panel.
    /// Unit price (to quote at the counter) and two row actions: + Waitlist (log an inquiry for the item) and Request stock
    /// (an On order request, with its expected date once known). No suppliers or reorder levels.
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
            // one toolbar row (as Sales and Customers): search, then Status as a dropdown
            lblFilter.Visible = false;
            FilterBar.Use(cboStatus, t => t == "All" ? "Status" : t);
            FilterBar.CountInStrip(flpFilters, lblCount);
            pnlTools.Resize += (s, e) => LayoutTools();
            LayoutTools();
            AddColumns();
            return RefreshAsync();
        }

        private void LayoutTools()
        {
            FilterBar.Row(txtSearch, new Control[] { cboStatus });
            var height = txtSearch.Bottom + UiTheme.Px(this, 8);
            if (pnlTools.Height != height) pnlTools.Height = height;
        }

        // ---------------- Unit price and the row actions ----------------
        private DataGridViewTextBoxColumn _colPrice;
        private DataGridViewButtonColumn _colWait, _colRestock;
        private int _hover = -1;

        private void AddColumns()
        {
            _colPrice = new DataGridViewTextBoxColumn { Name = "colUnitPrice", DataPropertyName = nameof(ItemListRow.UnitPrice), HeaderText = "Unit price",
                FillWeight = 85F, MinimumWidth = 96, SortMode = DataGridViewColumnSortMode.NotSortable };
            _colPrice.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            _colPrice.HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleRight;
            _colWait = new DataGridViewButtonColumn { Name = "colWaitAction", DataPropertyName = nameof(ItemListRow.WaitAction), HeaderText = "",
                FillWeight = 70F, MinimumWidth = 84, SortMode = DataGridViewColumnSortMode.NotSortable, FlatStyle = FlatStyle.Flat };
            _colRestock = new DataGridViewButtonColumn { Name = "colRestockAction", DataPropertyName = nameof(ItemListRow.RestockAction), HeaderText = "Restock",
                FillWeight = 95F, MinimumWidth = 112, SortMode = DataGridViewColumnSortMode.NotSortable, FlatStyle = FlatStyle.Flat };
            dgvMain.Columns.Insert(colCategoryName.Index + 1, _colPrice);
            dgvMain.Columns.Add(_colWait);
            dgvMain.Columns.Add(_colRestock);
            dgvMain.CellPainting += PaintActions;
            dgvMain.CellMouseEnter += (s, e) => { if (e.RowIndex != _hover) { var old = _hover; _hover = e.RowIndex; if (old >= 0 && old < dgvMain.RowCount) dgvMain.InvalidateRow(old); if (_hover >= 0) dgvMain.InvalidateRow(_hover); } };
            dgvMain.MouseLeave += (s, e) => { var old = _hover; _hover = -1; if (old >= 0 && old < dgvMain.RowCount) dgvMain.InvalidateRow(old); };
        }

        private void PaintActions(object sender, DataGridViewCellPaintingEventArgs e)
        {
            if (e.RowIndex < 0 || e.ColumnIndex < 0) return;
            var col = dgvMain.Columns[e.ColumnIndex];
            if (col != _colWait && col != _colRestock) return;
            if (!(dgvMain.Rows[e.RowIndex].DataBoundItem is ItemListRow row)) return;
            var selected = (e.State & DataGridViewElementStates.Selected) != 0;
            if (!selected && e.RowIndex == _hover) e.CellStyle.BackColor = Tokens.RowHover;
            e.PaintBackground(e.CellBounds, selected);
            var text = col == _colWait ? row.WaitAction : row.RestockAction;
            if (col == _colRestock && ManageItemAvailabilityClient.IsOnOrder(text))
            {
                // the On order state: an amber dot and the words, not a button
                int px(float v) => UiTheme.Px(this, v);
                var d = px(7);
                var x = e.CellBounds.X + px(Tokens.S2) + px(2);
                var y = e.CellBounds.Y + (e.CellBounds.Height - d) / 2;
                UiTheme.Hq(e.Graphics);
                using (var dot = new SolidBrush(Tokens.Amber)) e.Graphics.FillEllipse(dot, x, y, d, d);
                TextRenderer.DrawText(e.Graphics, text, UiTheme.Font(Tokens.Caption, this),
                    new Rectangle(x + d + px(6), e.CellBounds.Y, e.CellBounds.Right - x - d - px(8), e.CellBounds.Height), Tokens.TextLabel,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);
            }
            else RowActions.Paint(e.Graphics, e.CellBounds, text, false, this);
            e.Handled = true;
        }

        private async void RunRowAction(ItemListRow row, DataGridViewColumn col)
        {
            if (col == _colWait)
            {
                // + Waitlist: log an inquiry for this item; the panel picks the waitlist status for an item that is out
                MainShellForm.Current?.OpenPanel(new Aperture_CRM.Views.Shared.CustomerManagement.LogCustomerInteraction.LogInteractionPanel(null, "Inquiry", row.Item));
                return;
            }
            if (ManageItemAvailabilityClient.IsOnOrder(row.RestockAction)) { OpenSelected(); return; }   // the panel sets the date or cancels
            try
            {
                ClearError();
                await _client.RequestRestockAsync(row.ProductId);
                AppEvents.Raise(AppEvents.Stock);
                // the item panel shows the On order state, where the expected date is set or the request cancelled
                MainShellForm.Current?.OpenPanel(new ItemPanel(row.ProductId));
            }
            catch (ApiException ex) { ShowError(ex.Message); }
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
            if (e.RowIndex < 0) return;
            var col = dgvMain.Columns[e.ColumnIndex];
            if ((col == _colWait || col == _colRestock) && dgvMain.Rows[e.RowIndex].DataBoundItem is ItemListRow row) { RunRowAction(row, col); return; }
            OpenSelected();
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
