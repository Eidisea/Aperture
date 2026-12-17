using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using Aperture_CRM.Services;
using Aperture_CRM.Themes;
using Aperture_CRM.Views.Shared.Base;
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
using Aperture_CRM.Views.Shared.CustomerManagement.LogCustomerInteraction;
using Aperture_CRM.Views.Shared.CustomerManagement.ManageCustomers;
using Aperture_CRM.Views.Shared.CustomerManagement.RecordCustomerTransaction;

namespace Aperture_CRM.Views.Shared
{
    /// <summary>
    /// Home (plan 5.2, UI Guide S1): a large greeting with the full date, Record sale and Log interaction, then the
    /// role's work. Staff: items back in stock, their open complaints, their inquiries 3+ days old, today's sales.
    /// Manager: the same for the whole store, High complaints past the time limit first, and the four numbers.
    /// Admin Client: the four numbers, setup reminders until done, users who have not signed in for 14 days.
    /// U3 (redesign spec, Home): a Manager gets the sage summary band (seven days of sales, then Sales today, This month,
    /// Open complaints and Waiting for stock, each opening its records). Needs you today shows each row on two lines and
    /// the row's action, with its letter key, on the row under the mouse or the selected row; Mark contacted waits
    /// 5 seconds with Undo. Today's sales is a register: newest first, voided receipts muted and struck, a by-payment total.
    /// </summary>
    public partial class HomeView : ViewBase
    {
        private readonly HomeClient _client = new HomeClient();
        private readonly LogCustomerInteractionClient _interactions = new LogCustomerInteractionClient();

        private int _needsTotal;
        private SummaryBand _band;                 // Manager
        private int _needsHover = -1, _salesHover = -1;
        private Control _payments;                 // the by-payment lines over Total today
        private List<(string Payment, decimal Amount, int Count)> _byPayment = new List<(string, decimal, int)>();
        private string _paymentsNote = "";

        public HomeView()
        {
            InitializeComponent();
            AppEvents.Changed += OnChanged;
            Disposed += (s, e) => AppEvents.Changed -= OnChanged;
        }

        private bool IsAdmin => _client.IsAdmin;

        private async void OnChanged(string what)
        {
            if (!IsDisposed) await RefreshWhenShownAsync();
        }

        protected override async Task OnFirstShownAsync()
        {
            ShowDateLine();
            if (MainShellForm.Current is MainShellForm shell)
            {
                shell.BranchesLoaded += ShowDateLine;   // the branch names arrive just after sign-in
                Disposed += (s, e) => shell.BranchesLoaded -= ShowDateLine;
            }
            lblSubtitle.Top = lblTitle.Bottom + UiTheme.Px(this, 4);   // the large title needs more room above its line
            pnlTop.Height = lblSubtitle.Bottom + UiTheme.Px(this, Tokens.S4);
            btnRecordSale.Visible = btnLogInteraction.Visible = !IsAdmin;   // the Admin Client does not record sales
            pnlBigNums.Visible = !_client.HidesNumberRow;                 // Staff see their list without the numbers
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
            if (_client.ShowsBand)
            {
                _band = new SummaryBand { Dock = DockStyle.Top, Height = UiTheme.Px(this, Tokens.HBand) };
                Controls.Add(_band);
                Controls.SetChildIndex(_band, Controls.GetChildIndex(pnlBigNums));
                pnlBigNums.Visible = false;
            }
            BuildColumns();
            SetUpNeeds();
            SetUpSales();
            await RefreshAsync();
        }

        private void BuildColumns()
        {
            dgvNeeds.AutoGenerateColumns = dgvSales.AutoGenerateColumns = false;   // the designer's columns only
            // U3: one column holds who (first line) and what (second line); the hidden name column stays for the harnesses
            colCustomer.Visible = false;
            colWhat.HeaderText = IsAdmin ? "Who" : "Customer";
        }

        /// <summary>One request for the numbers, Needs you today and today's sales (plus the Admin Client's setup call).</summary>
        /// <summary>"It's Saturday, 12 December 2026 · IT Park Branch": the date and the branch the numbers are for.</summary>
        private void ShowDateLine()
        {
            if (IsDisposed) return;
            // F7: the day is the title (no greeting); the branch, or the store on a plan without branches, under it
            lblTitle.Text = DateTime.Today.ToString("dddd, MMMM d", CultureInfo.InvariantCulture);
            lblSubtitle.Text = string.IsNullOrEmpty(_client.BranchName) ? Session.CompanyName : _client.BranchName;
        }

