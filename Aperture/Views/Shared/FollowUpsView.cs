using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using Aperture_CRM.Models;
using Aperture_CRM.Properties;
using Aperture_CRM.Services;
using Aperture_CRM.Themes;
using Aperture_CRM.Views.Log_Customer_Interaction;
using Aperture_CRM.Views.Manage_Retention_Actions;
using Aperture_CRM.Views.Record_Customer_Transaction;
using Aperture_CRM.Views.Shared.Base;

namespace Aperture_CRM.Views.Shared
{
    /// <summary>
    /// Follow-ups (plan 5.3, UI Guide S4): everything that needs a person to act, in three groups with counts, overdue
    /// first then oldest. My items only (Staff's default) or Everyone. Row actions: Resolve; Mark contacted, then Sold
    /// (Record sale with the customer and item filled in) or Not interested; Mark converted or Close.
    /// </summary>
    public partial class FollowUpsView : ViewBase
    {
        public const string GroupComplaints = "complaints", GroupReady = "ready", GroupInquiries = "inquiries", GroupRetention = "retention";
        private const int GroupSize = 50;

        /// <summary>One row of any group: who, what, a pill, the age, and up to two actions.</summary>
        private sealed class Row
        {
            public string Group;
            public int RecordId, CustomerId, ProductId;
            public string WaitlistStatus;
            public string CustomerName { get; set; }
            public string What { get; set; }
            public string Status { get; set; }
            public string Kind { get; set; }
            public string Age { get; set; }
            public string Action1 { get; set; }
            public string Action2 { get; set; }
        }

        private bool _loadingScope;

        public FollowUpsView()
        {
            InitializeComponent();
            AppEvents.Changed += OnChanged;
            Disposed += (s, e) => AppEvents.Changed -= OnChanged;
        }

        private async void OnChanged(string what)
        {
            if (!IsDisposed && (what == AppEvents.Interactions || what == AppEvents.Sales || what == AppEvents.Stock || what == AppEvents.Retention)) await RefreshAsync();
        }

        protected override Task OnFirstShownAsync()
        {
            _loadingScope = true;
            (Session.IsInRole(Roles.Staff) ? rbMine : rbEveryone).Checked = true;   // Staff default to their own items
            _loadingScope = false;
            foreach (var (grid, what) in new[] { (dgvComplaints, "Complaint"), (dgvReady, "Item"), (dgvInquiries, "Subject"), (dgvRetention, "Action") })
                BuildColumns(grid, what);
            pnlRetention.Visible = Features.StandardOrUp;   // Lab 2: retention actions due
            pnlStack.Resize += (s, e) => LayoutCards();
            return RefreshAsync();
        }

        private async void rbScope_CheckedChanged(object sender, EventArgs e)
        {
            if (_loadingScope || !((RadioButton)sender).Checked) return;
            await RefreshAsync();
            AppEvents.Raise(AppEvents.FollowUpScope);   // the sidebar badge and Shortcuts switch with the list
        }

