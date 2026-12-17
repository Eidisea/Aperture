using System;
using System.Collections.Generic;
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
using Aperture_CRM.Views.Shared.Base;
using Aperture_CRM.Models.AdminClient.StoreAdministration;
using Aperture_CRM.Models.Manager.ReportsAndAnalytics;
using Aperture_CRM.Models.Shared.Auth;
using Aperture_CRM.Models.Shared.Common;
using Aperture_CRM.Models.Shared.MessageStaff;
using Aperture_CRM.Models.Shared.ReportsAndAnalytics;
using Aperture_CRM.Models.SuperAdmin.PlatformAdministration;
using Aperture_CRM.Views.Manager.ReportsAndAnalytics.ManageRetentionActions;
using Aperture_CRM.Views.Shared.CustomerManagement.LogCustomerInteraction;
using Aperture_CRM.Views.Shared.CustomerManagement.RecordCustomerTransaction;
using Aperture_CRM.Views.Shared.ReportsAndAnalytics.ViewBiDashboard;

// Revisions R3 behavior checks on the client, text only: the shell sits off-screen at -6000,-6000 and nothing is captured or
// looked at (a chart is laid out in memory so mouse points can be computed; that image is thrown away).
// Checks: the card texts; the hover card for two parts of every graph; the click opens the detail panel whose record count
// equals the graph's number (12 pairs); a row opens its own panel and Back returns; Log retention action from the
// value-at-risk graph opens with Based on = that graph and its customers to pick from; Open full list; the layout.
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
        var h = new HttpClient { BaseAddress = new Uri("https://localhost:7199/"), Timeout = TimeSpan.FromSeconds(300) };
        h.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        typeof(ApiClient).GetField("Http", Any).SetValue(null, h);
        var seed = JObject.Parse(File.ReadAllText(@"C:\Users\User\Desktop\IT13 Visual Programming\03 Source Code\Aperture CRM\Aperture.api\appsettings.Development.json"))
            ["SeedUsers"].First(u => (string)u["Username"] == user);
        Session.Start(ApiClient.PostAsync<LoginResponse>("auth/login", new LoginRequest { Username = user, Password = (string)seed["Password"] }).GetAwaiter().GetResult());
        Console.WriteLine($"signed in as {user} · {Session.CompanyName} · plan {Session.PlanCode} · role {Session.Role}");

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

    static async Task<ViewBiDashboardView> Dashboard(MainShellForm shell)
    {
        var dash = shell.Open(Feature.BusinessIntelligence) as ViewBiDashboardView;
        await WaitFor(() => dash?.Data != null);
        return dash;
    }

    /// <summary>The mouse point over a part, after the chart has been laid out in memory (the image is never saved or looked at).</summary>
    static System.Drawing.Point PointOf(ViewBiDashboardView dash, GraphPart part)
    {
        var p = dash.PlotOf(part.Graph);
        using (p.Plot.GetImage(p.Width, p.Height)) { }
        return dash.PointOf(part);
    }

    static async Task<GraphDetailPanel> Click(MainShellForm shell, ViewBiDashboardView dash, GraphPart part)
    {
        var at = PointOf(dash, part);
        Invoke(dash, "plot_MouseClick", dash.PlotOf(part.Graph), new MouseEventArgs(MouseButtons.Left, 1, at.X, at.Y, 0));
        GraphDetailPanel panel = null;
        await WaitFor(() => (panel = Open<GraphDetailPanel>(shell)) != null && panel.Records != null, 120);
        return panel;
    }

    static async Task Run(MainShellForm shell)
    {
        await Task.Delay(3000);
        var dash = await Dashboard(shell);
        Check("the dashboard opens and loads", dash?.Data != null);
        if (dash?.Data == null) return;
        var g = dash.Data.Graphs;
        Console.WriteLine($"  period {dash.Data.From:MMM d, yyyy} to {dash.Data.To:MMM d, yyyy}");

        // ---------- layout (the sketch) ----------
        var tlp = Find<TableLayoutPanel>(dash, "tlpCharts");
        string Cell(int i) { var c = Find<Panel>(dash, $"pnlChart{i}"); var pos = tlp.GetCellPosition(c); return $"G{i}@({pos.Column},{pos.Row}) {tlp.GetColumnSpan(c)}x{tlp.GetRowSpan(c)}"; }
        var cells = string.Join(" ", Enumerable.Range(1, 6).Select(Cell));
        Check("layout: Graph 1 big top left over 2 columns and 2 rows, 2 and 3 stacked on its right, 4 to 6 across the bottom · " + cells,
            cells == "G1@(0,0) 2x2 G2@(2,0) 1x1 G3@(2,1) 1x1 G4@(0,2) 1x1 G5@(1,2) 1x1 G6@(2,2) 1x1");
        var p1 = Find<Panel>(dash, "pnlChart1"); var p2 = Find<Panel>(dash, "pnlChart2"); var p4 = Find<Panel>(dash, "pnlChart4");
        Check($"Graph 1 is the big card: {p1.Width}x{p1.Height} vs Graph 2 {p2.Width}x{p2.Height}", p1.Width > p2.Width * 1.8 && p1.Height > p2.Height * 1.8);
        Check($"the page scrolls below its minimum height: AutoScroll={dash.AutoScroll}, min height {dash.AutoScrollMinSize.Height}px", dash.AutoScroll && dash.AutoScrollMinSize.Height > 0);
        var inputOff = Enumerable.Range(1, 6).All(i => !dash.PlotOf(i).UserInputProcessor.IsEnabled);
        Check("the charts ignore drag, wheel zoom and the right-click menu (the wheel scrolls the page)", inputOff);

        // ---------- the card texts ----------
        Console.WriteLine("\n== The six cards as the dashboard shows them");
        for (var i = 1; i <= 6; i++)
        {
            var (title, desc, insight) = dash.CardText(i);
            Console.WriteLine($"  Graph {i}. {title}\n    {desc.Replace("\n", "\n    ")}\n    {insight}");
        }
        Check("every card has its question, what it shows, how to read it, and a non-empty Insight line",
            Enumerable.Range(1, 6).All(i => dash.CardText(i).Title.EndsWith("?") && dash.CardText(i).Description.Length > 0
                                            && dash.CardText(i).Insight.StartsWith("Insight · ") && dash.CardText(i).Insight.Length > 20));

        // ---------- the parts checked: two per graph ----------
        var parts = new List<GraphPart>();
        GraphPart Key(int n, string key) => GraphParts.All(g, n).First(p => p.Key == key);
        var busiest = g.ReturningVsNew.OrderByDescending(m => m.Total).First();
        var mostNew = g.ReturningVsNew.OrderByDescending(m => m.New).First();
        parts.Add(Key(1, busiest.Month + ":returning"));
        parts.Add(Key(1, (mostNew.Month == busiest.Month ? g.ReturningVsNew.Where(m => m.New > 0 && m.Month != busiest.Month).OrderByDescending(m => m.New).First().Month : mostNew.Month) + ":new"));
        parts.AddRange(GraphParts.All(g, 2).Take(2));
        parts.AddRange(GraphParts.All(g, 3).Take(2));
        parts.Add(GraphParts.All(g, 4).First(p => p.Label.EndsWith("· Retained")));
        parts.Add(GraphParts.All(g, 4).Last(p => p.Label.EndsWith("· No response")));
        parts.AddRange(GraphParts.All(g, 5).OrderByDescending(p => g.ResolutionSpeed.First(m => m.Month == p.Key).Average).Take(2));
        parts.AddRange(GraphParts.All(g, 6).Take(2));

        // ---------- hover ----------
        Console.WriteLine("\n== Hover cards");
        foreach (var part in parts)
        {
            var plot = dash.PlotOf(part.Graph);
            var at = PointOf(dash, part);
            Invoke(dash, "plot_MouseMove", plot, new MouseEventArgs(MouseButtons.None, 0, at.X, at.Y, 0));
            var tip = ChartTheme.ChartTipText(plot);
            var ok = tip != null && tip[0] == part.Label && tip[1] == part.Value && tip[2].Length > 0 && tip[3].Length > 0 && plot.Cursor == Cursors.Hand;
            Check($"Graph {part.Graph} hover at ({at.X},{at.Y}): {(tip == null ? "no card" : string.Join(" | ", tip))}", ok, tip == null ? "hidden" : tip[0]);
        }
        var p5 = dash.PlotOf(5);
        var empty = g.ResolutionSpeed.FindIndex(m => m.Count == 0);
        if (empty >= 0)
        {
            using (p5.Plot.GetImage(p5.Width, p5.Height)) { }
            var px = p5.Plot.GetPixel(new ScottPlot.Coordinates(empty, 1));
            var k = p5.Width / p5.Plot.RenderManager.LastRender.FigureRect.Width;
            Invoke(dash, "plot_MouseMove", p5, new MouseEventArgs(MouseButtons.None, 0, (int)(px.X * k), (int)(px.Y * k), 0));
            Check($"no card over a month with nothing resolved ({g.ResolutionSpeed[empty].Month}), and the arrow cursor", ChartTheme.ChartTipText(p5) == null && p5.Cursor == Cursors.Default);
        }
        Invoke(dash, "plot_MouseLeave", dash.PlotOf(6), EventArgs.Empty);
        Check("the card hides when the mouse leaves the graph", ChartTheme.ChartTipText(dash.PlotOf(6)) == null);

        // ---------- click: the graph detail panel, and the count pairs ----------
        Console.WriteLine("\n== Click: the detail panel's records vs the graph's number");
        var sources = new Dictionary<int, string>();
        foreach (var part in parts)
        {
            var panel = await Click(shell, dash, part);
            var t = panel?.Texts;
            var grid = panel == null ? null : Find<DataGridView>(panel, "dgvRecords");
            var ok = panel != null && panel.Records.Total == part.Count && grid.Rows.Count == Math.Min(part.Count, Tokens.PageSizeDefault)
                     && t.Value.Subtitle == part.Header && t.Value.Source == panel.Records.SourceText && t.Value.Insight.Length > 0;
            Check($"Graph {part.Graph} · {part.Label}: graph {part.Count} = panel {panel?.Records.Total} (rows on page 1: {grid?.Rows.Count}) · header '{t?.Title} / {t?.Subtitle}'", ok);
            if (panel != null && !sources.ContainsKey(part.Graph)) sources[part.Graph] = panel.Records.SourceText;
            panel?.ClosePanel();
        }
        var width = UiTheme.Px(shell, Tokens.WSidePanelWide);
        var first = await Click(shell, dash, parts[2]);
        Check($"the detail panel is 560 px wide (here {first?.Width} px at {shell.DeviceDpi} DPI)", first != null && first.Width == width);
        Console.WriteLine("  where this comes from (one per graph):");
        foreach (var s in sources.OrderBy(x => x.Key)) Console.WriteLine($"    Graph {s.Key}: {s.Value}");
        Console.WriteLine($"  what this suggests (Graph 2):\n    {first?.Texts.Insight}\n    {first?.Texts.Suggestions.Replace("\n", "\n    ")}");

        // ---------- a row opens its own panel; Back returns to the graph ----------
        var g2 = Find<DataGridView>(first, "dgvRecords");
        Invoke(first, "dgvRecords_CellClick", g2, new DataGridViewCellEventArgs(0, 0));
        InteractionPanel inquiry = null;
        await WaitFor(() => (inquiry = Open<InteractionPanel>(shell)) != null);
        var back = inquiry == null ? null : Find<Button>(inquiry, "btnBack");
        // the Back button is declared in SidePanelBase's designer (revision task 3.5): it exists on every panel, shown only with BackTo
        Check($"a record row opens its own panel (inquiry #{first?.Records.Items[0].Id}, {inquiry?.Width} px) with '{back?.Text}' shown",
            inquiry != null && back != null && back.Visible && inquiry.Width == UiTheme.Px(shell, Tokens.WSidePanel));
        back?.PerformClick();
        GraphDetailPanel again = null;
        await WaitFor(() => (again = Open<GraphDetailPanel>(shell)) != null && again.Records != null);
        Check($"Back returns to the same graph detail ({again?.Part.Label}, {again?.Records.Total} records, {again?.Width} px)",
            again != null && again.Part.Key == parts[2].Key && again.Width == width);
        again?.ClosePanel();

        var sale = await Click(shell, dash, parts[1]);
        Invoke(sale, "dgvRecords_CellClick", Find<DataGridView>(sale, "dgvRecords"), new DataGridViewCellEventArgs(0, 0));
        SalePanel salePanel = null;
        await WaitFor(() => (salePanel = Open<SalePanel>(shell)) != null);
        Check($"Graph 1's rows open the sale (OR {sale?.Records.Items[0].Ref})", salePanel != null);
        salePanel?.ClosePanel();

        // ---------- Log retention action from the value-at-risk graph ----------
        Console.WriteLine("\n== Log retention action");
        var band = parts.First(p => p.Graph == 6);
        var detail6 = await Click(shell, dash, band);
        Find<Button>(detail6, "btnLogAction").PerformClick();
        LogActionPanel log = null;
        await WaitFor(() => (log = Open<LogActionPanel>(shell)) != null && log.BasedOnChip != null && Find<ComboBox>(log, "cboAction").Items.Count > 1);
        Check($"Log action opens with Based on = '{log?.BasedOnChip}' (Graph 6, Value at risk)", log?.BasedOnChip == "Value at risk");
        Check($"its Customer list holds the {band.Count} customers behind '{band.Label}': {string.Join("; ", log?.Choices.Take(3).Select(c => c.Display) ?? new string[0])}…",
            log != null && log.Choices.Count == band.Count && Find<ComboBox>(log, "cboCustomer").Visible);
        if (log != null)
        {
            await log.PickAsync(log.Choices[0]);
            var name = log.Choices[0].Display.Split('·')[0].Trim();
            await WaitFor(() => Find<Label>(log, "lblTitle").Text == name);
            Check($"picking one shows them: '{Find<Label>(log, "lblTitle").Text}' · reasons '{Find<Label>(log, "lblReasons").Text}'",
                Find<Label>(log, "lblTitle").Text == name && Find<Label>(log, "lblReasons").Text.Length > 0);
            Invoke(log, "SaveAsync");   // with no action, no reason: field errors only, nothing sent
            await Task.Delay(500);
            Check($"nothing saves without an action and a reason: '{Find<Label>(log, "errAction").Text}' / '{Find<Label>(log, "errWhy").Text}'",
                Find<Label>(log, "errAction").Text.Length > 0 && Find<Label>(log, "errWhy").Text.Length > 0);
            log.ClosePanel();
        }
        var complaints = await Click(shell, dash, parts.First(p => p.Graph == 3));
        Find<Button>(complaints, "btnLogAction").PerformClick();
        LogActionPanel log3 = null;
        await WaitFor(() => (log3 = Open<LogActionPanel>(shell)) != null && log3.BasedOnChip != null);
        Check($"from Graph 3 it opens with Based on = '{log3?.BasedOnChip}' and the {log3?.Choices.Count} customers behind its {parts.First(p => p.Graph == 3).Count} complaints",
            log3?.BasedOnChip == "Complaint types" && log3.Choices.Count > 0);
        log3?.ClosePanel();

        // ---------- Open full list ----------
        Console.WriteLine("\n== Open full list");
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
        var top3 = parts.First(p => p.Graph == 3);
        var d3 = await Click(shell, dash, top3);
        Find<Button>(d3, "btnFullList").PerformClick();
        var list = FindControl<LogCustomerInteractionView>(Content(shell));
        await WaitFor(() => list != null && list.Total > 0 && !list.UseWaitCursor, 90);
        Check($"Graph 3 '{top3.Label}' opens Interactions filtered: {list?.Total} rows = graph {top3.Count}", list != null && list.Total == top3.Count);
        dash = await Dashboard(shell);
        var top2 = GraphParts.All(dash.Data.Graphs, 2).First();
        var d2 = await Click(shell, dash, top2);
        Find<Button>(d2, "btnFullList").PerformClick();
        list = FindControl<LogCustomerInteractionView>(Content(shell));
        await WaitFor(() => list != null && list.Total > 0 && !list.UseWaitCursor, 90);
        Check($"Graph 2 '{top2.Label}' opens Interactions filtered: {list?.Total} rows = graph {top2.Count}", list != null && list.Total == top2.Count);
        dash = await Dashboard(shell);
        var month = GraphParts.All(dash.Data.Graphs, 1).First(p => p.Key.EndsWith(":returning"));
        var d1 = await Click(shell, dash, month);
        Find<Button>(d1, "btnFullList").PerformClick();
        var sales = Content(shell).Controls.OfType<RecordCustomerTransactionView>().FirstOrDefault();
        await WaitFor(() => sales != null && sales.Total > 0 && !sales.UseWaitCursor, 90);
        var chips = string.Join(" | ", sales?.Controls.Find("flpFilters", true).First().Controls.OfType<Control>().Select(c => c.Text).Where(t => !string.IsNullOrEmpty(t)) ?? new string[0]);
        var m1 = dash.Data.Graphs.ReturningVsNew.First(m => month.Key.StartsWith(m.Month));
        Check($"Graph 1 '{GraphParts.MonthName(m1.Month, "MMM yyyy")}' opens Sales on that month: {sales?.Total} sales (graph {m1.Total} receipts; voided ones are listed too) · {chips}",
            sales != null && sales.Total >= m1.Total);
        dash = await Dashboard(shell);
        var b6 = GraphParts.All(dash.Data.Graphs, 6).First();
        var d6 = await Click(shell, dash, b6);
        Find<Button>(d6, "btnFullList").PerformClick();
        var retention = Content(shell).Controls.OfType<ManageRetentionActionsView>().FirstOrDefault();
        await WaitFor(() => retention != null && retention.AtRisk.Total > 0 && !retention.AtRisk.UseWaitCursor, 90);
        var flagged = dash.Data.Graphs.ValueAtRisk.Sum(x => x.Customers);
        Check($"Graph 6 opens Retention · At risk, at risk and lost: {retention?.AtRisk.Total} customers = all bands {flagged}", retention != null && retention.AtRisk.Total == flagged);
    }
}