        protected override async Task<int> LoadPageAsync(string query, int page, int size, CancellationToken ct)
        {
            ShowDateLine();   // the top-bar branch may have changed
            var home = _client.HomeAsync(ct);
            var setup = IsAdmin ? LoadSetupAsync(ct) : Task.CompletedTask;
            var week = _band != null ? _client.WeekAsync(ct) : Task.FromResult(new List<(DateTime Day, decimal Amount)>());
            await Task.WhenAll(home, setup, week);
            if (ct.IsCancellationRequested) return _needsTotal;
            var h = home.Result;
            if (_band != null && h.Numbers != null)
            {
                _band.SetNumbers(_client.Band(h), BandDoors());
                _band.SetDays(week.Result);
            }
            // ---------------- the four numbers (Manager, Admin Client) ----------------
            if (_client.ShowsNumbers && h.Numbers != null) BigNumbers.SetBigNums(pnlBigNums, _client.Numbers(h));
            // ---------------- Needs you today and today's sales (Staff and Manager) ----------------
            if (!IsAdmin && h.Needs != null) ShowNeeds(_client.Needs(h.Needs));
            if (!IsAdmin && h.TodaySales != null) ShowTodaysSales(h.TodaySales);
            MainShellForm.Current?.ShowCounts(h.Counts);   // the badge, Shortcuts and bell: no second call
            return _needsTotal;
        }

        // ---------------- Admin Client: setup reminders and sign-ins ----------------
        private async Task LoadSetupAsync(CancellationToken ct)
        {
            var needs = await _client.SetupAsync(ct);
            colStatus.HeaderText = "Status";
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
            var (rows, total, amount) = _client.TodaysSales(page);
            dgvSales.DataSource = rows;
            lblSalesCount.Text = total > 0 ? total.ToString("N0") : "";
            lblSalesTotal.Text = "₱" + amount.ToString("#,##0.00", CultureInfo.InvariantCulture);
            _byPayment = _client.ByPayment(rows);
            _paymentsNote = total > rows.Count ? $"From the latest {rows.Count:N0} of {total:N0} receipts" : "";
            var lines = _byPayment.Count + (_paymentsNote.Length > 0 ? 1 : 0);
            _payments.Visible = lines > 0;
            _payments.Height = UiTheme.Px(this, 10 + 22 * lines);
            _payments.Invalidate();
            LayoutCardHeads();
        }

        // ---------------- U3: the band's doors ----------------
        private Action[] BandDoors()
        {
            var today = DateTime.Today;
            var sales = Features.Has(Feature.Transactions);
            var follow = Features.Has(Feature.FollowUps);
            return new Action[]
            {
                sales ? () => OpenSales(today, today) : (Action)null,
                sales ? () => OpenSales(new DateTime(today.Year, today.Month, 1), today) : (Action)null,
                follow ? () => OpenFollowUps(FollowUpsView.GroupComplaints) : (Action)null,
                follow ? () => OpenFollowUps(FollowUpsView.GroupReady) : (Action)null,
            };
        }

        private static void OpenSales(DateTime from, DateTime to)
        {
            if (MainShellForm.Current?.Open(Feature.Transactions) is RecordCustomerTransactionView view) view.ShowRange(from, to);
        }

        private void OpenFollowUps(string group)
        {
            if (MainShellForm.Current?.Open(Feature.FollowUps) is FollowUpsView view) BeginInvoke(new Action(() => view.ShowGroup(group)));
        }

