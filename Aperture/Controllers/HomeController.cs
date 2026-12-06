using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Aperture_CRM.Models.Rows;
using Aperture_CRM.Models.Rules;
using Aperture_CRM.Models;
using Aperture_CRM.Services;

namespace Aperture_CRM.Controllers
{
    /// <summary>
    /// Home (the four numbers, Needs you today, today's sales) and Follow-ups (the four groups, the sidebar counts), with
    /// the role rules that decide what each person sees (HomeView, FollowUpsView, MainShellForm).
    /// </summary>
    public sealed class HomeController
    {
        public const int MaxRows = 8;
        private const int GroupSize = 50;

        public HomeController() { }

        public bool IsAdmin => Session.Role == Roles.AdminClient;

        /// <summary>The greeting's name ("Good morning, Rosa") and the date line's branch.</summary>
        public string FirstName => FieldRules.FirstName(Session.FullName ?? "");
        public string BranchName => Formats.BranchName(Session.BranchId);
        public bool IsManager => Session.Role == Roles.Manager;

        // ---------------- Home: the four numbers (Manager, Admin Client) ----------------
        public bool ShowsNumbers => IsAdmin || IsManager;

        /// <summary>Staff see their list without the number row.</summary>
        public bool HidesNumberRow => Session.IsInRole(Roles.Staff);

        public async Task<BigNum[]> NumbersAsync(CancellationToken ct)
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
            return new[]
            {
                new BigNum(Compact(s1), "Sales this month", salesChange, s1 >= s0 ? Trend.Up : Trend.Down),
                new BigNum(n1.ToString("N0"), "New customers", n1 == n0 ? $"Same as {lastName}" : $"{(n1 > n0 ? "▲" : "▼")} {Math.Abs(n1 - n0)} vs {lastName}",
                    n1 > n0 ? Trend.Up : n1 < n0 ? Trend.Down : Trend.Flat),
                new BigNum(open.Result.Total.ToString("N0"), "Open complaints", overdue == 0 ? "None past the time limit" : $"{overdue} past the time limit",
                    overdue == 0 ? Trend.Flat : Trend.Down),
                new BigNum(waiting.Result.Total.ToString("N0"), "Waiting for stock", ready == 0 ? "Nothing back in stock yet" : $"{ready} ready to call", Trend.Flat),
            };
        }

        /// <summary>₱486k, ₱1.2M, ₱950: short enough for the big number row.</summary>
        private static string Compact(decimal amount) =>
            amount >= 1_000_000 ? $"₱{amount / 1_000_000:0.#}M" : amount >= 1_000 ? $"₱{amount / 1_000:0}k" : $"₱{amount:0}";

