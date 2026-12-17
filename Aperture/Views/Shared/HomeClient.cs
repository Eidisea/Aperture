using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Aperture_CRM.Services;
using Aperture_CRM.Models.AdminClient.StoreAdministration;
using Aperture_CRM.Models.Manager.ReportsAndAnalytics;
using Aperture_CRM.Models.Shared.Auth;
using Aperture_CRM.Models.Shared.Common;
using Aperture_CRM.Models.Shared.CustomerManagement;
using Aperture_CRM.Models.Shared.FollowUps;
using Aperture_CRM.Models.Shared.Home;
using Aperture_CRM.Models.Shared.MessageStaff;
using Aperture_CRM.Models.Shared.ReportsAndAnalytics;
using Aperture_CRM.Models.Shared.Rules;
using Aperture_CRM.Models.Shared.Sync;
using Aperture_CRM.Models.SuperAdmin.PlatformAdministration;

namespace Aperture_CRM.Views.Shared
{
    /// <summary>
    /// Home (the four numbers, Needs you today, today's sales) and Follow-ups (the four groups, the sidebar counts), with
    /// the role rules that decide what each person sees (HomeView, FollowUpsView, MainShellForm).
    /// </summary>
    public sealed class HomeClient
    {
        public const int MaxRows = 8;
        private const int GroupSize = 50;

        public HomeClient() { }

        public bool IsAdmin => Session.Role == Roles.AdminClient;

        /// <summary>The greeting's name ("Good morning, Rosa") and the date line's branch.</summary>
        public string FirstName => FieldRules.FirstName(Session.FullName ?? "");
        /// <summary>The branch Home shows: the top-bar pick for the Admin Client on Premium (All branches by default), else their own.</summary>
        public string BranchName => Session.CanSwitchBranch
            ? (Session.ActiveBranchId is int id ? Session.NameOfBranch(id) : "All branches")
            : Formats.BranchName(Session.BranchId);
        public bool IsManager => Session.Role == Roles.Manager;

        // ---------------- Home: the four numbers (Manager, Admin Client) ----------------
        public bool ShowsNumbers => IsAdmin || IsManager;

        /// <summary>Staff see their list without the number row.</summary>
        public bool HidesNumberRow => Session.IsInRole(Roles.Staff);

        /// <summary>
        /// Home's one request (revision task 4.4, PERF-02): the numbers, Needs you today, today's sales and the follow-up
        /// counts, in place of the ten calls Home made before. The Admin Client's setup reminders stay their own call.
        /// </summary>
        public Task<HomeSummary> HomeAsync(CancellationToken ct) => ApiClient.GetAsync<HomeSummary>("tenant/home", ct);

        /// <summary>The four numbers (the overdue and ready counts are the whole store's: Home's counts for a Manager or Admin Client).</summary>
        public BigNum[] Numbers(HomeSummary home)
        {
            var monthStart = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
            var lastName = monthStart.AddMonths(-1).ToString("MMMM", CultureInfo.InvariantCulture);
            var n = home.Numbers;
            var s1 = n.SalesThisMonth;
            var s0 = n.SalesLastMonth;
            var salesChange = s0 == 0 ? (s1 == 0 ? $"No sales in {lastName}" : $"▲ new since {lastName}")
                : $"{(s1 >= s0 ? "▲" : "▼")} {Math.Abs((s1 - s0) / s0 * 100):0}% vs {lastName}";
            var n1 = n.NewThisMonth;
            var n0 = n.NewLastMonth;
            var overdue = home.Counts.Complaints.Overdue;
            var ready = home.Counts.ReadyToCall.Total;
            return new[]
            {
                new BigNum(Compact(s1), "Sales this month", salesChange, s1 >= s0 ? Trend.Up : Trend.Down),
                new BigNum(n1.ToString("N0"), "New customers", n1 == n0 ? $"Same as {lastName}" : $"{(n1 > n0 ? "▲" : "▼")} {Math.Abs(n1 - n0)} vs {lastName}",
                    n1 > n0 ? Trend.Up : n1 < n0 ? Trend.Down : Trend.Flat),
                new BigNum(n.OpenComplaints.ToString("N0"), "Open complaints", overdue == 0 ? "None past the time limit" : $"{overdue} past the time limit",
                    overdue == 0 ? Trend.Flat : Trend.Down),
                new BigNum(n.WaitingForStock.ToString("N0"), "Waiting for stock", ready == 0 ? "Nothing back in stock yet" : $"{ready} ready to call", Trend.Flat),
            };
        }

