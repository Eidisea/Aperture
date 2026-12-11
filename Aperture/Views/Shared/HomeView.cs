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
            if (!IsDisposed) await RefreshWhenShownAsync();
        }

        protected override async Task OnFirstShownAsync()
        {
            var hour = DateTime.Now.Hour;
            var part = hour < 12 ? "morning" : hour < 18 ? "afternoon" : "evening";
            lblTitle.Text = $"Good {part}, {_controller.FirstName}";
            ShowDateLine();
            if (MainShellForm.Current is MainShellForm shell)
            {
                shell.BranchesLoaded += ShowDateLine;   // the branch names arrive just after sign-in
                Disposed += (s, e) => shell.BranchesLoaded -= ShowDateLine;
            }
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
            dgvNeeds.AutoGenerateColumns = dgvSales.AutoGenerateColumns = false;   // the designer's columns only
            colCustomer.HeaderText = IsAdmin ? "WHO" : "CUSTOMER";   // headers show in capitals (UiTheme)
        }

        /// <summary>One request for the numbers, Needs you today and today's sales (plus the Admin Client's setup call).</summary>
        /// <summary>"It's Saturday, 12 December 2026 · IT Park Branch": the date and the branch the numbers are for.</summary>
        private void ShowDateLine()
        {
            if (IsDisposed) return;
            lblSubtitle.Text = $"It's {DateTime.Today.ToString("dddd, d MMMM yyyy", CultureInfo.InvariantCulture)} · {_controller.BranchName}";
        }

        protected override async Task<int> LoadPageAsync(string query, int page, int size, CancellationToken ct)
        {
            ShowDateLine();   // the top-bar branch may have changed
            var home = _controller.HomeAsync(ct);
            var setup = IsAdmin ? LoadSetupAsync(ct) : Task.CompletedTask;
            await Task.WhenAll(home, setup);
            if (ct.IsCancellationRequested) return _needsTotal;
            var h = home.Result;
            // ---------------- the four numbers (Manager, Admin Client) ----------------
            if (_controller.ShowsNumbers && h.Numbers != null) BigNumbers.SetBigNums(pnlBigNums, _controller.Numbers(h));
            // ---------------- Needs you today and today's sales (Staff and Manager) ----------------
            if (!IsAdmin && h.Needs != null) ShowNeeds(_controller.Needs(h.Needs));
            if (!IsAdmin && h.TodaySales != null) ShowTodaysSales(h.TodaySales);
            MainShellForm.Current?.ShowCounts(h.Counts);   // the badge, Shortcuts and bell: no second call
            return _needsTotal;
        }

        // ---------------- Admin Client: setup reminders and sign-ins ----------------
        private async Task LoadSetupAsync(CancellationToken ct)
        {
            var needs = await _controller.SetupAsync(ct);
            colStatus.HeaderText = "STATUS";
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
        private void ShowTodaysSales(SalePage page)
        {
            var (rows, total, amount) = _controller.TodaysSales(page);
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
