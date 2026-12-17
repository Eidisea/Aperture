using System;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Reflection;
using System.Threading.Tasks;
using System.Windows.Forms;
using Newtonsoft.Json.Linq;
using ScottPlot.WinForms;
using Aperture_CRM.Services;
using Aperture_CRM.Themes;
using Aperture_CRM.Views.Shared;
using Aperture_CRM.Models.AdminClient.StoreAdministration;
using Aperture_CRM.Models.Manager.ReportsAndAnalytics;
using Aperture_CRM.Models.Shared.Auth;
using Aperture_CRM.Models.Shared.Common;
using Aperture_CRM.Models.Shared.MessageStaff;
using Aperture_CRM.Models.Shared.ReportsAndAnalytics;
using Aperture_CRM.Models.SuperAdmin.PlatformAdministration;
using Aperture_CRM.Views.Manager.ReportsAndAnalytics.ManageRetentionActions;
using Aperture_CRM.Views.Shared.CustomerManagement.LogCustomerInteraction;
using Aperture_CRM.Views.Shared.ReportsAndAnalytics.GeneratePdfReport;
using Aperture_CRM.Views.Shared.ReportsAndAnalytics.ViewBiDashboard;

// Phase 13 behavior checks, text only: the shell sits off-screen at -6000,-6000 and nothing is captured or looked at.
// arg 0: the user (manager2 = tenant B, Standard; manager = tenant A, Basic).
static class Program
{
    const BindingFlags Any = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;
    static int _fails, _passes;

    static void Check(string name, bool ok, string info = "")
    {
        if (ok) _passes++; else _fails++;
        Console.WriteLine((ok ? "PASS " : "FAIL ") + name + (ok ? "" : "  -> " + info));
    }

    static async Task<bool> WaitFor(Func<bool> done, int seconds = 90)
    {
        var until = DateTime.Now.AddSeconds(seconds);
        while (DateTime.Now < until) { if (done()) { await Task.Delay(300); return true; } await Task.Delay(200); }
        return false;
    }

    static T Find<T>(Control root, string name) where T : Control => root.Controls.Find(name, true).OfType<T>().FirstOrDefault();

    [STAThread]
    static void Main(string[] args)
    {
        var user = args.Length > 0 ? args[0] : "manager2";
        UiTheme.LoadFonts();
        var h = new HttpClient { BaseAddress = new Uri("https://localhost:7199/"), Timeout = TimeSpan.FromSeconds(180) };
        h.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        typeof(ApiClient).GetField("Http", Any).SetValue(null, h);
        var seed = JObject.Parse(File.ReadAllText(@"C:\Users\User\Desktop\IT13 Visual Programming\03 Source Code\Aperture CRM\Aperture.api\appsettings.Development.json"))
            ["SeedUsers"].First(u => (string)u["Username"] == user);
        Session.Start(ApiClient.PostAsync<LoginResponse>("auth/login", new LoginRequest { Username = user, Password = (string)seed["Password"] }).GetAwaiter().GetResult());
        Console.WriteLine($"signed in as {user} · {Session.CompanyName} · plan {Session.PlanCode}");

        var shell = new MainShellForm
        {
            StartPosition = FormStartPosition.Manual, Location = new System.Drawing.Point(-6000, -6000),
            Size = new System.Drawing.Size(1600, 950), ShowInTaskbar = false, WindowState = FormWindowState.Normal
        };
        shell.Shown += async (o, e) =>
        {
            try { await (Session.PlanCode == "BASIC" ? Basic(shell) : Standard(shell)); }
            catch (Exception ex) { _fails++; Console.WriteLine("CRASH " + ex); }
            shell.Close();
        };
        Application.Run(shell);
        Console.WriteLine($"{_passes}/{_passes + _fails} passed");
    }

    static async Task Basic(MainShellForm shell)
    {
        await Task.Delay(3000);
        Check("Basic store: Dashboard is not in the plan", !Features.Has(Feature.BusinessIntelligence));
        Check("Basic store: no Dashboard view opens", shell.Open(Feature.BusinessIntelligence) == null);
        Check("Basic store: no Retention view opens", shell.Open(Feature.Retention) == null);
    }

    /// <summary>
    /// The mouse point over a bar. The off-screen window is never painted, so the chart is laid out in memory first (the image is
    /// thrown away, never saved or looked at); then data units go to the chart's pixels and on to the control's.
    /// </summary>
    static System.Drawing.Point BarPoint(FormsPlot p, double x, double y)
    {
        using (p.Plot.GetImage(p.Width, p.Height)) { }
        var figure = p.Plot.RenderManager.LastRender.FigureRect;
        var k = p.Width / figure.Width;
        var px = p.Plot.GetPixel(new ScottPlot.Coordinates(x, y));
        return new System.Drawing.Point((int)(px.X * k), (int)(px.Y * k));
    }