        // ---------------- U3: Needs you today, two lines a row, the action on the current row ----------------
        private void SetUpNeeds()
        {
            dgvNeeds.CellPainting += dgvNeeds_CellPainting;
            dgvNeeds.AccessibleDescription = EmptyText();
            UiTheme.SetEmptyState(dgvNeeds, EmptyText(), IsAdmin
                ? "No stores or users are waiting on you."
                : "All complaints, inquiries, and restock calls are caught up.");
            dgvNeeds.CellMouseEnter += (s, e) => Hover(dgvNeeds, ref _needsHover, e.RowIndex);
            dgvNeeds.MouseLeave += (s, e) => Hover(dgvNeeds, ref _needsHover, -1);
            dgvNeeds.SelectionChanged += (s, e) => dgvNeeds.Invalidate();
            dgvNeeds.DataBindingComplete += (s, e) => RowHeights(dgvNeeds, Tokens.HHomeNeedRow);
            dgvNeeds.KeyDown += dgvNeeds_KeyDown;
        }

        private static void Hover(DataGridView grid, ref int hover, int row)
        {
            if (row == hover) return;
            if (hover >= 0 && hover < grid.RowCount) grid.InvalidateRow(hover);
            hover = row;
            if (hover >= 0 && hover < grid.RowCount) grid.InvalidateRow(hover);
        }

        private void RowHeights(DataGridView grid, int height)
        {
            var h = UiTheme.Px(this, height);
            grid.RowTemplate.Height = h;
            foreach (DataGridViewRow r in grid.Rows) r.Height = h;
        }

        private static Keys KeyOf(string action) => RowActions.KeyOf(action);

        private void dgvNeeds_CellPainting(object sender, DataGridViewCellPaintingEventArgs e)
        {
            if (e.RowIndex < 0 || e.ColumnIndex < 0 || !(dgvNeeds.Rows[e.RowIndex].DataBoundItem is HomeNeedRow row)) return;
            var column = dgvNeeds.Columns[e.ColumnIndex];
            if (column != colWhat && column != colAction) return;
            var g = e.Graphics;
            var selected = (e.State & DataGridViewElementStates.Selected) != 0;
            var current = selected || e.RowIndex == _needsHover;
            if (!selected && e.RowIndex == _needsHover) e.CellStyle.BackColor = Tokens.RowHover;
            e.PaintBackground(e.CellBounds, selected);
            int px(float v) => UiTheme.Px(this, v);
            var b = e.CellBounds;
            const TextFormatFlags one = TextFormatFlags.Left | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis | TextFormatFlags.SingleLine;
            if (column == colWhat)
            {
                // density pass: one 36 px line, the name then what it is in muted text
                Font strong = UiTheme.Font(Tokens.BodyStrong, this), body = UiTheme.Font(Tokens.Body, this);
                var x = b.X + px(Tokens.S2);
                var w = b.Width - px(Tokens.S2 + Tokens.S1);
                var nameW = Math.Min(TextRenderer.MeasureText(g, row.CustomerName ?? "", strong, Size.Empty, TextFormatFlags.NoPadding).Width, w * 2 / 5);
                TextRenderer.DrawText(g, row.CustomerName ?? "", strong, new Rectangle(x, b.Y, nameW, b.Height), Tokens.Text, one | TextFormatFlags.VerticalCenter);
                var wx = x + nameW + px(10);
                if (wx < x + w)
                    TextRenderer.DrawText(g, row.What ?? "", body, new Rectangle(wx, b.Y, x + w - wx, b.Height), Tokens.Muted, one | TextFormatFlags.VerticalCenter);
            }
            else if (current) RowActions.Paint(g, b, row.Action, true, this);
            e.Handled = true;
        }

