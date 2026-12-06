using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using Aperture_CRM.Controllers;
using Aperture_CRM.Models.Rows;
using Aperture_CRM.Models;
using Aperture_CRM.Services;
using Aperture_CRM.Themes;
using Aperture_CRM.Views.Log_Customer_Interaction;
using Aperture_CRM.Views.Manage_Customers;
using Aperture_CRM.Views.Record_Customer_Transaction;
using Aperture_CRM.Views.Shared.Base;
using Aperture_CRM.Views.Shared.Components;

namespace Aperture_CRM.Views.Shared
{
    /// <summary>
    /// Home (plan 5.2, UI Guide S1): a large greeting with the full date, Record sale and Log interaction, then the
    /// role's work. Staff: items back in stock, their open complaints, their inquiries 3+ days old, today's sales.
    /// Manager: the same for the whole store, High complaints past the time limit first, and the four numbers.
    /// Admin Client: the four numbers, setup reminders until done, users who have not signed in for 14 days.
    /// </summary>
    public partial class HomeView : ViewBase
    {
        private readonly HomeController _controller = new HomeController();
        private readonly LogCustomerInteractionController _interactions = new LogCustomerInteractionController();

        private int _needsTotal;

        public HomeView()
        {
            InitializeComponent();
            AppEvents.Changed += OnChanged;
            Disposed += (s, e) => AppEvents.Changed -= OnChanged;
        }

        private bool IsAdmin => _controller.IsAdmin;

        private async void OnChanged(string what)
        {
            if (!IsDisposed && Visible) await RefreshAsync();
        }

        protected override async Task OnFirstShownAsync()
        {
            var hour = DateTime.Now.Hour;
            var part = hour < 12 ? "morning" : hour < 18 ? "afternoon" : "evening";
            var first = (Session.FullName ?? "").Split(' ').FirstOrDefault() ?? "";
            lblTitle.Text = $"Good {part}, {first}";
            lblSubtitle.Text = $"It's {DateTime.Today.ToString("dddd, d MMMM yyyy", CultureInfo.InvariantCulture)} · {(Session.BranchId == 1 ? "Main Branch" : "Branch " + Session.BranchId)}";
            lblSubtitle.Top = lblTitle.Bottom + UiTheme.Px(this, 4);   // the large greeting needs more room above its date line
            pnlTop.Height = lblSubtitle.Bottom + UiTheme.Px(this, Tokens.S4);
            btnRecordSale.Visible = btnLogInteraction.Visible = !IsAdmin;   // the Admin Client does not record sales
            pnlBigNums.Visible = !_controller.HidesNumberRow;                 // Staff see their list without the numbers
            if (IsAdmin)
            {
                lblNeedsTitle.Text = "Needs you today";
                lblNeedsLink.Text = "Open Users";
                tlpBody.ColumnStyles[0] = new ColumnStyle(SizeType.Percent, 100F);
                tlpBody.ColumnStyles[1] = new ColumnStyle(SizeType.Absolute, 0F);
                pnlSales.Visible = false;
            }
            else lblNeedsLink.Text = "Open Follow-ups";
            lblSalesLink.Text = "Open Sales";
            BuildColumns();
            await RefreshAsync();
        }