        /// <summary>₱486k, ₱1.2M, ₱950: short enough for the big number row.</summary>
        private static string Compact(decimal amount) =>
            amount >= 1_000_000 ? $"₱{amount / 1_000_000:0.#}M" : amount >= 1_000 ? $"₱{amount / 1_000:0}k" : $"₱{amount:0}";

        // ---------------- Home: the summary band (U3, Manager) ----------------
        /// <summary>The band is a Manager's: Staff see their list only, the Admin Client keeps the four numbers (no sales today).</summary>
        public bool ShowsBand => IsManager;

        /// <summary>
        /// Sales for the last seven days, oldest first, from the Sales list (one page of up to 100 receipts). A busier week
        /// asks for each day's total instead, so the bars are never short.
        /// </summary>
        public async Task<List<(DateTime Day, decimal Amount)>> WeekAsync(CancellationToken ct)
        {
            var today = DateTime.Today;
            var from = today.AddDays(-6);
            var days = Enumerable.Range(0, 7).Select(i => from.AddDays(i)).ToList();
            try
            {
                var page = await ApiClient.GetAsync<SalePage>(Lookups.Url("tenant/sales", null, 1, 100, ("from", from), ("to", today)), ct);
                if (page.Total <= page.Items.Count)
                    return days.Select(d => (d, page.Items.Where(s => s.SaleDate.Date == d && s.Status != SaleVoided).Sum(s => s.Total))).ToList();
                var totals = await Task.WhenAll(days.Select(d =>
                    ApiClient.GetAsync<SalePage>(Lookups.Url("tenant/sales", null, 1, 1, ("from", d), ("to", d)), ct)));
                return days.Select((d, i) => (d, totals[i].TotalAmount)).ToList();
            }
            catch (ApiException) { return new List<(DateTime, decimal)>(); }   // offline or refused: the band shows without bars
        }

        public const string SaleVoided = "Voided";

        /// <summary>Sales today, This month, Open complaints, Waiting for stock: each opens its records.</summary>
        public BigNum[] Band(HomeSummary home)
        {
            var month = Numbers(home);
            var today = home.TodaySales;
            var receipts = today?.Items.Count(s => s.Status != SaleVoided) ?? 0;
            return new[]
            {
                new BigNum(Compact(today?.TotalAmount ?? 0m), "Sales today", receipts == 0 ? "No receipts yet" : receipts == 1 ? "1 receipt" : $"{receipts:N0} receipts"),
                new BigNum(month[0].Value, "This month", month[0].Change, month[0].Trend),
                new BigNum(month[2].Value, "Open complaints", month[2].Change, month[2].Trend),
                new BigNum(month[3].Value, "Waiting for stock", month[3].Change, month[3].Trend),
            };
        }

