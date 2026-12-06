using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using Aperture_CRM.Core;
using Aperture_CRM.Core.Api;
using Aperture_CRM.Core.Ui;
using Aperture_CRM.Forms;
using Aperture_CRM.Forms.Base;
using Aperture_CRM.Forms.Views;
using Newtonsoft.Json.Linq;
using ScottPlot.WinForms;

// Audit probe (read-only). Modes:
//   timing <out> : sign in as manager2 (tenant B), open the shell, wait for Home; then the Dashboard; then Customers, Home and Dashboard again.
//                  Every HTTP request the client sends is logged with its start and end, so network wait and UI time can be split.
//   clicks <out> : on the Dashboard, click every KPI tile and, in every chart card, the card, its texts, the plot away from the marks
//                  and exactly on a mark; then hover. Logs what each click opened. Nothing is saved; panels are closed again.
// Passwords are read from appsettings.Development.json and never printed.
static class Program
{
    const BindingFlags Any = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;
    const string Api = "https://localhost:7199/";
    static readonly Stopwatch Clock = Stopwatch.StartNew();
    static readonly StringBuilder Log = new StringBuilder();
    static string _out, _mode;

    [DllImport("user32.dll")] static extern IntPtr SendMessage(IntPtr h, int msg, IntPtr w, IntPtr l);
    const int WM_MOUSEMOVE = 0x0200, WM_LBUTTONDOWN = 0x0201, WM_LBUTTONUP = 0x0202;

    [STAThread]
    static void Main(string[] args)
    {
        _mode = args[0]; _out = args[1];
        Directory.CreateDirectory(_out);
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
        Application.ThreadException += (o, e) => { Note("UI EXCEPTION " + e.Exception); Flush(); };
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Environment.CurrentDirectory = AppDomain.CurrentDomain.BaseDirectory;
        var sw = Stopwatch.StartNew();
        UiKit.LoadFonts();
        Note($"phase  UiKit.LoadFonts: {sw.ElapsedMilliseconds} ms");
        var h = new HttpClient(new TimingHandler { InnerHandler = new HttpClientHandler() }) { BaseAddress = new Uri(Api), Timeout = TimeSpan.FromSeconds(180) };
        h.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        typeof(ApiClient).GetField("Http", Any).SetValue(null, h);
        var host = new Form { ShowInTaskbar = false, Opacity = 0, StartPosition = FormStartPosition.Manual, Location = new Point(-32000, -32000), Size = new Size(10, 10) };
        host.Shown += async (o, e) =>
        {
            try { if (_mode == "timing") await Timing(); else if (_mode == "wiring") await Wiring(); else await Clicks(); }
            catch (Exception ex) { Note("CRASH " + ex); }
            Flush();
            host.Close();
        };
        Application.Run(host);
    }

    // ---------------- request log ----------------
    sealed class Req { public double Start, End; public string Method, Path, Error; public int Status; public long Bytes; }
    static readonly List<Req> Requests = new List<Req>();

