using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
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

namespace Aperture_CRM.Views.Shared.ReportsAndAnalytics.ViewBiDashboard
{
    /// <summary>
    /// UC View BI dashboard (Lab 2): the 7 KPIs and 6 graphs for a period, and a graph's detail panel with the records
    /// behind the clicked number (Revisions R3) and Log action for their customers (ViewBiDashboardView, GraphDetailPanel).
    /// </summary>
    public sealed class ViewBiDashboardClient
    {
        public ViewBiDashboardClient() { }

        private static readonly CultureInfo En = CultureInfo.InvariantCulture;

        /// <summary>GET /tenant/bi/summary: the KPIs (with the previous period), the 6 graphs and their notes.</summary>
        public Task<BiSummary> SummaryAsync(DateTime from, DateTime to) =>
            ApiClient.GetAsync<BiSummary>($"tenant/bi/summary?from={from:yyyy-MM-dd}&to={to:yyyy-MM-dd}");

        // ---------------- a graph's detail panel ----------------
        /// <summary>A manager logs retention actions (UC-07) from the panel.</summary>
        public bool CanLogAction => Session.IsInRole(Roles.Manager);

        /// <summary>One page of the records behind the clicked part; their count matches the graph's number.</summary>
        public Task<BiRecordsPage> RecordsAsync(GraphPart part, DateTime from, DateTime to, int page, int size) =>
            ApiClient.GetAsync<BiRecordsPage>(
                $"tenant/bi/graphs/{part.Graph}/records?key={Uri.EscapeDataString(part.Key)}&from={from:yyyy-MM-dd}&to={to:yyyy-MM-dd}&page={page}&size={size}");

        /// <summary>Phase E (Note 4): underlying rows behind one KPI tile (GET /tenant/bi/kpis/{key}/records).</summary>
        public Task<BiRecordsPage> KpiRecordsAsync(string key, DateTime from, DateTime to, int page, int size) =>
            ApiClient.GetAsync<BiRecordsPage>(
                $"tenant/bi/kpis/{Uri.EscapeDataString(key)}/records?from={from:yyyy-MM-dd}&to={to:yyyy-MM-dd}&page={page}&size={size}");

        public List<GraphRecordRow> RecordRows(BiRecordsPage page)
        {
            string Day(DateTime? d) => d == null ? "" : d.Value.ToString(d.Value.Year == DateTime.Today.Year ? "MMM d" : "MMM d, yyyy", En);
            return page.Items.Select(r => new GraphRecordRow
            {
                Source = r, Date = Day(r.Date), Ref = r.Ref, Customer = r.CustomerName, Detail = r.Detail, Amount = r.Value,
                Days = r.Value?.ToString("0.0", En), Status = r.Status
            }).ToList();
        }

        /// <summary>The customers behind the number, in the list's order, each once (every page, not just the one on screen).</summary>
        public async Task<List<CustomerChoice>> CustomersAsync(GraphPart part, DateTime from, DateTime to)
        {
            var seen = new HashSet<int>();
            var choices = new List<CustomerChoice>();
            for (var page = 1; page <= 20; page++)
            {
                var r = await RecordsAsync(part, from, to, page, 100);
                foreach (var x in r.Items.Where(x => x.CustomerId != null && seen.Add(x.CustomerId.Value)))
                    choices.Add(new CustomerChoice
                    {
                        CustomerId = x.CustomerId.Value,
                        Display = r.Kind == "customer" ? $"{x.CustomerName} · {x.Status} · {GraphParts.Peso(x.Value ?? 0)}" : x.CustomerName
                    });
                if (page * 100 >= r.Total) break;
            }
            return choices;
        }
    }
}
