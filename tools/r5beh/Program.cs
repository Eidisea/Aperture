using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Reflection;
using System.Threading.Tasks;
using System.Windows.Forms;
using Aperture.Charts;
using Newtonsoft.Json.Linq;
using ScottPlot.WinForms;
using Aperture_CRM.Services;
using Aperture_CRM.Themes;
using Aperture_CRM.Views.Shared;
using Aperture_CRM.Views.Shared.Base;
using Aperture_CRM.Models.AdminClient.StoreAdministration;
using Aperture_CRM.Models.Manager.ReportsAndAnalytics;
using Aperture_CRM.Models.Shared.Auth;
using Aperture_CRM.Models.Shared.Common;
using Aperture_CRM.Models.Shared.MessageStaff;
using Aperture_CRM.Models.Shared.ReportsAndAnalytics;
using Aperture_CRM.Models.SuperAdmin.PlatformAdministration;
using Aperture_CRM.Views.Manager.ReportsAndAnalytics.ManageRetentionActions;
using Aperture_CRM.Views.Shared.CustomerManagement.ManageCustomers;
using Aperture_CRM.Views.Shared.ReportsAndAnalytics.ViewBiDashboard;

// Revisions R5 behavior checks, text only: the shell sits off-screen at -6000,-6000 and nothing is captured or looked at (a chart is
// laid out in memory so mouse points can be computed; that image is thrown away).
// Done when: six cards, six different chart types; hover on every graph; for each graph two parts whose detail panel count equals
// the graph's number (12 pairs); a scatter dot opens the right customer; a band click lists exactly that band's customers.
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
    static void Main()
    {
        Console.OutputEncoding = System.Text.Encoding.UTF8;
        UiTheme.LoadFonts();
        var h = new HttpClient { BaseAddress = new Uri("https://localhost:7199/"), Timeout = TimeSpan.FromSeconds(300) };
        h.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        typeof(ApiClient).GetField("Http", Any).SetValue(null, h);
        var seed = JObject.Parse(File.ReadAllText(@"C:\Users\User\Desktop\IT13 Visual Programming\03 Source Code\Aperture CRM\Aperture.api\appsettings.Development.json"))
            ["SeedUsers"].First(u => (string)u["Username"] == "manager2");
        Session.Start(ApiClient.PostAsync<LoginResponse>("auth/login", new LoginRequest { Username = "manager2", Password = (string)seed["Password"] }).GetAwaiter().GetResult());
        Console.WriteLine($"signed in as manager2 · {Session.CompanyName} · plan {Session.PlanCode}");
        var shell = new MainShellForm
        {
            StartPosition = FormStartPosition.Manual, Location = new System.Drawing.Point(-6000, -6000),
            Size = new System.Drawing.Size(1600, 950), ShowInTaskbar = false, WindowState = FormWindowState.Normal
        };
        shell.Shown += async (o, e) =>
        {
            try { await Run(shell); }
            catch (Exception ex) { _fails++; Console.WriteLine("CRASH " + ex); }
            shell.Close();
        };
        Application.Run(shell);
        Console.WriteLine($"\n{_passes}/{_passes + _fails} passed");
    }

    static Control Content(MainShellForm shell) => shell.Controls.Find("pnlContent", true).First();
    static T Open<T>(MainShellForm shell) where T : SidePanelBase => Content(shell).Controls.OfType<T>().FirstOrDefault(p => !p.IsDisposed);
    static void Invoke(object target, string method, params object[] args) => target.GetType().GetMethod(method, Any).Invoke(target, args);

    static System.Drawing.Point PointOf(ViewBiDashboardView dash, GraphPart part)
    {
        var p = dash.PlotOf(part.Graph);
        using (p.Plot.GetImage(p.Width, p.Height)) { }
        return dash.PointOf(part);
    }

    static async Task Run(MainShellForm shell)
    {
        await Task.Delay(3000);
        var dash = shell.Open(Feature.BusinessIntelligence) as ViewBiDashboardView;
        await WaitFor(() => dash?.Data != null);
        Check("the dashboard opens and loads", dash?.Data != null);
        if (dash?.Data == null) return;
        var g = dash.Data.Graphs;

        // ---------- six cards, six different chart types ----------
        Console.WriteLine("\n== Chart type per graph");
        var expected = new[] { "Stacked area", "Doughnut", "Horizontal bar", "Heatmap", "Line", "Scatter" };
        string Plottables(int i) => string.Join(", ", dash.PlotOf(i).Plot.GetPlottables().GroupBy(x => x.GetType().Name).Select(x => $"{x.Key}×{x.Count()}"));
        for (var i = 1; i <= 6; i++) Console.WriteLine($"  Graph {i}: card label '{dash.ChartTypeLabel(i)}' · API '{g.Notes[i - 1].ChartType}' · drawn with {Plottables(i)}");
        Check("each card is labelled with its chart type, as R5 lists them", Enumerable.Range(1, 6).All(i => dash.ChartTypeLabel(i) == expected[i - 1]));
        bool Has(int i, string type) => dash.PlotOf(i).Plot.GetPlottables().Any(x => x.GetType().Name == type);
        var drawn = new Dictionary<string, bool>
        {
            ["1 stacked area (filled bands under a line)"] = Has(1, "FillY") && Has(1, "Scatter") && !Has(1, "BarPlot"),
            ["2 doughnut (ring segments, no bars)"] = Has(2, "Polygon") && !Has(2, "BarPlot"),
            ["3 horizontal bar (the only bar chart)"] = Has(3, "BarPlot") && Enumerable.Range(1, 6).Count(i => Has(i, "BarPlot")) == 1,
            ["4 heatmap (cells with counts)"] = Has(4, "Rectangle") && Has(4, "Text") && !Has(4, "BarPlot"),
            ["5 line (markers and the dashed limit)"] = Has(5, "Scatter") && Has(5, "Markers") && Has(5, "HorizontalLine") && !Has(5, "BarPlot"),
            ["6 scatter (dots on band stripes)"] = Has(6, "Markers") && Has(6, "VerticalSpan") && !Has(6, "BarPlot"),
        };
        Check("no type used twice: one bar chart, one pie-family chart, each plot drawn as its type: " + string.Join("; ", drawn.Where(x => !x.Value).Select(x => x.Key)),
            drawn.Values.All(v => v));

        // ---------- the two parts per graph ----------
        var parts = new List<GraphPart>();
        GraphPart Key(int n, string key) => GraphParts.All(g, n).First(p => p.Key == key);
        var busiest = g.ReturningVsNew.OrderByDescending(m => m.Total).First();
        parts.Add(Key(1, busiest.Month + ":returning"));
        var quieter = g.ReturningVsNew.Where(m => m.Total > 0 && m.Month != busiest.Month).OrderByDescending(m => m.Total).First();
        parts.Add(Key(1, quieter.Month + ":all"));   // a click above both bands: the month's total
        var slices = GraphParts.All(g, 2).ToList();
        parts.Add(slices.First());
        parts.Add(slices.FirstOrDefault(s => s.Key == "other") ?? slices[1]);
        parts.AddRange(GraphParts.All(g, 3).Take(2));
        parts.Add(GraphParts.All(g, 4).First(p => p.Label.EndsWith("· Retained")));
        parts.Add(GraphParts.All(g, 4).Last(p => p.Label.EndsWith("· No response")));
        parts.AddRange(GraphParts.All(g, 5).OrderByDescending(p => g.ResolutionSpeed.First(m => m.Month == p.Key).Average).Take(2));
        parts.AddRange(GraphParts.All(g, 6).Take(2));

        // ---------- hover ----------
        Console.WriteLine("\n== Hover cards (two parts per graph, and a scatter dot)");
        var top = g.ValuePoints.First();
        var dotPart = GraphParts.Customers(g).First(p => p.CustomerId == top.CustomerId);
        foreach (var part in parts.Concat(new[] { dotPart }))
        {
            var plot = dash.PlotOf(part.Graph);
            var at = PointOf(dash, part);
            Invoke(dash, "plot_MouseMove", plot, new MouseEventArgs(MouseButtons.None, 0, at.X, at.Y, 0));
            var tip = ChartTheme.ChartTipText(plot);
            Check($"Graph {part.Graph} hover: {(tip == null ? "no card" : string.Join(" | ", tip))}", tip != null && tip[0] == part.Label && tip[1] == part.Value, tip?[0]);
            Invoke(dash, "plot_MouseLeave", plot, EventArgs.Empty);
        }

        // ---------- click: the 12 count pairs ----------
        Console.WriteLine("\n== Click: the detail panel's records vs the graph's number");
        foreach (var part in parts)
        {
            var at = PointOf(dash, part);
            Invoke(dash, "plot_MouseClick", dash.PlotOf(part.Graph), new MouseEventArgs(MouseButtons.Left, 1, at.X, at.Y, 0));
            GraphDetailPanel panel = null;
            await WaitFor(() => (panel = Open<GraphDetailPanel>(shell)) != null && panel.Records != null, 120);
            Check($"Graph {part.Graph} · {part.Label}: graph {part.Count} = panel {panel?.Records.Total}",
                panel != null && panel.Part.Key == part.Key && panel.Records.Total == part.Count);
            panel?.ClosePanel();
        }

        // ---------- a scatter dot opens its customer; a band lists exactly its customers ----------
        Console.WriteLine("\n== Scatter");
        var dotAt = PointOf(dash, dotPart);
        Invoke(dash, "plot_MouseClick", dash.PlotOf(6), new MouseEventArgs(MouseButtons.Left, 1, dotAt.X, dotAt.Y, 0));
        CustomerPanel customer = null;
        await WaitFor(() => (customer = Open<CustomerPanel>(shell)) != null && Find<Label>(customer, "lblTitle").Text == top.Name, 60);
        Check($"a dot opens that customer's panel: dot '{top.Name}' (#{top.CustomerId}, {top.Segment}, ₱{top.LifetimeValue:N0}, {top.DaysSinceLast} days) → panel '{customer?.Controls.Find("lblTitle", true).FirstOrDefault()?.Text}'",
            customer != null && Find<Label>(customer, "lblTitle").Text == top.Name && Open<GraphDetailPanel>(shell) == null);
        customer?.ClosePanel();
        foreach (var band in GraphParts.All(g, 6).Take(2))
        {
            var at = PointOf(dash, band);
            Invoke(dash, "plot_MouseClick", dash.PlotOf(6), new MouseEventArgs(MouseButtons.Left, 1, at.X, at.Y, 0));
            GraphDetailPanel panel = null;
            await WaitFor(() => (panel = Open<GraphDetailPanel>(shell)) != null && panel.Records != null, 60);
            var stripe = GraphParts.Stripes(g).First(s => s.Key == band.Key);
            var inBand = g.ValuePoints.Where(p => (double)p.LifetimeValue >= stripe.Min && (double)p.LifetimeValue < stripe.Max).Select(p => p.CustomerId).OrderBy(x => x).ToList();
            var listed = panel?.Records.Items.Select(r => r.Id).OrderBy(x => x).ToList() ?? new List<int>();
            Check($"a click on the '{band.Label}' stripe away from the dots lists exactly its {inBand.Count} customers (listed {listed.Count}, same IDs: {inBand.SequenceEqual(listed)})",
                panel != null && inBand.SequenceEqual(listed));
            if (band.Key == GraphParts.All(g, 6).First().Key)
            {
                Find<Button>(panel, "btnLogAction").PerformClick();
                LogActionPanel log = null;
                await WaitFor(() => (log = Open<LogActionPanel>(shell)) != null && log.BasedOnChip != null, 60);
                Check($"Log retention action from the scatter opens with Based on = '{log?.BasedOnChip}' and its {log?.Choices.Count} customers", log?.BasedOnChip == "Value at risk" && log.Choices.Count == inBand.Count);
                log?.ClosePanel();
            }
            else panel?.ClosePanel();
        }

        // ---------- the detail panel from a heatmap cell ----------
        var cell = GraphParts.All(g, 4).First();
        var cellAt = PointOf(dash, cell);
        Invoke(dash, "plot_MouseClick", dash.PlotOf(4), new MouseEventArgs(MouseButtons.Left, 1, cellAt.X, cellAt.Y, 0));
        GraphDetailPanel heat = null;
        await WaitFor(() => (heat = Open<GraphDetailPanel>(shell)) != null && heat.Records != null, 60);
        Check($"a heatmap cell opens its detail panel: '{heat?.Texts.Subtitle}' · {heat?.Records.Total} records · source: {heat?.Records.SourceText}",
            heat != null && heat.Records.Total == cell.Count);
        heat?.ClosePanel();
    }
}