    sealed class TimingHandler : DelegatingHandler
    {
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage r, CancellationToken ct)
        {
            var req = new Req { Start = Clock.Elapsed.TotalMilliseconds, End = -1, Method = r.Method.Method, Path = r.RequestUri.PathAndQuery };
            lock (Requests) Requests.Add(req);
            try
            {
                var resp = await base.SendAsync(r, ct).ConfigureAwait(false);
                await resp.Content.LoadIntoBufferAsync().ConfigureAwait(false);
                req.Status = (int)resp.StatusCode;
                req.Bytes = resp.Content.Headers.ContentLength ?? -1;
                return resp;
            }
            catch (Exception ex) { req.Error = ex.GetType().Name; throw; }
            finally { req.End = Clock.Elapsed.TotalMilliseconds; }
        }
    }

    static void Note(string s) => Log.AppendLine($"{Clock.Elapsed.TotalMilliseconds,9:0} | {s}");
    static void Flush() { File.AppendAllText(Path.Combine(_out, "log.txt"), Log.ToString()); Log.Clear(); }

    static string Pass(string user) => (string)((JArray)JObject.Parse(File.ReadAllText(@"C:\Users\User\Desktop\IT13 Visual Programming\03 Source Code\Aperture CRM\Aperture.api\appsettings.Development.json"))["SeedUsers"])
        .First(u => (string)u["Username"] == user)["Password"];

    static void Pump(int ms) { var until = DateTime.Now.AddMilliseconds(ms); while (DateTime.Now < until) { Application.DoEvents(); Thread.Sleep(15); } }

    static async Task<bool> WaitFor(Func<bool> done, int seconds = 90)
    {
        var until = DateTime.Now.AddSeconds(seconds);
        while (DateTime.Now < until) { if (done()) return true; await Task.Delay(25); }
        return false;
    }

    static double Now => Clock.Elapsed.TotalMilliseconds;

    static void DumpRequests(double from, double to, string title, double origin)
    {
        List<Req> list;
        lock (Requests) list = Requests.Where(r => r.Start >= from && r.Start < to).OrderBy(r => r.Start).ToList();
        Note($"---- {title}: {list.Count} requests (times relative to {origin:0}) ----");
        foreach (var r in list.Where(x => x.End < 0)) Note($"   req  {r.Start - origin,8:0} -> (still running) {r.Method} {r.Path}");
        list = list.Where(x => x.End >= 0).ToList();
        foreach (var r in list)
            Note($"   req  {r.Start - origin,8:0} -> {r.End - origin,8:0}  ({r.End - r.Start,6:0} ms)  {r.Status} {r.Method} {r.Path}  {(r.Bytes >= 0 ? r.Bytes + " B" : "")} {r.Error}");
        if (list.Count > 0)
        {
            // the time at least one request was in flight (the network-bound part of the span)
            var busy = 0.0; double curS = -1, curE = -1;
            foreach (var r in list.OrderBy(x => x.Start))
            {
                if (r.Start > curE) { if (curE > curS) busy += curE - curS; curS = r.Start; curE = r.End; }
                else curE = Math.Max(curE, r.End);
            }
            if (curE > curS) busy += curE - curS;
            Note($"   sum of request durations {list.Sum(r => r.End - r.Start):0} ms; wall time with a request in flight {busy:0} ms; first start {list.First().Start - origin:0}, last end {list.Max(r => r.End) - origin:0}");
        }
    }

    static IEnumerable<T> All<T>(Control root) where T : Control
    {
        foreach (Control c in root.Controls)
        {
            if (c is T t) yield return t;
            foreach (var d in All<T>(c)) yield return d;
        }
    }
    static T Find<T>(Control root, string name) where T : Control => All<T>(root).FirstOrDefault(c => c.Name == name);

    static int RenderCount(FormsPlot p)
    {
        var rm = p.Plot.RenderManager;
        var prop = rm.GetType().GetProperty("RenderCount", Any);
        return prop == null ? -1 : Convert.ToInt32(prop.GetValue(rm));
    }
    static double LastRenderMs(FormsPlot p)
    {
        object last = p.Plot.RenderManager.LastRender;
        var prop = last.GetType().GetProperty("Elapsed", Any);
        if (prop != null) return ((TimeSpan)prop.GetValue(last)).TotalMilliseconds;
        var field = last.GetType().GetField("Elapsed", Any);
        return field == null ? -2 : ((TimeSpan)field.GetValue(last)).TotalMilliseconds;
    }

    static async Task<MainShellForm> SignIn(string user)
    {
        var t0 = Now;
        var login = await ApiClient.PostAsync<LoginResponse>("auth/login", new LoginRequest { Username = user, Password = Pass(user) });
        Note($"phase  sign in (POST auth/login): {Now - t0:0} ms · {login.CompanyName} · {login.PlanCode} · {login.Role}");
        Session.Start(login);
        var t1 = Now;
        var shell = new MainShellForm { WindowState = FormWindowState.Normal, StartPosition = FormStartPosition.Manual, Location = new Point(0, 0) };
        Note($"phase  new MainShellForm (InitializeComponent): {Now - t1:0} ms");
        var t2 = Now;
        shell.Show();
        Note($"phase  shell.Show() (OnLoad: nav, UiKit.Apply, Open(Home), offline start): {Now - t2:0} ms");
        shell.ClientSize = new Size(shell.LogicalToDeviceUnits(1120), shell.LogicalToDeviceUnits(680));
        return shell;
    }

    // ---------------- timing ----------------
    static async Task Timing()
    {
        Note($"timing run · manager2 · DPI {Screen.PrimaryScreen.Bounds.Width}x{Screen.PrimaryScreen.Bounds.Height} · {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
        var click = Now;   // "Sign in" clicked
        var shell = await SignIn("manager2");
        shell.Enabled = false;   // the window is on screen: no real click or hover can change what is measured
        var content = Find<Panel>(shell, "pnlContent");
        var home = content.Controls.OfType<HomeView>().First();
        var needs = Find<DataGridView>(home, "dgvNeeds");
        var big = Find<Panel>(home, "pnlBigNums");
        await WaitFor(() => !home.UseWaitCursor && needs.DataSource != null, 120);
        var homeReady = Now;
        Pump(200);
        Note($"phase  SIGN IN CLICK -> HOME SHOWING DATA: {homeReady - click:0} ms");
        // let the offline cache refresh (started with the shell) finish, so its requests are in the log
        await WaitFor(() => Aperture_CRM.Core.Offline.Offline.CacheRefreshedAt > DateTime.MinValue, 120);
        var cacheDone = Now;
        Note($"phase  offline cache refreshed at +{cacheDone - click:0} ms after the sign-in click");
        Pump(1500);
        DumpRequests(click, Now, "sign in + shell + Home + offline cache", click);

        // UiKit.Apply cost on a loaded view (one extra pass, as Open() and ViewBase.OnLoad each run one)
        var sw = Stopwatch.StartNew(); UiKit.Apply(home); sw.Stop();
        Note($"phase  one UiKit.Apply(HomeView) pass: {sw.ElapsedMilliseconds} ms");

        // ---------------- Dashboard ----------------
        Pump(800);
        if (content.Controls.OfType<DashboardView>().Any()) Note("WARNING the Dashboard was already open before the probe opened it (an outside click?)");
        var d0 = Now;
        var dash = (DashboardView)shell.Open(Feature.BusinessIntelligence);
        var opened = Now;
        Note($"phase  shell.Open(Dashboard) synchronous part (ctor, InitializeComponent, 2x UiKit.Apply, layout): {opened - d0:0} ms");
        var plots = Enumerable.Range(1, 6).Select(i => dash.PlotOf(i)).ToArray();
        await WaitFor(() => dash.Data != null, 180);
        var dataAt = Now;
        var before = plots.Select(RenderCount).ToArray();
        var view = dash.ClientRectangle;
        var onScreen = Enumerable.Range(0, 6).Where(i => view.IntersectsWith(dash.RectangleToClient(plots[i].RectangleToScreen(plots[i].ClientRectangle)))).ToArray();
        await WaitFor(() => onScreen.All(i => RenderCount(plots[i]) > before[i]) && !dash.UseWaitCursor, 60);
        var drawn = Now;
        Note($"phase  DASHBOARD OPENED -> CHARTS IN VIEW DRAWN (graphs {string.Join(",", onScreen.Select(i => i + 1))}): {drawn - d0:0} ms (summary arrived at +{dataAt - d0:0} ms; tiles, notes, DrawGraphs and the first paints took {drawn - dataAt:0} ms after it)");
        var rest = Enumerable.Range(0, 6).Except(onScreen).ToArray();
        var s0 = Now;
        dash.AutoScrollPosition = new Point(0, dash.DisplayRectangle.Height);
        await WaitFor(() => rest.All(i => RenderCount(plots[i]) > before[i]), 30);
        Note($"phase  scrolled down: graphs {string.Join(",", rest.Select(i => i + 1))} drawn {Now - s0:0} ms after the scroll");
        dash.AutoScrollPosition = new Point(0, 0);
        Pump(300);
        for (var i = 0; i < 6; i++) Note($"   plot {i + 1}: last ScottPlot render {LastRenderMs(plots[i]):0.0} ms; renders so far {RenderCount(plots[i])}");
        DumpRequests(d0, Now, "Dashboard", d0);
        sw.Restart(); UiKit.Apply(dash); sw.Stop();
        Note($"phase  one UiKit.Apply(DashboardView) pass: {sw.ElapsedMilliseconds} ms");
        // a full redraw of the six graphs from the data already in memory (no network)
        sw.Restart();
        dash.GetType().GetMethod("DrawGraphs", Any).Invoke(dash, new object[] { dash.Data });
        var mid = sw.ElapsedMilliseconds;
        foreach (var p in plots) p.Refresh();
        Pump(400);
        Note($"phase  DrawGraphs from memory: {mid} ms to build the six plots; renders after: " + string.Join(", ", plots.Select(p => LastRenderMs(p).ToString("0.0"))));

        // ---------------- navigation: what each screen fetches again ----------------
        foreach (var f in new[] { Feature.Customers, Feature.Transactions, Feature.Home, Feature.BusinessIntelligence, Feature.Customers })
        {
            Pump(1500);
            var n0 = Now;
            var v = shell.Open(f);
            await WaitFor(() => !v.UseWaitCursor, 120);
            Pump(1200);
            Note($"phase  Open({f}) until idle: {Now - n0 - 1200:0} ms");
            DumpRequests(n0, Now, "Open " + f, n0);
        }
        Pump(6000);
        DumpRequests(0, Now, "ALL REQUESTS OF THE RUN", click);
        Flush();
        shell.Close();
    }

    // ---------------- clicks ----------------
    static Control Deepest(Control c, ref Point p)
    {
        while (true)
        {
            var child = c.GetChildAtPoint(p, GetChildAtPointSkip.Invisible);
            if (child == null) return c;
            p = new Point(p.X - child.Left, p.Y - child.Top);
            c = child;
        }
    }

    static string Click(MainShellForm shell, Control target, Point at, string what)
    {
        var content = Find<Panel>(shell, "pnlContent");
        foreach (var open in content.Controls.OfType<SidePanelBase>().ToList()) open.ClosePanel();
        Pump(400);
        var crumb = Find<Label>(shell, "lblCrumb").Text;
        var p = at;
        var hit = Deepest(target, ref p);
        IntPtr lp = (IntPtr)((p.Y << 16) | (p.X & 0xFFFF));
        SendMessage(hit.Handle, WM_MOUSEMOVE, IntPtr.Zero, lp);
        SendMessage(hit.Handle, WM_LBUTTONDOWN, (IntPtr)1, lp);
        SendMessage(hit.Handle, WM_LBUTTONUP, IntPtr.Zero, lp);
        Pump(900);
        var panel = content.Controls.OfType<SidePanelBase>().FirstOrDefault(x => !x.IsDisposed && x.Visible);
        var crumb2 = Find<Label>(shell, "lblCrumb").Text;
        string result;
        if (panel != null)
        {
            var title = Find<Label>(panel, "lblTitle")?.Text;
            var sub = Find<Label>(panel, "lblSubtitle")?.Text;
            result = $"OPENED {panel.GetType().Name}: {title} | {sub}";
            panel.ClosePanel();
            Pump(400);
        }
        else if (crumb2 != crumb) result = $"NAVIGATED to {crumb2}";
        else result = "nothing happened";
        Note($"click  {what} -> received by {hit.GetType().Name} '{hit.Name}' (cursor {hit.Cursor}) at {p.X},{p.Y}: {result}");
        return result;
    }

    static async Task Clicks()
    {
        Note($"clicks run · manager2 · {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
        var shell = await SignIn("manager2");
        Pump(4000);
        var dash = (DashboardView)shell.Open(Feature.BusinessIntelligence);
        await WaitFor(() => dash.Data != null, 180);
        var plots = Enumerable.Range(1, 6).Select(i => dash.PlotOf(i)).ToArray();
        await WaitFor(() => plots.All(p => p.Plot.RenderManager.LastRender.FigureRect.Width > 0), 60);
        Pump(1500);
        UiKit.HideChartTip(shell);

        // ---- KPI tiles ----
        for (var i = 1; i <= 7; i++)
        {
            var value = Find<Label>(dash, $"lblKpi{i}Value");
            var tile = value.Parent;
            dash.ScrollControlIntoView(tile); Pump(200);
            var caption = All<Label>(tile).FirstOrDefault(l => l != value && !l.Name.EndsWith("Change"));
            var change = Find<Label>(dash, $"lblKpi{i}Change");
            var area = tile.ClientSize.Width * tile.ClientSize.Height;
            var covered = 0;
            for (var x = 0; x < tile.ClientSize.Width; x += 2)
                for (var y = 0; y < tile.ClientSize.Height; y += 2)
                    if (tile.GetChildAtPoint(new Point(x, y), GetChildAtPointSkip.Invisible) != null) covered += 4;
            Note($"kpi {i}: '{caption?.Text}' = {value.Text} ({change?.Text}); tile '{tile.Name}' {tile.Width}x{tile.Height}, labels cover {100.0 * covered / Math.Max(1, area):0}% of it; tile cursor {tile.Cursor}; tooltip is attached to the tile panel only");
            Click(shell, tile, new Point(tile.Width / 2, value.Top + value.Height / 2), $"KPI {i} value label");
            if (caption != null) Click(shell, tile, new Point(caption.Left + caption.Width / 2, caption.Top + caption.Height / 2), $"KPI {i} caption");
            Click(shell, tile, new Point(3, 3), $"KPI {i} tile corner (padding)");
        }

        // ---- chart cards ----
        for (var g = 1; g <= 6; g++)
        {
            var p = dash.PlotOf(g);
            var card = Find<Panel>(dash, $"pnlChart{g}");
            dash.ScrollControlIntoView(card); Pump(300);
            UiKit.HideChartTip(shell);
            var title = Find<Label>(card, $"lblChart{g}Title");
            var desc = Find<Label>(card, $"lblChart{g}Desc");
            var insight = Find<Label>(card, $"lblChart{g}Insight");
            Note($"card {g}: '{title.Text}' · card cursor {card.Cursor} · plot cursor {p.Cursor} · plot {p.Width}x{p.Height} in card {card.Width}x{card.Height} ({100.0 * p.Width * p.Height / (card.Width * card.Height):0}% of the card)");
            Click(shell, card, new Point(card.Width - 6, 6), $"card {g} corner");
            Click(shell, card, CentreIn(card, title), $"card {g} title");
            Click(shell, card, CentreIn(card, desc), $"card {g} description");
            Click(shell, card, CentreIn(card, insight), $"card {g} insight line");
            // the plot, away from every mark: the free point nearest the plot's centre
            var free = Point.Empty; var best = double.MaxValue; var parts = 0; var gridN = 0;
            for (var x = 6; x < p.Width - 6; x += Math.Max(4, p.Width / 40))
                for (var y = 6; y < p.Height - 6; y += Math.Max(4, p.Height / 30))
                {
                    gridN++;
                    if (dash.PartAt(g, new Point(x, y)) != null) { parts++; continue; }
                    var d = Math.Pow(x - p.Width / 2.0, 2) + Math.Pow(y - p.Height / 2.0, 2);
                    if (d < best) { best = d; free = new Point(x, y); }
                }
            Note($"card {g}: {parts} of {gridN} grid points on the plot hit a mark ({100.0 * parts / Math.Max(1, gridN):0}% of the plot area is clickable)");
            Click(shell, p, free, $"card {g} plot away from marks");
            var all = GraphParts.All(dash.Data.Graphs, g).ToList();
            var mark = all.FirstOrDefault(x => x.CustomerId == 0) ?? all.First();
            Click(shell, p, dash.PointOf(mark), $"card {g} exactly on a mark ({mark.Label})");
            if (g == 6)
            {
                var dot = all.FirstOrDefault(x => x.CustomerId > 0);
                if (dot != null) Click(shell, p, dash.PointOf(dot), $"card 6 on a dot ({dot.Label})");
            }
            // hover: the plots' input off while the handler runs (the real mouse can move the card)
            foreach (var q in plots) q.Enabled = false;
            var at = dash.PointOf(mark);
            dash.GetType().GetMethod("plot_MouseMove", Any).Invoke(dash, new object[] { p, new MouseEventArgs(MouseButtons.None, 0, at.X, at.Y, 0) });
            Pump(300);
            Note($"hover  card {g} on the mark: cursor {p.Cursor}; card: {string.Join(" | ", UiKit.ChartTipText(p) ?? new[] { "(no card)" })}");
            dash.GetType().GetMethod("plot_MouseMove", Any).Invoke(dash, new object[] { p, new MouseEventArgs(MouseButtons.None, 0, free.X, free.Y, 0) });
            Pump(200);
            Note($"hover  card {g} away from marks: cursor {p.Cursor}; card: {string.Join(" | ", UiKit.ChartTipText(p) ?? new[] { "(no card)" })}");
            UiKit.HideChartTip(p);
            foreach (var q in plots) q.Enabled = true;
            Flush();
        }
        shell.Close();
    }

    // ---------------- wiring: which control a real click reaches, and who listens there ----------------
    static string Handlers(Control c, string evt)
    {
        var key = typeof(Control).GetField("Event" + evt, BindingFlags.NonPublic | BindingFlags.Static)?.GetValue(null);
        if (key == null) return "?";
        var list = (System.ComponentModel.EventHandlerList)typeof(System.ComponentModel.Component).GetProperty("Events", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(c);
        var d = list[key];
        return d == null ? "none" : string.Join(", ", d.GetInvocationList().Select(x => x.Method.DeclaringType?.Name + "." + x.Method.Name));
    }

    static string OpenedAfter(MainShellForm shell, Action act)
    {
        var content = Find<Panel>(shell, "pnlContent");
        foreach (var open in content.Controls.OfType<SidePanelBase>().ToList()) open.ClosePanel();
        Pump(300);
        act();
        Pump(900);
        var panel = content.Controls.OfType<SidePanelBase>().FirstOrDefault(x => !x.IsDisposed && x.Visible);
        if (panel == null) return "nothing happened";
        var r = $"OPENED {panel.GetType().Name}: {Find<Label>(panel, "lblTitle")?.Text}";
        panel.ClosePanel(); Pump(300);
        return r;
    }

    static async Task Wiring()
    {
        Note($"wiring run · manager2 · {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
        var shell = await SignIn("manager2");
        Pump(4000);
        var dash = (DashboardView)shell.Open(Feature.BusinessIntelligence);
        await WaitFor(() => dash.Data != null, 180);
        Pump(1500);
        var onMouseClick = typeof(Control).GetMethod("OnMouseClick", BindingFlags.NonPublic | BindingFlags.Instance);
        string[] evts = { "MouseClick", "Click", "MouseDown", "MouseUp", "MouseMove", "MouseEnter", "MouseLeave" };
        for (var i = 1; i <= 7; i++)
        {
            var tile = Find<Label>(dash, $"lblKpi{i}Value").Parent;
            var kids = string.Join("; ", tile.Controls.Cast<Control>().Select(c => $"{c.Name}: Click {Handlers(c, "Click")}, MouseClick {Handlers(c, "MouseClick")}"));
            Note($"kpi {i} tile {tile.Name}: Click {Handlers(tile, "Click")}, MouseClick {Handlers(tile, "MouseClick")}, cursor {tile.Cursor} | children: {kids}");
        }
        for (var g = 1; g <= 6; g++)
        {
            var p = dash.PlotOf(g);
            var inner = p.Controls.Cast<Control>().FirstOrDefault();
            Note($"plot {g}: the FormsPlot holds {string.Join(", ", p.Controls.Cast<Control>().Select(c => $"{c.GetType().FullName} (Dock {c.Dock}, {c.Width}x{c.Height} of {p.Width}x{p.Height})"))}");
            foreach (var ev in evts) Note($"   {ev,-10} listeners on FormsPlot: {Handlers(p, ev)}  |  on {inner?.GetType().Name}: {(inner == null ? "-" : Handlers(inner, ev))}");
            var all = GraphParts.All(dash.Data.Graphs, g).ToList();
            var mark = all.FirstOrDefault(x => x.CustomerId == 0) ?? all.First();
            var at = dash.PointOf(mark);
            var e = new MouseEventArgs(MouseButtons.Left, 1, at.X, at.Y, 0);
            if (inner != null) Note($"   MouseClick raised on {inner.GetType().Name} (where a real click lands) at '{mark.Label}' ({at.X},{at.Y}): {OpenedAfter(shell, () => onMouseClick.Invoke(inner, new object[] { e }))}");
            Note($"   MouseClick raised on FormsPlot (what the view listens to) at '{mark.Label}' ({at.X},{at.Y}): {OpenedAfter(shell, () => onMouseClick.Invoke(p, new object[] { e }))}");
            Flush();
        }
        shell.Close();
    }

    static Point CentreIn(Control card, Control child)
    {
        var s = child.Parent == card ? child.Location : card.PointToClient(child.Parent.PointToScreen(child.Location));
        return new Point(s.X + child.Width / 2, s.Y + Math.Min(child.Height / 2, 10));
    }
}
