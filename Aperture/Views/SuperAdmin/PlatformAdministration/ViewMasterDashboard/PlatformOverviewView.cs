using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using Aperture.Charts;
using Aperture_CRM.Services;
using Aperture_CRM.Themes;
using Aperture_CRM.Views.Shared;
using Aperture_CRM.Views.Shared.Base;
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
using Aperture_CRM.Views.SuperAdmin.PlatformAdministration.ManageTenantsAndSubscriptions;

namespace Aperture_CRM.Views.SuperAdmin.PlatformAdministration.ViewMasterDashboard
{
    /// <summary>
    /// The Platform's Overview tab (UC-10, master BI; Super Admin): four numbers (Tenants, Active, Expiring ≤ 30 days, Monthly
    /// revenue), what each plan brings in, and subscription revenue for the last 12 months, all from GET /master/dashboard,
    /// which reads the master database only. Tenants, Active and Expiring, and every plan row, open the Tenants &amp;
    /// Subscriptions tab already filtered.
    /// </summary>
    public partial class PlatformOverviewView : ViewBase
    {
        private readonly ManageTenantsClient _client = new ManageTenantsClient();
        private MasterDashboard _data;
        private int _hovered = -1;

        public PlatformOverviewView()
        {
            InitializeComponent();
            AppEvents.Changed += OnChanged;
            Disposed += (s, e) => AppEvents.Changed -= OnChanged;
        }

        /// <summary>Asks the host to open the Tenants tab with a plan and/or status filter (null: no filter).</summary>
        public event Action<string, string> OpenTenants;

        public MasterDashboard Data => _data;

        protected override async Task OnFirstShownAsync()
        {
            foreach (var c in new DataGridViewColumn[] { colTenants, colActive, colRevenue })
            {
                c.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
                c.HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleRight;
            }
            foreach (var tile in new[] { pnlKpi1, pnlKpi2, pnlKpi3 })
            {
                tile.Cursor = Cursors.Hand;
                foreach (Control child in tile.Controls) { child.Cursor = Cursors.Hand; child.Click += (s, e) => kpi_Click(tile, e); }
            }
            ttKpi.SetToolTip(pnlKpi1, "See every store");
            ttKpi.SetToolTip(pnlKpi2, "See the active stores");
            ttKpi.SetToolTip(pnlKpi3, "See the stores to renew");
            await RefreshAsync();
        }

        private readonly ToolTip ttKpi = new ToolTip();

        private async void OnChanged(string what)
        {
            if (AppEvents.Is(what, AppEvents.Tenants) && !IsDisposed) await RefreshWhenShownAsync();
        }

        protected override async Task<int> LoadPageAsync(string query, int page, int size, CancellationToken ct)
        {
            try
            {
                Show(await _client.DashboardAsync(ct));
                lblLoading.Visible = false;
                return _data.ByPlan.Count;
            }
            catch (ApiException ex)
            {
                lblLoading.Text = "Couldn't load the overview. " + ex.Message;
                lblLoading.Visible = true;
            }
            return 0;
        }

        private void Show(MasterDashboard d)
        {
            _data = d;
            lblKpi1Value.Text = d.TotalTenants.ToString("N0");
            lblKpi1Change.Text = d.ExpiredOrSuspended == 0 ? "None suspended or ended" : $"{d.ExpiredOrSuspended:N0} suspended or ended";
            lblKpi2Value.Text = d.ActiveTenants.ToString("N0");
            lblKpi2Change.Text = "Paying and able to sign in";
            lblKpi3Value.Text = d.ExpiringWithin30Days.ToString("N0");
            lblKpi3Change.Text = d.ExpiringWithin30Days == 0 ? "Nothing to renew this month" : "Renew before they lose access";
            lblKpi4Value.Text = ManageTenantsClient.Money(d.MonthlySubscriptionRevenue);
            lblKpi4Change.Text = "Active subscriptions · " + d.AsOf.ToString("MMM d", System.Globalization.CultureInfo.GetCultureInfo("en-US"));
            dgvPlans.ShowRows(_client.PlanRows(d));
            dgvPlans.ClearSelection();
            DrawRevenue();
        }

