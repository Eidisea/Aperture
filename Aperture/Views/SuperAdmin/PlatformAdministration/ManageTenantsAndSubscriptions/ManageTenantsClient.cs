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
using Aperture_CRM.Models.Shared.Sync;
using Aperture_CRM.Models.SuperAdmin.PlatformAdministration;
using Aperture_CRM.Views.SuperAdmin.PlatformAdministration.ViewMasterDashboard;

namespace Aperture_CRM.Views.SuperAdmin.PlatformAdministration.ManageTenantsAndSubscriptions
{
    /// <summary>
    /// UC-09 Manage tenants and subscriptions and UC-10 View the master dashboard (Super Admin; FRONTEND-HANDOFF §6.1 item 2):
    /// the Platform workspace's Overview and Tenants &amp; Subscriptions tabs, a tenant's panel (plan, subscription dates,
    /// suspend or reactivate) and Mode B onboarding. Reads and writes the master database only (/master/*).
    /// </summary>
    public sealed class ManageTenantsClient
    {
        private static readonly CultureInfo En = CultureInfo.GetCultureInfo("en-US");

        // ---------------- the Overview ----------------
        public Task<MasterDashboard> DashboardAsync(CancellationToken ct = default) => ApiClient.GetAsync<MasterDashboard>("master/dashboard", ct);

        public List<PlanRow> PlanRows(MasterDashboard d) => d.ByPlan.Select(p => new PlanRow
        {
            Plan = p.PlanName, Fee = Money(p.MonthlyFee), Tenants = p.TenantCount, Active = p.ActiveCount,
            Revenue = Money(p.MonthlyRevenue), PlanCode = p.PlanCode
        }).ToList();

        public static string Money(decimal v) => "₱" + v.ToString("N0", En);

        /// <summary>"Nov" or "Jan 27": a year shows where it changes.</summary>
        public static string ShortMonth(string yyyyMM)
        {
            var d = DateTime.ParseExact(yyyyMM + "-01", "yyyy-MM-dd", En);
            return d.Month == 1 || d.Month == 12 ? d.ToString("MMM yy", En) : d.ToString("MMM", En);
        }

        public static string LongMonth(string yyyyMM) => DateTime.ParseExact(yyyyMM + "-01", "yyyy-MM-dd", En).ToString("MMMM yyyy", En);

        // ---------------- Tenants & Subscriptions ----------------
        public static readonly string[] StatusFilters = { "All", "Active", "Expiring soon", "Suspended", "Expired" };

        /// <summary>One word for a store's state, the same on the list, the panel and the filter.</summary>
        public static string StatusOf(TenantSummary t) =>
            !t.IsActive || string.Equals(t.Status, "Suspended", StringComparison.OrdinalIgnoreCase) ? "Suspended"
            : t.IsExpired ? "Expired"
            : t.IsExpiringSoon ? "Expiring soon"
            : "Active";

        public static string DaysLeft(TenantSummary t) =>
            t.IsExpired ? "Ended" : t.DaysRemaining == 1 ? "1 day" : $"{t.DaysRemaining:N0} days";

        public async Task<(List<TenantListRow> Rows, int Total)> PageAsync(string query, int page, int size, CancellationToken ct,
            object plan, object status, ListSort sort)
        {
            // "Expiring soon" is a window, not a stored status: the API takes it as expiringWithinDays
            var label = status as string;
            var expiring = label == "Expiring soon" ? (object)30 : null;
            var statusValue = label == "Expiring soon" ? null : label;
            var result = await Lookups.PageAsync<TenantSummary>("master/tenants", query, page, size, ct, ("plan", plan), ("status", statusValue),
                ("expiringWithinDays", expiring), ("sortBy", sort?.By), ("sortDir", sort?.Dir));
            return (result.Items.Select(t => new TenantListRow
            {
                CompanyName = t.CompanyName, Code = t.CompanyCode, Plan = t.PlanName, Status = StatusOf(t),
                Ends = t.SubscriptionEnd.ToString("MMM d, yyyy", En), DaysLeft = DaysLeft(t), Users = t.UserCount, Tenant = t
            }).ToList(), result.Total);
        }