        // ---------------- Home: Needs you today (Staff and Manager) ----------------
        public HomeNeeds Needs(FollowUpPage f)
        {
            // Staff get their own items ("mine"); a Manager gets the whole store (GET /tenant/home sends the caller's default scope).
            var complaints = f.Complaints.Items.Select(c => new HomeNeedRow
            {
                CustomerName = c.CustomerName, CustomerId = c.CustomerId, RecordId = c.ComplaintId, Type = "complaint", Kind = "complaint",
                What = $"Complaint · {Short(c.Details)} · {c.Priority} · {Days(c.AgeDays)}", Status = c.Overdue ? "Overdue" : c.Status,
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
            var urgent = IsManager ? complaints.Where(c => c.Status == "Overdue" && c.What.Contains(" · High · ")).ToList() : new List<HomeNeedRow>();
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
        public (List<HomeSaleRow> Rows, int Total, decimal Amount) TodaysSales(SalePage page)
        {
            // U3: a register, newest first, voided receipts kept (muted and struck) so the cash check adds up
            return (page.Items.OrderByDescending(s => s.SaleDate).Select(s => new HomeSaleRow
            {
                ReceiptNo = s.ReceiptNo, CustomerId = s.CustomerId, CustomerName = s.CustomerName, Total = s.Total, Payment = s.PaymentMethod ?? "",
                Time = s.SaleDate.TimeOfDay == TimeSpan.Zero ? "" : s.SaleDate.ToString("h:mm tt", CultureInfo.InvariantCulture).ToLowerInvariant(),
                Voided = s.Status == SaleVoided
            }).ToList(), page.Total, page.TotalAmount);
        }

        /// <summary>The end-of-day check: recorded sales by payment method, biggest first (voided receipts left out).</summary>
        public List<(string Payment, decimal Amount, int Count)> ByPayment(IEnumerable<HomeSaleRow> rows)
        {
            return rows.Where(r => !r.Voided).GroupBy(r => string.IsNullOrEmpty(r.Payment) ? "Other" : r.Payment)
                .Select(g => (g.Key, g.Sum(r => r.Total), g.Count())).OrderByDescending(x => x.Item2).ToList();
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
                Age = Days(c.AgeDays), AgeOld = Formats.IsOld(c.AgeDays), Action1 = staff && c.Priority == "High" ? (c.Status == "Open" ? "Mark in progress" : "Open") : "Resolve"
            }).ToList();
            foreach (var r in complaints) if (r.What.Length > 70) r.What = r.What.Substring(0, 69) + "…";
            var ready = f.ReadyToCall.Items.Select(r => new FollowUpRow
            {
                Group = FollowUpGroups.Ready, RecordId = r.InquiryId, CustomerId = r.CustomerId, ProductId = r.ProductId, WaitlistStatus = r.WaitlistStatus,
                CustomerName = r.CustomerName, What = $"{r.ItemName} · {Formats.Mobile(r.ContactNumber)}", Status = r.WaitlistStatus, Age = Days(r.WaitedDays), AgeOld = Formats.IsOld(r.WaitedDays),
                Action1 = r.WaitlistStatus == "Waiting" ? "Mark contacted" : "Sold", Action2 = r.WaitlistStatus == "Contacted" ? "Not interested" : null
            }).ToList();
            var inquiries = f.Inquiries.Items.Select(i => new FollowUpRow
            {
                Group = FollowUpGroups.Inquiries, RecordId = i.InquiryId, CustomerId = i.CustomerId, CustomerName = i.CustomerName,
                What = string.IsNullOrEmpty(i.ItemName) ? i.Subject : $"{i.Subject} · {i.ItemName}", Status = "Open", Kind = "inquiry",
                Age = Days(i.AgeDays), AgeOld = Formats.IsOld(i.AgeDays), Action1 = "Mark converted", Action2 = "Close"
            }).ToList();
            var due = f.RetentionDue.Items.Select(a => new FollowUpRow
            {
                Group = FollowUpGroups.Retention, RecordId = a.ActionId, CustomerId = a.CustomerId, CustomerName = a.CustomerName,
                What = a.ActionType, Status = a.Overdue ? "Overdue" : "Pending", Kind = "retention",
                // short enough for the Age column: the pill already says Overdue
                Age = a.Overdue ? Days((DateTime.Today - a.DueDate).Days) : (a.DueDate == DateTime.Today ? "Today" : $"In {Days((a.DueDate - DateTime.Today).Days)}"),
                AgeOld = a.Overdue && Formats.IsOld((DateTime.Today - a.DueDate).Days),
                Action1 = "Record outcome"
            }).ToList();
            return new FollowUpGroups { Page = f, ComplaintRows = complaints, ReadyRows = ready, InquiryRows = inquiries, RetentionRows = due };
        }

        /// <summary>The Follow-ups badge, the Shortcuts counts and the bell's dot (GET /tenant/follow-ups, counts only: one statement).</summary>
        public Task<FollowUpSummary> FollowUpCountsAsync(string scope) =>
            ApiClient.GetAsync<FollowUpSummary>("tenant/follow-ups?countsOnly=true" + (scope != null ? "&scope=" + scope : ""));

        private static string Short(string text) => string.IsNullOrEmpty(text) ? "" : text.Length <= 28 ? text : text.Substring(0, 27).TrimEnd() + "…";
        private static string Days(int days) => Formats.Age(days);   // U4: "Since Oct 2025" past 60 days
    }
}