        private void DrawRevenue()
        {
            if (_data == null || UiTheme.IsDesignTime(plotRevenue)) return;
            var months = _data.RevenueLast12Months;
            plotRevenue.Plot.Clear();
            plotRevenue.Plot.Axes.Left.TickGenerator = new ScottPlot.TickGenerators.NumericAutomatic();
            BiChartKit.DrawColumns(plotRevenue.Plot, ChartTheme.ChartPalette, months.Select(m => (double)m.Revenue).ToArray(), _hovered);
            ChartTheme.StyleChart(plotRevenue);
            var room = Math.Max(3, Math.Min(12, plotRevenue.Width / Math.Max(1, UiTheme.Px(plotRevenue, 56))));
            var (positions, labels) = BiChartKit.MonthTicks(months.Select(m => ManageTenantsClient.ShortMonth(m.Month)).ToList(), room);
            plotRevenue.Plot.Axes.Bottom.TickGenerator = new ScottPlot.TickGenerators.NumericManual(positions, labels);
            plotRevenue.Refresh();
        }

        // ---------------- clicks: a tile or a plan opens the Tenants tab, filtered ----------------
        private void kpi_Click(object sender, EventArgs e)
        {
            if (sender == pnlKpi1) OpenTenants?.Invoke(null, null);
            else if (sender == pnlKpi2) OpenTenants?.Invoke(null, "Active");
            else if (sender == pnlKpi3) OpenTenants?.Invoke(null, "Expiring soon");
        }

        private void dgvPlans_CellClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex >= 0) OpenPlan();
        }

        private void dgvPlans_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode != Keys.Enter) return;
            e.SuppressKeyPress = true;
            OpenPlan();
        }

        private void OpenPlan()
        {
            if (dgvPlans.Selected<PlanRow>() is PlanRow row) OpenTenants?.Invoke(row.PlanCode, null);
        }

        // ---------------- hover: the month's revenue and how many stores paid ----------------
        /// <summary>The month under a mouse point on the chart, or -1.</summary>
        public int MonthAt(System.Drawing.Point mouse)
        {
            if (_data == null) return -1;
            var at = Aperture_CRM.Views.Shared.ReportsAndAnalytics.ViewBiDashboard.ViewBiDashboardView.ToCoordinates(plotRevenue, mouse);
            if (at == null) return -1;
            var c = at.Value;
            var i = BiChartKit.ColumnAt(_data.RevenueLast12Months.Count, c.X);
            return i >= 0 && c.Y >= 0 && c.Y <= (double)_data.RevenueLast12Months[i].Revenue * 1.02 + 1 ? i : -1;
        }

        private void plotRevenue_MouseMove(object sender, MouseEventArgs e)
        {
            var i = MonthAt(e.Location);
            plotRevenue.Cursor = i < 0 ? Cursors.Default : Cursors.Hand;
            if (i != _hovered) { _hovered = i; DrawRevenue(); }
            if (i < 0) { ChartTheme.HideChartTip(plotRevenue); return; }
            var m = _data.RevenueLast12Months[i];
            ChartTheme.ShowChartTip(plotRevenue, e.Location, ManageTenantsClient.LongMonth(m.Month), ManageTenantsClient.Money(m.Revenue),
                m.ActiveTenants == 1 ? "1 store paying" : $"{m.ActiveTenants:N0} stores paying", "The monthly fees of the stores active that month");
        }

        private void plotRevenue_MouseLeave(object sender, EventArgs e)
        {
            ChartTheme.HideChartTip(plotRevenue);
            if (_hovered != -1) { _hovered = -1; DrawRevenue(); }
        }

        protected override string EmptyText() => "No plans yet.";

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            if (_data != null) DrawRevenue();
        }
    }
}