        public Task<List<PlanView>> PlansAsync() => ApiClient.GetAsync<List<PlanView>>("master/plans");

        // ---------------- a tenant ----------------
        public Task<TenantDetail> DetailAsync(int companyId) => ApiClient.GetAsync<TenantDetail>($"master/tenants/{companyId}");

        public Task<TenantDetail> ChangePlanAsync(int companyId, string planCode)
        {
            if (string.IsNullOrEmpty(planCode)) throw new InputException("planCode", "Pick a subscription plan.");
            return ApiClient.PutAsync<TenantDetail>($"master/tenants/{companyId}/plan", new { planCode });
        }

        public Task<TenantDetail> ChangeSubscriptionAsync(int companyId, DateTime start, DateTime end)
        {
            if (end.Date < start.Date) throw new InputException("subscriptionEnd", "The end date must be on or after the start date.");
            return ApiClient.PutAsync<TenantDetail>($"master/tenants/{companyId}/subscription",
                new { subscriptionStart = start.Date, subscriptionEnd = end.Date });
        }

        public Task<TenantDetail> SetActiveAsync(int companyId, bool active) =>
            ApiClient.PostAsync<TenantDetail>($"master/tenants/{companyId}/{(active ? "reactivate" : "suspend")}", new { });

        // ---------------- Mode B onboarding ----------------
        public sealed class Onboarding
        {
            public string CompanyCode, CompanyName, PlanCode, AdminFullName, AdminUsername, ServerName, DatabaseName, SqlUserId, SqlPassword;
            public DateTime SubscriptionStart, SubscriptionEnd;
        }

        /// <summary>
        /// POST /master/tenants after the client checks (every field filled, end on or after start). The API then tests the
        /// pre-created database and login, migrates it, adds the defaults and the first Admin Client, and answers once with the
        /// temporary password. Every missing field is reported at once, under its own field.
        /// </summary>
        public Task<TenantOnboarded> OnboardAsync(Onboarding o)
        {
            string T(string v) => (v ?? "").Trim();
            var missing = new Dictionary<string, string>();
            if (T(o.CompanyCode).Length == 0) missing["companyCode"] = "Enter the company code, like COMP004.";
            if (T(o.CompanyName).Length == 0) missing["companyName"] = "Enter the company name.";
            if (string.IsNullOrEmpty(o.PlanCode)) missing["planCode"] = "Pick a subscription plan.";
            if (o.SubscriptionEnd.Date < o.SubscriptionStart.Date) missing["subscriptionEnd"] = "The end date must be on or after the start date.";
            if (T(o.AdminFullName).Length == 0) missing["adminFullName"] = "Enter the Admin Client's full name.";
            if (T(o.AdminUsername).Length == 0) missing["adminUsername"] = "Enter a username for the Admin Client.";
            if (T(o.ServerName).Length == 0) missing["serverName"] = "Enter the SQL server name.";
            if (T(o.DatabaseName).Length == 0) missing["databaseName"] = "Enter the database name.";
            if (T(o.SqlUserId).Length == 0) missing["sqlUserId"] = "Enter the database login.";
            if (string.IsNullOrEmpty(o.SqlPassword)) missing["sqlPassword"] = "Enter the database login's password.";
            if (missing.Count > 0) throw new InputErrors(missing);
            return ApiClient.PostAsync<TenantOnboarded>("master/tenants", new
            {
                companyCode = T(o.CompanyCode), companyName = T(o.CompanyName), planCode = o.PlanCode,
                subscriptionStart = o.SubscriptionStart.Date, subscriptionEnd = o.SubscriptionEnd.Date,
                adminFullName = T(o.AdminFullName), adminUsername = T(o.AdminUsername),
                serverName = T(o.ServerName), databaseName = T(o.DatabaseName), sqlUserId = T(o.SqlUserId), sqlPassword = o.SqlPassword
            });
        }

        /// <summary>Several client-side field errors at once, keyed like ProblemDetails.errors.</summary>
        public sealed class InputErrors : Exception
        {
            public InputErrors(IReadOnlyDictionary<string, string> errors) : base(errors.Values.First()) => Errors = errors;
            public IReadOnlyDictionary<string, string> Errors { get; }
        }
    }
}