    static async Task Standard(MainShellForm shell)
    {
        await Task.Delay(3000);
        Check("Standard Manager: Dashboard is available", Features.Has(Feature.BusinessIntelligence));
        var dash = shell.Open(Feature.BusinessIntelligence) as ViewBiDashboardView;
        Check("the Dashboard view opens", dash != null);
        if (dash == null) return;
        await WaitFor(() => dash.Data != null);
        var d = dash.Data;
        Check($"12-month period loaded: {d?.From:yyyy-MM-dd} to {d?.To:yyyy-MM-dd} · subtitle '{Find<Label>(dash, "lblSubtitle").Text}'", d != null);

        string Tiles() => string.Join(" | ", Enumerable.Range(1, 7).Select(i => $"{Find<Label>(dash, $"lblKpi{i}Caption").Text}: {Find<Label>(dash, $"lblKpi{i}Value").Text} ({Find<Label>(dash, $"lblKpi{i}Change").Text})"));
        var tiles12 = Tiles();
        Console.WriteLine("  tiles: " + tiles12);
        Check("7 KPI tiles, all filled", Enumerable.Range(1, 7).All(i => Find<Label>(dash, $"lblKpi{i}Value").Text != "—"));
        var titles = Enumerable.Range(1, 6).Select(i => Find<Label>(dash, $"lblChart{i}Title").Text).ToList();
        Check("exactly 6 graphs, each titled with its question: " + string.Join(" / ", titles), titles.Count == 6 && titles.All(t => t.EndsWith("?")));
        var plots = Enumerable.Range(1, 6).Select(i => Find<FormsPlot>(dash, $"plot{i}")).ToList();
        var counts = plots.Select(p => p.Plot.GetPlottables().Count()).ToList();
        Check("every graph has its series drawn (plottables per graph: " + string.Join(", ", counts) + ")", counts.All(n => n >= 1));
        for (var i = 1; i <= 6; i++) Console.WriteLine($"  graph {i} note: {Find<Label>(dash, $"lblChart{i}Insight").Text}");
        string Shape() => string.Join(";", plots.Take(5).Select(p => string.Join(",", p.Plot.GetPlottables().Select(x => x.GetType().Name + ":" + x.GetAxisLimits()))));
        var shape12 = Shape();

        // the period changes every tile and graph
        dash.SelectPeriod("Last 3 months");
        await WaitFor(() => dash.Data != null && dash.Data.From != d.From);
        var tiles3 = Tiles();
        Console.WriteLine("  tiles (3 months): " + tiles3);
        Check($"Last 3 months reloads: {dash.Data.From:yyyy-MM-dd} to {dash.Data.To:yyyy-MM-dd}", dash.Data.From > d.From);
        Check("the tiles change with the period", tiles3 != tiles12);
        Check("graphs 1 to 5 change with the period", Shape() != shape12);
        dash.SelectPeriod("Last 12 months");
        await WaitFor(() => dash.Data != null && dash.Data.From == d.From);

        // click-through. Since R3 a click on a mark opens the graph's detail panel, and its "Open full list" opens the list
        // (r3beh posts the real clicks; here the panel is opened directly and its button pressed).
        async Task<Control> FullList(GraphPart part)
        {
            dash.OpenDetail(part);
            GraphDetailPanel panel = null;
            await WaitFor(() => (panel = shell.Controls.Find("pnlContent", true).First().Controls.OfType<GraphDetailPanel>().FirstOrDefault(x => !x.IsDisposed)) != null && panel.Records != null, 120);
            Find<Button>(panel, "btnFullList").PerformClick();
            return shell.Controls.Find("pnlContent", true).First();
        }
        T FindControl<T>(Control root) where T : Control
        {
            foreach (Control c in root.Controls)
            {
                if (c is T hit && !hit.IsDisposed) return hit;
                var nested = FindControl<T>(c);
                if (nested != null) return nested;
            }
            return null;
        }
        var top = GraphParts.All(dash.Data.Graphs, 3).First();
        var content = await FullList(top);
        var list = FindControl<LogCustomerInteractionView>(content);
        await WaitFor(() => list != null && list.Total > 0 && !list.UseWaitCursor, 60);
        var chips = string.Join(" | ", list?.Controls.Find("flpFilters", true).First().Controls.OfType<Control>().Select(c => c.Text).Where(t => !string.IsNullOrEmpty(t)) ?? new string[0]);
        Check($"Graph 3 '{top.Label}' opens Interactions: {list?.Total} rows = bar {top.Count} · chips: {chips}", list != null && list.Total == top.Count);

        dash = shell.Open(Feature.BusinessIntelligence) as ViewBiDashboardView;
        await WaitFor(() => dash.Data != null);
        var topic = GraphParts.All(dash.Data.Graphs, 2).First();
        content = await FullList(topic);
        list = FindControl<LogCustomerInteractionView>(content);
        await WaitFor(() => list != null && list.Total == topic.Count && !list.UseWaitCursor, 60);
        Check($"Graph 2 '{topic.Label}' opens its inquiries: {list?.Total} rows = bar {topic.Count}", list != null && list.Total == topic.Count);

        dash = shell.Open(Feature.BusinessIntelligence) as ViewBiDashboardView;
        await WaitFor(() => dash.Data != null);
        content = await FullList(GraphParts.All(dash.Data.Graphs, 6).First());
        var ret = content.Controls.OfType<ManageRetentionActionsView>().FirstOrDefault();
        await WaitFor(() => ret != null && ret.AtRisk.Total > 0 && !ret.AtRisk.UseWaitCursor, 60);
        var seg = dash.Data.Graphs.ValueAtRisk.Sum(x => x.Customers);   // R5: the value bands replaced the doughnut
        Check($"Graph 6 opens Retention › At risk: {ret?.AtRisk.Total} customers = all bands {seg}", ret != null && ret.AtRisk.Total == seg);

        // Export BI report -> Reports
        dash = shell.Open(Feature.BusinessIntelligence) as ViewBiDashboardView;
        await WaitFor(() => dash.Data != null);
        typeof(ViewBiDashboardView).GetMethod("btnExport_Click", Any).Invoke(dash, new object[] { null, EventArgs.Empty });
        await Task.Delay(1500);
        Check("Export BI report opens Reports", shell.Controls.Find("pnlContent", true).First().Controls.OfType<GeneratePdfReportView>().Any(v => v.Visible));
    }
}