        // ---------------- Home: Needs you today (Staff and Manager) ----------------
        public async Task<HomeNeeds> NeedsAsync(CancellationToken ct)
        {
            // Staff get their own items ("mine"); a Manager gets the whole store.
            var f = await ApiClient.GetAsync<FollowUpPage>($"tenant/follow-ups?scope={(IsManager ? "everyone" : "mine")}&size={MaxRows}", ct);
            var complaints = f.Complaints.Items.Select(c => new HomeNeedRow
            {
                CustomerName = c.CustomerName, CustomerId = c.CustomerId, RecordId = c.ComplaintId, Type = "complaint", Kind = "complaint",
                What = $"Complaint · {Short(c.Details)} · {c.Priority}", Status = c.Overdue ? "Overdue" : c.Status,
                // only a Manager resolves a High complaint; Staff mark it in progress so a Manager sees it (plan 7)
                Action = !IsManager && c.Priority == "High" ? "Mark in progress" : "Resolve"
            }).ToList();
            var ready = f.ReadyToCall.Items.Select(r => new HomeNeedRow
            {
                CustomerName = r.CustomerName, CustomerId = r.CustomerId, RecordId = r.InquiryId, Type = "ready",
                What = $"{r.ItemName} is back · {Days(r.WaitedDays)}", Status = "Ready to call", Action = "Mark contacted"
            }).ToList();
            var inquiries = f.Inquiries.Items.Select(i => new HomeNeedRow
            {
                CustomerName = i.CustomerName, CustomerId = i.CustomerId, RecordId = i.InquiryId, Type = "inquiry", Kind = "inquiry",
                What = $"Inquiry · {Short(i.Subject)} · {Days(i.AgeDays)}", Status = "Open", Action = "Follow up"
            }).ToList();

            // Staff: items back in stock, their complaints, their inquiries. Manager: High complaints past the limit at the top.
            var urgent = IsManager ? complaints.Where(c => c.Status == "Overdue" && c.What.EndsWith("· High")).ToList() : new List<HomeNeedRow>();
            var rows = urgent.Concat(ready).Concat(complaints.Except(urgent)).Concat(inquiries).Take(MaxRows).ToList();
            return new HomeNeeds
            {
                Rows = rows, Total = f.Total,
                Sort = rows.Count == 0 ? "" : IsManager ? "High complaints past the time limit first, then oldest" : "Back in stock first, then oldest",
                More = f.Total > rows.Count ? $"{f.Total - rows.Count} more in Follow-ups" : ""
            };
        }

        // ---------------- Home: Admin Client's setup reminders and sign-ins ----------------
        public async Task<HomeNeeds> SetupAsync(CancellationToken ct)
        {
            var categories = Lookups.PageAsync<Category>("tenant/categories", null, 1, 1, ct);
            var users = ApiClient.GetAsync<Paged<UserView>>(Lookups.Url("tenant/users", null, 1, 100), ct);
            await Task.WhenAll(categories, users);
            var rows = new List<HomeNeedRow>();
            if (categories.Result.Total == 0)
                rows.Add(new HomeNeedRow { CustomerName = "Setup", What = "Add your categories", Status = "Pending", Action = "Open Store settings", Type = "setup-categories" });
            if (!users.Result.Items.Any(u => u.Role == Roles.Staff))
                rows.Add(new HomeNeedRow { CustomerName = "Setup", What = "Add your first staff account", Status = "Pending", Action = "Open Users", Type = "setup-staff" });
            var cutoff = DateTime.UtcNow.AddDays(-14);
            foreach (var u in users.Result.Items.Where(u => u.IsActive && u.UserId != Session.UserId && (u.LastSignInAt == null || u.LastSignInAt < cutoff)))
                rows.Add(new HomeNeedRow
                {
                    CustomerName = u.FullName, Type = "user", Action = "Open Users", Status = u.RoleName,
                    What = u.LastSignInAt == null ? "Has never signed in" : $"Last signed in {u.LastSignInAt.Value.ToLocalTime():MMM d} · over 14 days ago"
                });
            return new HomeNeeds
            {
                Rows = rows.Take(MaxRows).ToList(), Total = rows.Count,
                Sort = rows.Count == 0 ? "" : "Setup first, then people who have not signed in for 14 days",
                More = rows.Count > MaxRows ? $"{rows.Count - MaxRows} more in Users" : ""
            };
        }

        // ---------------- Home: today's sales (Staff and Manager) ----------------
        public async Task<(List<HomeSaleRow> Rows, int Total, decimal Amount)> TodaysSalesAsync(CancellationToken ct)
        {
            var today = DateTime.Today;
            var page = await ApiClient.GetAsync<SalePage>(Lookups.Url("tenant/sales", null, 1, MaxRows, ("from", today), ("to", today), ("status", "Recorded")), ct);
            return (page.Items.Select(s => new HomeSaleRow { ReceiptNo = s.ReceiptNo, CustomerId = s.CustomerId, CustomerName = s.CustomerName, Total = s.Total }).ToList(),
                page.Total, page.TotalAmount);
        }