        private void BuildColumns()
        {
            dgvNeeds.AutoGenerateColumns = false;
            dgvNeeds.Columns.Clear();
            dgvNeeds.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(HomeNeedRow.CustomerName), HeaderText = IsAdmin ? "Who" : "Customer", Name = "colCustomer", FillWeight = 95, MinimumWidth = 120 });
            dgvNeeds.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(HomeNeedRow.What), HeaderText = "What", Name = "colWhat", FillWeight = 230, MinimumWidth = 180 });
            dgvNeeds.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(HomeNeedRow.Status), HeaderText = "Status", Name = "colStatus", FillWeight = 62, MinimumWidth = 90 });
            dgvNeeds.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(HomeNeedRow.Kind), Name = "colKind", Visible = false });
            dgvNeeds.Columns.Add(new DataGridViewButtonColumn { DataPropertyName = nameof(HomeNeedRow.Action), HeaderText = "", Name = "colAction", FillWeight = 62, MinimumWidth = 122 });
            dgvSales.AutoGenerateColumns = false;
            dgvSales.Columns.Clear();
            dgvSales.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(HomeSaleRow.CustomerName), Name = "colSaleCustomer", FillWeight = 60 });
            var total = new DataGridViewTextBoxColumn { DataPropertyName = nameof(HomeSaleRow.Total), Name = "colSaleTotal", FillWeight = 40 };
            total.DefaultCellStyle.Format = UiBinding.Money;
            total.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            dgvSales.Columns.Add(total);
        }

        protected override async Task<int> LoadPageAsync(string query, int page, int size, CancellationToken ct)
        {
            var numbers = _controller.ShowsNumbers ? LoadNumbersAsync(ct) : Task.CompletedTask;
            var needs = IsAdmin ? LoadSetupAsync(ct) : LoadNeedsAsync(ct);
            var sales = IsAdmin ? Task.CompletedTask : LoadTodaysSalesAsync(ct);
            await Task.WhenAll(numbers, needs, sales);
            return _needsTotal;
        }

        // ---------------- the four numbers (Manager, Admin Client) ----------------
        private async Task LoadNumbersAsync(CancellationToken ct) => BigNumbers.SetBigNums(pnlBigNums, await _controller.NumbersAsync(ct));

        // ---------------- Needs you today (Staff and Manager); Admin Client: setup reminders and sign-ins ----------------
        private async Task LoadNeedsAsync(CancellationToken ct) => ShowNeeds(await _controller.NeedsAsync(ct));

        private async Task LoadSetupAsync(CancellationToken ct)
        {
            var needs = await _controller.SetupAsync(ct);
            dgvNeeds.Columns["colStatus"].HeaderText = "STATUS";
            ShowNeeds(needs);
        }

        private void ShowNeeds(HomeNeeds needs)
        {
            _needsTotal = needs.Total;
            dgvNeeds.DataSource = needs.Rows;
            lblNeedsCount.Text = needs.Total > 0 ? needs.Total.ToString("N0") : "";
            lblNeedsSort.Text = needs.Sort;
            lblNeedsMore.Text = needs.More;
            LayoutCardHeads();
        }

        // ---------------- Today's sales (Staff and Manager) ----------------
        private async Task LoadTodaysSalesAsync(CancellationToken ct)
        {
            var (rows, total, amount) = await _controller.TodaysSalesAsync(ct);
            dgvSales.DataSource = rows;
            lblSalesCount.Text = total > 0 ? total.ToString("N0") : "";
            lblSalesTotal.Text = "₱" + amount.ToString("#,##0.00", CultureInfo.InvariantCulture);
            LayoutCardHeads();
        }

        /// <summary>The count sits just after each card's title.</summary>
        private void LayoutCardHeads()
        {
            var gap = UiTheme.Px(this, Tokens.S2);
            lblNeedsCount.Left = lblNeedsTitle.Right + gap;
            lblSalesCount.Left = lblSalesTitle.Right + gap;
        }

        // ---------------- one action per row; the row opens the record's panel ----------------
        private async void dgvNeeds_CellClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0 || !(dgvNeeds.Rows[e.RowIndex].DataBoundItem is HomeNeedRow row)) return;
            var shell = MainShellForm.Current;
            if (dgvNeeds.Columns[e.ColumnIndex].Name != "colAction")
            {
                if (row.CustomerId > 0) shell?.OpenPanel(new CustomerPanel(row.CustomerId));
                else if (row.Type == "setup-categories") shell?.Open(Feature.StoreSettings);
                else shell?.Open(Feature.Users);
                return;
            }
            switch (row.Type)
            {
                case "complaint":
                case "inquiry":
                    shell?.OpenPanel(new InteractionPanel(row.Type == "complaint" ? InteractionPanel.Complaint : InteractionPanel.Inquiry, row.RecordId));
                    break;
                case "ready":
                    if (await RunApiAsync(() => _interactions.SetWaitlistStatusAsync(row.RecordId, "Contacted"))) await RefreshAsync();
                    break;
                case "setup-categories": shell?.Open(Feature.StoreSettings); break;
                default: shell?.Open(Feature.Users); break;
            }
        }

        private void dgvSales_CellClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex >= 0 && dgvSales.Rows[e.RowIndex].DataBoundItem is HomeSaleRow row)
                MainShellForm.Current?.OpenPanel(new SalePanel(row.ReceiptNo));
        }

        private void lblNeedsLink_Click(object sender, EventArgs e) => MainShellForm.Current?.Open(IsAdmin ? Feature.Users : Feature.FollowUps);
        private void lblNeedsMore_Click(object sender, EventArgs e) => lblNeedsLink_Click(sender, e);
        private void lblSalesLink_Click(object sender, EventArgs e) => MainShellForm.Current?.Open(Feature.Transactions);

        private void btnRecordSale_Click(object sender, EventArgs e) => MainShellForm.Current?.OpenPanel(new RecordSalePanel((PickItem)null));
        private void btnLogInteraction_Click(object sender, EventArgs e) => MainShellForm.Current?.OpenPanel(new LogInteractionPanel((PickItem)null));

        protected override string EmptyText() => IsAdmin
            ? "You're all set. Reminders and people who have not signed in will appear here."
            : "You're all caught up. New follow-ups will appear here.";

    }
}
