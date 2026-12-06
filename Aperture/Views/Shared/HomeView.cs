using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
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
        private const int MaxRows = 8;

        /// <summary>One row of "Needs you today": who, what, its status, and the one action.</summary>
        private sealed class NeedRow
        {
            public string CustomerName { get; set; }
            public string What { get; set; }
            public string Status { get; set; }
            public string Kind { get; set; }      // colors the pill ("complaint": Open is red)
            public string Action { get; set; }
            public int CustomerId { get; set; }
            public int RecordId { get; set; }
            public string Type { get; set; }      // complaint, ready, inquiry, setup-categories, setup-staff, user
        }

        private sealed class SaleRow
        {
            public string ReceiptNo { get; set; }
            public int CustomerId { get; set; }
            public string CustomerName { get; set; }
            public decimal Total { get; set; }
        }

        private int _needsTotal;

        public HomeView()
        {
            InitializeComponent();
            AppEvents.Changed += OnChanged;
            Disposed += (s, e) => AppEvents.Changed -= OnChanged;
        }

        private static bool IsAdmin => Session.Role == Roles.AdminClient;
        private static bool IsManager => Session.Role == Roles.Manager;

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
            pnlBigNums.Visible = !Session.IsInRole(Roles.Staff);              // Staff see their list without the numbers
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
            dgvNeeds.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(NeedRow.CustomerName), HeaderText = IsAdmin ? "Who" : "Customer", Name = "colCustomer", FillWeight = 95, MinimumWidth = 120 });
            dgvNeeds.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(NeedRow.What), HeaderText = "What", Name = "colWhat", FillWeight = 230, MinimumWidth = 180 });
            dgvNeeds.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(NeedRow.Status), HeaderText = "Status", Name = "colStatus", FillWeight = 62, MinimumWidth = 90 });
            dgvNeeds.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(NeedRow.Kind), Name = "colKind", Visible = false });
            dgvNeeds.Columns.Add(new DataGridViewButtonColumn { DataPropertyName = nameof(NeedRow.Action), HeaderText = "", Name = "colAction", FillWeight = 62, MinimumWidth = 122 });
            dgvSales.AutoGenerateColumns = false;
            dgvSales.Columns.Clear();
            dgvSales.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(SaleRow.CustomerName), Name = "colSaleCustomer", FillWeight = 60 });
            var total = new DataGridViewTextBoxColumn { DataPropertyName = nameof(SaleRow.Total), Name = "colSaleTotal", FillWeight = 40 };
            total.DefaultCellStyle.Format = UiBinding.Money;
            total.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            dgvSales.Columns.Add(total);
        }

        protected override async Task<int> LoadPageAsync(string query, int page, int size, CancellationToken ct)
        {
            var numbers = IsAdmin || IsManager ? LoadNumbersAsync(ct) : Task.CompletedTask;
            var needs = IsAdmin ? LoadSetupAsync(ct) : LoadNeedsAsync(ct);
            var sales = IsAdmin ? Task.CompletedTask : LoadTodaysSalesAsync(ct);
            await Task.WhenAll(numbers, needs, sales);
            return _needsTotal;
        }

        // ---------------- the four numbers (Manager, Admin Client) ----------------
        private async Task LoadNumbersAsync(CancellationToken ct)
        {
            var today = DateTime.Today;
            var monthStart = new DateTime(today.Year, today.Month, 1);
            var lastStart = monthStart.AddMonths(-1);
            var lastEnd = monthStart.AddDays(-1);
            var lastName = lastStart.ToString("MMMM", CultureInfo.InvariantCulture);

            var salesNow = ApiClient.GetAsync<SalePage>(Lookups.Url("tenant/sales", null, 1, 1, ("from", monthStart), ("status", "Recorded")), ct);
            var salesBefore = ApiClient.GetAsync<SalePage>(Lookups.Url("tenant/sales", null, 1, 1, ("from", lastStart), ("to", lastEnd), ("status", "Recorded")), ct);
            var newNow = Lookups.PageAsync<CustomerSummary>("tenant/customers", null, 1, 1, ct, ("addedFrom", monthStart), ("includeInactive", true));
            var newBefore = Lookups.PageAsync<CustomerSummary>("tenant/customers", null, 1, 1, ct, ("addedFrom", lastStart), ("addedTo", lastEnd), ("includeInactive", true));
            var open = Lookups.PageAsync<ComplaintView>("tenant/complaints", null, 1, 1, ct, ("openOnly", true));
            var waiting = Lookups.PageAsync<InquiryView>("tenant/inquiries", null, 1, 1, ct, ("status", "Waiting for Stock"));
            var follow = ApiClient.GetAsync<FollowUpSummary>("tenant/follow-ups?scope=everyone&size=1", ct);
            await Task.WhenAll(salesNow, salesBefore, newNow, newBefore, open, waiting, follow);

            var s1 = salesNow.Result.TotalAmount;
            var s0 = salesBefore.Result.TotalAmount;
            var salesChange = s0 == 0 ? (s1 == 0 ? $"No sales in {lastName}" : $"▲ new since {lastName}")
                : $"{(s1 >= s0 ? "▲" : "▼")} {Math.Abs((s1 - s0) / s0 * 100):0}% vs {lastName}";
            var n1 = newNow.Result.Total;
            var n0 = newBefore.Result.Total;
            var overdue = follow.Result.Complaints.Overdue;
            var ready = follow.Result.ReadyToCall.Total;
            BigNumbers.SetBigNums(pnlBigNums, new[]
            {
                new BigNum(Compact(s1), "Sales this month", salesChange, s1 >= s0 ? Trend.Up : Trend.Down),
                new BigNum(n1.ToString("N0"), "New customers", n1 == n0 ? $"Same as {lastName}" : $"{(n1 > n0 ? "▲" : "▼")} {Math.Abs(n1 - n0)} vs {lastName}",
                    n1 > n0 ? Trend.Up : n1 < n0 ? Trend.Down : Trend.Flat),
                new BigNum(open.Result.Total.ToString("N0"), "Open complaints", overdue == 0 ? "None past the time limit" : $"{overdue} past the time limit",
                    overdue == 0 ? Trend.Flat : Trend.Down),
                new BigNum(waiting.Result.Total.ToString("N0"), "Waiting for stock", ready == 0 ? "Nothing back in stock yet" : $"{ready} ready to call", Trend.Flat),
            });
        }

        /// <summary>₱486k, ₱1.2M, ₱950: short enough for the big number row.</summary>
        private static string Compact(decimal amount) =>
            amount >= 1_000_000 ? $"₱{amount / 1_000_000:0.#}M" : amount >= 1_000 ? $"₱{amount / 1_000:0}k" : $"₱{amount:0}";

        // ---------------- Needs you today (Staff and Manager) ----------------
        private async Task LoadNeedsAsync(CancellationToken ct)
        {
            // Staff get their own items ("mine"); a Manager gets the whole store.
            var f = await ApiClient.GetAsync<FollowUpPage>($"tenant/follow-ups?scope={(IsManager ? "everyone" : "mine")}&size={MaxRows}", ct);
            var complaints = f.Complaints.Items.Select(c => new NeedRow
            {
                CustomerName = c.CustomerName, CustomerId = c.CustomerId, RecordId = c.ComplaintId, Type = "complaint", Kind = "complaint",
                What = $"Complaint · {Short(c.Details)} · {c.Priority}", Status = c.Overdue ? "Overdue" : c.Status,
                // only a Manager resolves a High complaint; Staff mark it in progress so a Manager sees it (plan 7)
                Action = !IsManager && c.Priority == "High" ? "Mark in progress" : "Resolve"
            }).ToList();
            var ready = f.ReadyToCall.Items.Select(r => new NeedRow
            {
                CustomerName = r.CustomerName, CustomerId = r.CustomerId, RecordId = r.InquiryId, Type = "ready",
                What = $"{r.ItemName} is back · {Days(r.WaitedDays)}", Status = "Ready to call", Action = "Mark contacted"
            }).ToList();
            var inquiries = f.Inquiries.Items.Select(i => new NeedRow
            {
                CustomerName = i.CustomerName, CustomerId = i.CustomerId, RecordId = i.InquiryId, Type = "inquiry", Kind = "inquiry",
                What = $"Inquiry · {Short(i.Subject)} · {Days(i.AgeDays)}", Status = "Open", Action = "Follow up"
            }).ToList();

            // Staff: items back in stock, their complaints, their inquiries. Manager: High complaints past the limit at the top.
            var urgent = IsManager ? complaints.Where(c => c.Status == "Overdue" && c.What.EndsWith("· High")).ToList() : new List<NeedRow>();
            var rows = urgent.Concat(ready).Concat(complaints.Except(urgent)).Concat(inquiries).Take(MaxRows).ToList();
            _needsTotal = f.Total;
            dgvNeeds.DataSource = rows;
            lblNeedsCount.Text = f.Total > 0 ? f.Total.ToString("N0") : "";
            lblNeedsSort.Text = rows.Count == 0 ? "" : IsManager ? "High complaints past the time limit first, then oldest" : "Back in stock first, then oldest";
            lblNeedsMore.Text = f.Total > rows.Count ? $"{f.Total - rows.Count} more in Follow-ups" : "";
            LayoutCardHeads();
        }

        // ---------------- Admin Client: setup reminders and sign-ins ----------------
        private async Task LoadSetupAsync(CancellationToken ct)
        {
            var categories = Lookups.PageAsync<Category>("tenant/categories", null, 1, 1, ct);
            var users = ApiClient.GetAsync<Paged<UserView>>(Lookups.Url("tenant/users", null, 1, 100), ct);
            await Task.WhenAll(categories, users);
            var rows = new List<NeedRow>();
            if (categories.Result.Total == 0)
                rows.Add(new NeedRow { CustomerName = "Setup", What = "Add your categories", Status = "Pending", Action = "Open Store settings", Type = "setup-categories" });
            if (!users.Result.Items.Any(u => u.Role == Roles.Staff))
                rows.Add(new NeedRow { CustomerName = "Setup", What = "Add your first staff account", Status = "Pending", Action = "Open Users", Type = "setup-staff" });
            var cutoff = DateTime.UtcNow.AddDays(-14);
            foreach (var u in users.Result.Items.Where(u => u.IsActive && u.UserId != Session.UserId && (u.LastSignInAt == null || u.LastSignInAt < cutoff)))
                rows.Add(new NeedRow
                {
                    CustomerName = u.FullName, Type = "user", Action = "Open Users", Status = u.RoleName,
                    What = u.LastSignInAt == null ? "Has never signed in" : $"Last signed in {u.LastSignInAt.Value.ToLocalTime():MMM d} · over 14 days ago"
                });
            _needsTotal = rows.Count;
            dgvNeeds.Columns["colStatus"].HeaderText = "STATUS";
            dgvNeeds.DataSource = rows.Take(MaxRows).ToList();
            lblNeedsCount.Text = rows.Count > 0 ? rows.Count.ToString("N0") : "";
            lblNeedsSort.Text = rows.Count == 0 ? "" : "Setup first, then people who have not signed in for 14 days";
            lblNeedsMore.Text = rows.Count > MaxRows ? $"{rows.Count - MaxRows} more in Users" : "";
            LayoutCardHeads();
        }

        // ---------------- Today's sales (Staff and Manager) ----------------
        private async Task LoadTodaysSalesAsync(CancellationToken ct)
        {
            var today = DateTime.Today;
            var page = await ApiClient.GetAsync<SalePage>(Lookups.Url("tenant/sales", null, 1, MaxRows, ("from", today), ("to", today), ("status", "Recorded")), ct);
            dgvSales.DataSource = page.Items.Select(s => new SaleRow { ReceiptNo = s.ReceiptNo, CustomerId = s.CustomerId, CustomerName = s.CustomerName, Total = s.Total }).ToList();
            lblSalesCount.Text = page.Total > 0 ? page.Total.ToString("N0") : "";
            lblSalesTotal.Text = "₱" + page.TotalAmount.ToString("#,##0.00", CultureInfo.InvariantCulture);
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
            if (e.RowIndex < 0 || !(dgvNeeds.Rows[e.RowIndex].DataBoundItem is NeedRow row)) return;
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
                    if (await RunApiAsync(() => ApiClient.PostAsync($"tenant/waitlist/{row.RecordId}/status", new { status = "Contacted" }))) await RefreshAsync();
                    break;
                case "setup-categories": shell?.Open(Feature.StoreSettings); break;
                default: shell?.Open(Feature.Users); break;
            }
        }

        private void dgvSales_CellClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex >= 0 && dgvSales.Rows[e.RowIndex].DataBoundItem is SaleRow row)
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

        private static string Short(string text) => string.IsNullOrEmpty(text) ? "" : text.Length <= 28 ? text : text.Substring(0, 27).TrimEnd() + "…";
        private static string Days(int days) => days == 1 ? "1 day" : $"{days} days";
    }
}