        // ---------------- Follow-ups ----------------
        /// <summary>Staff start on their own items; everyone else on the whole store.</summary>
        public bool DefaultsToMine => Session.IsInRole(Roles.Staff);

        /// <summary>Retention actions due (Lab 2) are a Standard plan feature.</summary>
        public bool ShowsRetention => Features.StandardOrUp;

        public async Task<FollowUpGroups> FollowUpsAsync(string scope, CancellationToken ct)
        {
            var f = await ApiClient.GetAsync<FollowUpPage>($"tenant/follow-ups?scope={scope}&size={GroupSize}", ct);
            var staff = !Session.IsInRole(Roles.Manager);

            var complaints = f.Complaints.Items.Select(c => new FollowUpRow
            {
                Group = FollowUpGroups.Complaints, RecordId = c.ComplaintId, CustomerId = c.CustomerId, CustomerName = c.CustomerName,
                What = $"{c.ComplaintType} · {c.Details}", Status = c.Overdue ? "Overdue" : Lookups.StatusLabel(c.Status), Kind = "complaint",
                Age = Days(c.AgeDays), Action1 = staff && c.Priority == "High" ? (c.Status == "Open" ? "Mark in progress" : "Open") : "Resolve"
            }).ToList();
            foreach (var r in complaints) if (r.What.Length > 70) r.What = r.What.Substring(0, 69) + "…";
            var ready = f.ReadyToCall.Items.Select(r => new FollowUpRow
            {
                Group = FollowUpGroups.Ready, RecordId = r.InquiryId, CustomerId = r.CustomerId, ProductId = r.ProductId, WaitlistStatus = r.WaitlistStatus,
                CustomerName = r.CustomerName, What = $"{r.ItemName} · {r.ContactNumber}", Status = r.WaitlistStatus, Age = Days(r.WaitedDays),
                Action1 = r.WaitlistStatus == "Waiting" ? "Mark contacted" : "Sold", Action2 = r.WaitlistStatus == "Contacted" ? "Not interested" : null
            }).ToList();
            var inquiries = f.Inquiries.Items.Select(i => new FollowUpRow
            {
                Group = FollowUpGroups.Inquiries, RecordId = i.InquiryId, CustomerId = i.CustomerId, CustomerName = i.CustomerName,
                What = string.IsNullOrEmpty(i.ItemName) ? i.Subject : $"{i.Subject} · {i.ItemName}", Status = "Open", Kind = "inquiry",
                Age = Days(i.AgeDays), Action1 = "Mark converted", Action2 = "Close"
            }).ToList();
            var due = f.RetentionDue.Items.Select(a => new FollowUpRow
            {
                Group = FollowUpGroups.Retention, RecordId = a.ActionId, CustomerId = a.CustomerId, CustomerName = a.CustomerName,
                What = a.ActionType, Status = a.Overdue ? "Overdue" : "Pending", Kind = "retention",
                // short enough for the Age column: the pill already says Overdue
                Age = a.Overdue ? Days((DateTime.Today - a.DueDate).Days) : (a.DueDate == DateTime.Today ? "Today" : $"In {Days((a.DueDate - DateTime.Today).Days)}"),
                Action1 = "Record outcome"
            }).ToList();
            return new FollowUpGroups { Page = f, ComplaintRows = complaints, ReadyRows = ready, InquiryRows = inquiries, RetentionRows = due };
        }

        /// <summary>The Follow-ups badge, the Shortcuts counts and the bell's dot (GET /tenant/follow-ups, one row).</summary>
        public Task<FollowUpSummary> FollowUpCountsAsync(string scope) =>
            ApiClient.GetAsync<FollowUpSummary>("tenant/follow-ups?size=1" + (scope != null ? "&scope=" + scope : ""));

        private static string Short(string text) => string.IsNullOrEmpty(text) ? "" : text.Length <= 28 ? text : text.Substring(0, 27).TrimEnd() + "…";
        private static string Days(int days) => days == 1 ? "1 day" : $"{days} days";
    }
}