        private void dgvNeeds_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Modifiers != Keys.None || dgvNeeds.CurrentRow?.DataBoundItem is not HomeNeedRow row) return;
            if (e.KeyCode == Keys.Enter) OpenRow(row);
            else if (e.KeyCode == KeyOf(row.Action)) RunAction(row);
            else return;
            e.Handled = e.SuppressKeyPress = true;
        }

        /// <summary>The count sits just after each card's title.</summary>
        private void LayoutCardHeads()
        {
            var gap = UiTheme.Px(this, Tokens.S2);
            lblNeedsCount.Left = lblNeedsTitle.Right + gap;
            lblSalesCount.Left = lblSalesTitle.Right + gap;
            // a narrow card: the count gives way to the link rather than running under it
            if (lblNeedsCount.Right + gap > lblNeedsLink.Left) lblNeedsCount.Text = "";
            if (lblSalesCount.Right + gap > lblSalesLink.Left) lblSalesCount.Text = "";
        }

        // ---------------- one action per row; the row opens the record's panel ----------------
        private void dgvNeeds_CellClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0 || !(dgvNeeds.Rows[e.RowIndex].DataBoundItem is HomeNeedRow row)) return;
            if (dgvNeeds.Columns[e.ColumnIndex].Name != "colAction") OpenRow(row);
            else RunAction(row);
        }

        private static void OpenRow(HomeNeedRow row)
        {
            var shell = MainShellForm.Current;
            if (row.CustomerId > 0) shell?.OpenPanel(new CustomerPanel(row.CustomerId));
            else if (row.Type == "setup-categories") shell?.Open(Feature.StoreSettings);
            else shell?.Open(Feature.Users);
        }

        private void RunAction(HomeNeedRow row)
        {
            var shell = MainShellForm.Current;
            switch (row.Type)
            {
                case "complaint":
                case "inquiry":
                    shell?.OpenPanel(new InteractionPanel(row.Type == "complaint" ? InteractionPanel.Complaint : InteractionPanel.Inquiry, row.RecordId));
                    break;
                case "ready": MarkContacted(row); break;
                case "setup-categories": shell?.Open(Feature.StoreSettings); break;
                default: shell?.Open(Feature.Users); break;
            }
        }

        /// <summary>A one-click change: the row leaves at once, the call waits 5 seconds behind an Undo toast.</summary>
        private void MarkContacted(HomeNeedRow row)
        {
            var rows = ((IEnumerable<HomeNeedRow>)dgvNeeds.DataSource).ToList();
            var index = rows.IndexOf(row);
            rows.Remove(row);
            BindNeeds(rows, -1);
            UndoToast.Show(FindForm(), $"{row.CustomerName} marked contacted.",
                async () =>
                {
                    if (IsDisposed) { try { await _interactions.SetWaitlistStatusAsync(row.RecordId, "Contacted"); } catch (ApiException) { } return; }
                    await RunApiAsync(() => _interactions.SetWaitlistStatusAsync(row.RecordId, "Contacted"));
                    await RefreshAsync();
                },
                () =>
                {
                    if (IsDisposed) return;
                    var back = ((IEnumerable<HomeNeedRow>)dgvNeeds.DataSource).ToList();
                    back.Insert(Math.Min(Math.Max(0, index), back.Count), row);
                    BindNeeds(back, +1);
                });
        }

        private void BindNeeds(List<HomeNeedRow> rows, int change)
        {
            dgvNeeds.DataSource = rows;
            _needsTotal = Math.Max(0, _needsTotal + change);
            lblNeedsCount.Text = _needsTotal > 0 ? _needsTotal.ToString("N0") : "";
            LayoutCardHeads();
        }

        // ---------------- U3: today's sales as a register ----------------
        private void SetUpSales()
        {
            dgvSales.CellPainting += dgvSales_CellPainting;
            dgvSales.CellMouseEnter += (s, e) => Hover(dgvSales, ref _salesHover, e.RowIndex);
            dgvSales.MouseLeave += (s, e) => Hover(dgvSales, ref _salesHover, -1);
            dgvSales.DataBindingComplete += (s, e) => RowHeights(dgvSales, Tokens.HHomeSaleRow);
            var payments = new Panel { Dock = DockStyle.Bottom, Visible = false, BackColor = Tokens.Surface };
            UiTheme.DoubleBuffer(payments);
            payments.Paint += PaintPayments;
            pnlSales.Controls.Add(payments);
            pnlSales.Controls.SetChildIndex(payments, pnlSales.Controls.GetChildIndex(pnlSalesFoot));   // just above Total today
            _payments = payments;
        }

        private void dgvSales_CellPainting(object sender, DataGridViewCellPaintingEventArgs e)
        {
            if (e.RowIndex < 0 || e.ColumnIndex < 0 || !(dgvSales.Rows[e.RowIndex].DataBoundItem is HomeSaleRow row)) return;
            var g = e.Graphics;
            var selected = (e.State & DataGridViewElementStates.Selected) != 0;
            if (!selected && e.RowIndex == _salesHover) e.CellStyle.BackColor = Tokens.RowHover;
            e.PaintBackground(e.CellBounds, selected);
            int px(float v) => UiTheme.Px(this, v);
            var b = e.CellBounds;
            const TextFormatFlags one = TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis | TextFormatFlags.SingleLine;
            var ink = row.Voided ? Tokens.Muted : Tokens.Text;
            if (dgvSales.Columns[e.ColumnIndex] == colSaleTotal)
            {
                using (var font = new Font(UiTheme.Font(Tokens.Figure, this), row.Voided ? FontStyle.Strikeout : FontStyle.Regular))
                    TextRenderer.DrawText(g, "₱" + row.Total.ToString("#,##0.00", CultureInfo.InvariantCulture), font,
                        new Rectangle(b.X, b.Y, b.Width - px(Tokens.S2), b.Height), ink, one | TextFormatFlags.Right | TextFormatFlags.VerticalCenter);
            }
            else
            {
                // density pass: one line, the time first (a register), then the name, then how it was paid
                Font body = UiTheme.Font(Tokens.Body, this), small = UiTheme.Font(Tokens.Caption, this), figure = UiTheme.Font(Tokens.Figure, this);
                var x = b.X + px(Tokens.S2);
                var right = b.Right - px(Tokens.S1);
                if (!string.IsNullOrEmpty(row.Time))
                {
                    var tw = TextRenderer.MeasureText(g, "12:00 pm", figure, Size.Empty, TextFormatFlags.NoPadding).Width;
                    TextRenderer.DrawText(g, row.Time, figure, new Rectangle(x, b.Y, tw, b.Height), Tokens.Muted, one | TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
                    x += tw + px(8);
                }
                var pay = row.Voided ? "Voided" : row.Payment ?? "";
                var pw = string.IsNullOrEmpty(pay) ? 0 : TextRenderer.MeasureText(g, pay, small, Size.Empty, TextFormatFlags.NoPadding).Width;
                if (pw > 0 && right - pw > x + px(40))
                {
                    TextRenderer.DrawText(g, pay, small, new Rectangle(right - pw, b.Y, pw, b.Height), Tokens.Muted, one | TextFormatFlags.Right | TextFormatFlags.VerticalCenter);
                    right -= pw + px(8);
                }
                using (var name = new Font(body, row.Voided ? FontStyle.Strikeout : FontStyle.Regular))
                    TextRenderer.DrawText(g, row.CustomerName ?? "", name, new Rectangle(x, b.Y, Math.Max(0, right - x), b.Height), ink, one | TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
            }
            e.Handled = true;
        }

        /// <summary>Cash, GCash, Card...: what the drawer and the terminals should hold, over Total today.</summary>
        private void PaintPayments(object sender, PaintEventArgs e)
        {
            var host = (Control)sender;
            var g = e.Graphics;
            int px(float v) => UiTheme.Px(this, v);
            using (var line = new SolidBrush(Tokens.Hairline)) g.FillRectangle(line, 0, 0, host.Width, 1);
            Font font = UiTheme.Font(Tokens.Body, this), figure = UiTheme.Font(Tokens.Figure, this), small = UiTheme.Font(Tokens.Caption, this);
            var y = px(8);
            var left = px(4);
            var right = host.Width - px(4);
            foreach (var (payment, amount, count) in _byPayment)
            {
                var row = new Rectangle(left, y, right - left, px(22));
                TextRenderer.DrawText(g, payment, font, row, Tokens.TextLabel, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
                var amountText = "₱" + amount.ToString("#,##0.00", CultureInfo.InvariantCulture);
                TextRenderer.DrawText(g, amountText, figure, row, Tokens.Text, TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
                var aw = TextRenderer.MeasureText(g, amountText, figure, Size.Empty, TextFormatFlags.NoPadding).Width;
                var countText = count == 1 ? "1 receipt" : $"{count:N0} receipts";
                TextRenderer.DrawText(g, countText, small, new Rectangle(left, y, right - left - aw - px(10), px(22)), Tokens.Muted,
                    TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
                y += px(22);
            }
            if (_paymentsNote.Length > 0)
                TextRenderer.DrawText(g, _paymentsNote, small, new Rectangle(left, y, right - left, px(22)), Tokens.Muted,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);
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
            ? "Nothing needs you today."
            : "You're all caught up.";

    }
}