        private static void BuildColumns(DataGridView g, string what)
        {
            g.AutoGenerateColumns = false;
            g.Columns.Clear();
            g.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(Row.CustomerName), HeaderText = "Customer", Name = "colCustomer", FillWeight = 120, MinimumWidth = 120 });
            g.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(Row.What), HeaderText = what, Name = "colWhat", FillWeight = 170, MinimumWidth = 140 });
            g.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(Row.Status), HeaderText = "Status", Name = "colStatus", FillWeight = 80, MinimumWidth = 90 });
            g.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(Row.Kind), Name = "colKind", Visible = false });
            g.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(Row.Age), HeaderText = "Age", Name = "colAge", FillWeight = 60, MinimumWidth = 84 });
            g.Columns.Add(new DataGridViewButtonColumn { DataPropertyName = nameof(Row.Action1), HeaderText = "", Name = "colAction1", FillWeight = 70, MinimumWidth = 120 });
            g.Columns.Add(new DataGridViewButtonColumn { DataPropertyName = nameof(Row.Action2), HeaderText = "", Name = "colAction2", FillWeight = 70, MinimumWidth = 120 });
        }

        protected override async Task<int> LoadPageAsync(string query, int page, int size, CancellationToken ct)
        {
            var scope = rbMine.Checked ? "mine" : "everyone";
            if (MainShellForm.Current != null) MainShellForm.Current.FollowUpScope = scope;   // the sidebar shows the same counts
            var f = await ApiClient.GetAsync<FollowUpPage>($"tenant/follow-ups?scope={scope}&size={GroupSize}", ct);
            var staff = !Session.IsInRole(Roles.Manager);

            var complaints = f.Complaints.Items.Select(c => new Row
            {
                Group = GroupComplaints, RecordId = c.ComplaintId, CustomerId = c.CustomerId, CustomerName = c.CustomerName,
                What = $"{c.ComplaintType} · {c.Details}", Status = c.Overdue ? "Overdue" : Lookups.StatusLabel(c.Status), Kind = "complaint",
                Age = Days(c.AgeDays), Action1 = staff && c.Priority == "High" ? (c.Status == "Open" ? "Mark in progress" : "Open") : "Resolve"
            }).ToList();
            foreach (var r in complaints) if (r.What.Length > 70) r.What = r.What.Substring(0, 69) + "…";
            var ready = f.ReadyToCall.Items.Select(r => new Row
            {
                Group = GroupReady, RecordId = r.InquiryId, CustomerId = r.CustomerId, ProductId = r.ProductId, WaitlistStatus = r.WaitlistStatus,
                CustomerName = r.CustomerName, What = $"{r.ItemName} · {r.ContactNumber}", Status = r.WaitlistStatus, Age = Days(r.WaitedDays),
                Action1 = r.WaitlistStatus == "Waiting" ? "Mark contacted" : "Sold", Action2 = r.WaitlistStatus == "Contacted" ? "Not interested" : null
            }).ToList();
            var inquiries = f.Inquiries.Items.Select(i => new Row
            {
                Group = GroupInquiries, RecordId = i.InquiryId, CustomerId = i.CustomerId, CustomerName = i.CustomerName,
                What = string.IsNullOrEmpty(i.ItemName) ? i.Subject : $"{i.Subject} · {i.ItemName}", Status = "Open", Kind = "inquiry",
                Age = Days(i.AgeDays), Action1 = "Mark converted", Action2 = "Close"
            }).ToList();

            var en = System.Globalization.CultureInfo.InvariantCulture;
            var due = f.RetentionDue.Items.Select(a => new Row
            {
                Group = GroupRetention, RecordId = a.ActionId, CustomerId = a.CustomerId, CustomerName = a.CustomerName,
                What = a.ActionType, Status = a.Overdue ? "Overdue" : "Pending", Kind = "retention",
                // short enough for the Age column: the pill already says Overdue
                Age = a.Overdue ? Days((DateTime.Today - a.DueDate).Days) : (a.DueDate == DateTime.Today ? "Today" : $"In {Days((a.DueDate - DateTime.Today).Days)}"),
                Action1 = "Record outcome"
            }).ToList();
            Fill(dgvRetention, lblRetentionCount, due, f.RetentionDue.Total);
            dgvRetention.AccessibleDescription = "No retention actions due.";
            lblRetentionFoot.Text = More(f.RetentionDue.Total, due.Count) ?? "Record the outcome once you've followed up";
            Fill(dgvComplaints, lblComplaintsCount, complaints, f.Complaints.Total);
            Fill(dgvReady, lblReadyCount, ready, f.ReadyToCall.Total);
            Fill(dgvInquiries, lblInquiriesCount, inquiries, f.Inquiries.Total);
            dgvComplaints.AccessibleDescription = "No complaints waiting. Good.";
            dgvReady.AccessibleDescription = "Nobody to call: no waited-for item is back in stock.";
            dgvInquiries.AccessibleDescription = "No inquiries waiting past the follow-up time.";
            lblComplaintsHelp.Text = f.Complaints.Overdue > 0 ? $"{f.Complaints.Overdue} past the {f.Settings.ComplaintTimeLimitDays}-day time limit" : "";
            lblInquiriesHelp.Text = $"Still open after {f.Settings.InquiryFollowUpDays} days";
            lblComplaintsFoot.Text = More(f.Complaints.Total, complaints.Count) ?? "Overdue first, then High, then oldest";
            lblReadyFoot.Text = More(f.ReadyToCall.Total, ready.Count) ?? "Mark contacted when you've called; Sold opens Record sale";
            lblInquiriesFoot.Text = (More(f.Inquiries.Total, inquiries.Count) is string m ? m + " · " : "")
                + $"Change the {f.Settings.InquiryFollowUpDays} days in Store settings";
            lblToDo.Text = f.Total == 0 ? "You're all caught up. New follow-ups will appear here."
                : $"{f.Total} to do · overdue first, then oldest";
            LayoutCards();
            return f.Total;
        }

        private void Fill(DataGridView g, Label count, List<Row> rows, int total)
        {
            g.DataSource = rows;
            g.Columns["colAction2"].Visible = rows.Any(r => !string.IsNullOrEmpty(r.Action2));   // no empty second action column
            g.ScrollBars = ScrollBars.None;   // the card is as tall as its rows; the page scrolls, never the grid
            g.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.None;   // share the width again now a column may have appeared
            g.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            g.ClearSelection();
            count.Text = total.ToString("N0");
        }

        private static string More(int total, int shown) => total > shown ? $"{total - shown} more" : null;
        private static string Days(int days) => days == 1 ? "1 day" : $"{days} days";

        protected override string EmptyText() => "You're all caught up. New follow-ups will appear here.";

        /// <summary>The three cards stack, each as tall as its rows.</summary>
        private void LayoutCards()
        {
            int px(float v) => UiTheme.Px(this, v);
            var y = 0;
            var width = pnlStack.ClientSize.Width - (pnlStack.VerticalScroll.Visible ? 0 : 1);
            foreach (var (card, grid, head, foot) in new[]
            {
                (pnlComplaints, dgvComplaints, lblComplaintsTitle, lblComplaintsFoot), (pnlReady, dgvReady, lblReadyTitle, lblReadyFoot),
                (pnlInquiries, dgvInquiries, lblInquiriesTitle, lblInquiriesFoot), (pnlRetention, dgvRetention, lblRetentionTitle, lblRetentionFoot)
            })
            {
                if (!card.Visible) continue;
                var rows = Math.Max(grid.Rows.Count, 0);
                var gridHeight = grid.ColumnHeadersHeight + Math.Max(1, rows) * px(Tokens.HRow) + (rows == 0 ? px(24) : 2);
                card.SetBounds(0, y - pnlStack.VerticalScroll.Value, width, px(48) + gridHeight + px(40));
                grid.SetBounds(px(12), px(48), card.Width - px(24), gridHeight);
                foot.Top = grid.Bottom + px(10);
                var count = card.Controls.OfType<Label>().First(l => l.Name.EndsWith("Count"));
                count.Left = head.Right + px(Tokens.S2);
                var help = card.Controls.OfType<Label>().First(l => l.Name.EndsWith("Help"));
                help.Left = count.Right + px(Tokens.S3);
                y += card.Height + px(Tokens.S4);
            }
        }

        /// <summary>Opens at one group (the sidebar's Shortcuts).</summary>
        public void ShowGroup(string group)
        {
            var card = group == GroupReady ? pnlReady : group == GroupInquiries ? pnlInquiries : group == GroupRetention ? pnlRetention : pnlComplaints;
            pnlStack.ScrollControlIntoView(card);
        }

        // ---------------- row actions; the rest of the row opens the record's panel ----------------
        private async void dgvGroup_CellClick(object sender, DataGridViewCellEventArgs e)
        {
            var grid = (DataGridView)sender;
            if (e.RowIndex < 0 || !(grid.Rows[e.RowIndex].DataBoundItem is Row row)) return;
            var column = grid.Columns[e.ColumnIndex].Name;
            var action = column == "colAction1" ? row.Action1 : column == "colAction2" ? row.Action2 : null;
            var shell = MainShellForm.Current;
            switch (action)
            {
                case null:
                case "Resolve":
                case "Open":
                    shell?.OpenPanel(new InteractionPanel(row.Group == GroupComplaints ? InteractionPanel.Complaint : InteractionPanel.Inquiry, row.RecordId));
                    return;
                case "Mark in progress":
                    await ChangeAsync(() => ApiClient.PutAsync<ComplaintView>($"tenant/complaints/{row.RecordId}/status", new { status = "In Progress" }));
                    return;
                case "Mark contacted":
                    await ChangeAsync(() => ApiClient.PostAsync<object>($"tenant/waitlist/{row.RecordId}/status", new { status = "Contacted" }));
                    return;
                case "Not interested":
                    await ChangeAsync(() => ApiClient.PostAsync<object>($"tenant/waitlist/{row.RecordId}/status", new { status = "Not interested" }));
                    return;
                case "Record outcome":
                    shell?.OpenPanel(new ActionPanel(row.RecordId));
                    return;
                case "Mark converted":
                    await ChangeAsync(() => ApiClient.PutAsync<InquiryView>($"tenant/inquiries/{row.RecordId}/status", new { status = "Converted" }));
                    return;
                case "Close":
                    await ChangeAsync(() => ApiClient.PutAsync<InquiryView>($"tenant/inquiries/{row.RecordId}/status", new { status = "Closed" }));
                    return;
                case "Sold":
                    // Record sale with the customer and the item filled in; saving closes the entry as Sold
                    var item = (await ApiClient.GetAsync<Paged<AvailabilityView>>($"tenant/availability?productId={row.ProductId}&page=1&size=1")).Items.FirstOrDefault();
                    shell?.OpenPanel(new RecordSalePanel(new PickItem(row.CustomerId, row.CustomerName, null, "Contact") { ShowInitials = true }, item));
                    return;
            }
        }

        private async Task ChangeAsync(Func<Task> call)
        {
            if (await RunApiAsync(call)) AppEvents.Raise(AppEvents.Interactions);   // this list, Home and the sidebar reload
        }
    }
}
