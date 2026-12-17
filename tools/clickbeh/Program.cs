using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using Newtonsoft.Json.Linq;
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
using Aperture_CRM.Views.Shared.CustomerManagement.ManageCustomers;
using Aperture_CRM.Views.Shared.ReportsAndAnalytics.ViewBiDashboard;

// DASH-01 check: a real click on each of the six graphs. The click is posted as WM_LBUTTONDOWN and WM_LBUTTONUP to the chart's own
// window (the SKControl that fills the FormsPlot), which is how a mouse click arrives; nothing calls the dashboard's handlers.
// args: <100|150> <out folder>. 100 runs the UI thread DPI-unaware (a 96 DPI window); 150 keeps the display's own scale.
// WinForms raises MouseClick only when the window under the point is the control, so the shell sits on the real screen, topmost,
// for about a minute. Prints "PASS|FAIL  <check>  -- <detail>" and ends with ALL PASSED or "<n> FAILED".
static class Program
{
    [DllImport("user32.dll")] static extern IntPtr SetThreadDpiAwarenessContext(IntPtr ctx);
    [DllImport("user32.dll")] static extern bool PostMessage(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam);
    [DllImport("user32.dll")] static extern IntPtr WindowFromPoint(Point p);

    const int WM_LBUTTONDOWN = 0x0201, WM_LBUTTONUP = 0x0202, MK_LBUTTON = 0x0001;
    const BindingFlags Any = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;
    static readonly string Settings = @"C:\Users\User\Desktop\IT13 Visual Programming\03 Source Code\Aperture CRM\Aperture.api\appsettings.Development.json";
    static readonly StringBuilder Log = new StringBuilder();
    static MainShellForm _shell;
    static string _out, _scale;
    static int _fails, _passes;

    static void Say(string line) { Console.WriteLine(line); Log.AppendLine(line); }

    static void Check(string name, bool ok, string detail)
    {
        if (ok) _passes++; else _fails++;
        Say($"{(ok ? "PASS" : "FAIL")}  {name}  -- {detail}");
    }

    [STAThread]
    static void Main(string[] args)
    {
        _scale = args.Length > 0 ? args[0] : "150";
        _out = args.Length > 1 ? args[1] : Path.Combine(Path.GetTempPath(), "clickbeh");
        if (_scale == "100") SetThreadDpiAwarenessContext((IntPtr)(-1));   // DPI_AWARENESS_CONTEXT_UNAWARE, as r4shot does
        Directory.CreateDirectory(_out);
        Console.OutputEncoding = Encoding.UTF8;
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Environment.CurrentDirectory = AppDomain.CurrentDomain.BaseDirectory;
        UiTheme.LoadFonts();
        var h = new HttpClient { BaseAddress = new Uri("https://localhost:7199/"), Timeout = TimeSpan.FromSeconds(300) };
        h.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        typeof(ApiClient).GetField("Http", Any).SetValue(null, h);
        var seed = JObject.Parse(File.ReadAllText(Settings))["SeedUsers"].First(u => (string)u["Username"] == "manager2");
        Session.Start(ApiClient.PostAsync<LoginResponse>("auth/login", new LoginRequest { Username = "manager2", Password = (string)seed["Password"] }).GetAwaiter().GetResult());
        Say($"clickbeh at {_scale}: manager2 · {Session.CompanyName} · plan {Session.PlanCode} · {DateTime.Now:yyyy-MM-dd HH:mm}");

        _shell = new MainShellForm { StartPosition = FormStartPosition.Manual, Location = new Point(0, 0), WindowState = FormWindowState.Normal, ShowInTaskbar = false, TopMost = true };
        _shell.Shown += async (o, e) =>
        {
            try
            {
                _shell.ClientSize = new Size(_shell.LogicalToDeviceUnits(1120), _shell.LogicalToDeviceUnits(680));
                Say($"window {_shell.ClientSize.Width}x{_shell.ClientSize.Height} at DPI {_shell.DeviceDpi}");
                await Run();
            }
            catch (Exception ex) { _fails++; Say("CRASH " + ex); }
            _shell.Close();
        };
        Application.Run(_shell);
        Say(_fails == 0 ? "ALL PASSED" : $"{_fails} FAILED");
        File.WriteAllText(Path.Combine(_out, $"clickbeh-{_scale}.txt"), Log.ToString(), Encoding.UTF8);
        Environment.ExitCode = _fails == 0 ? 0 : 1;
    }

    static async Task<bool> WaitFor(Func<bool> done, int seconds)
    {
        var until = DateTime.Now.AddSeconds(seconds);
        while (DateTime.Now < until) { if (done()) return true; await Task.Delay(150); }
        return done();
    }

    static SidePanelBase SidePanel() => _shell.Controls.Find("pnlContent", true).First().Controls.OfType<SidePanelBase>().FirstOrDefault(p => !p.IsDisposed && p.Visible);

    /// <summary>Posts a left click at a client point of the control's own window, then pumps messages until the side panel changes or 3 s pass.</summary>
    static void PostClick(Control target, Point client)
    {
        var before = SidePanel();
        var lParam = (IntPtr)((client.Y << 16) | (client.X & 0xFFFF));   // MAKELPARAM(x, y)
        PostMessage(target.Handle, WM_LBUTTONDOWN, (IntPtr)MK_LBUTTON, lParam);
        PostMessage(target.Handle, WM_LBUTTONUP, IntPtr.Zero, lParam);
        var until = DateTime.Now.AddSeconds(3);
        while (DateTime.Now < until && SidePanel() == before) { Application.DoEvents(); System.Threading.Thread.Sleep(20); }
    }

    static async Task Run()
    {
        await Task.Delay(3000);
        var dash = _shell.Open(Feature.BusinessIntelligence) as ViewBiDashboardView;
        await WaitFor(() => dash?.Data != null, 120);
        if (dash?.Data == null) { Check("the dashboard loads", false, "no data after 120 s"); return; }
        var g = dash.Data.Graphs;
        var top = g.ValuePoints.First();
        var picks = Enumerable.Range(1, 5).Select(n => GraphParts.All(g, n).Where(p => p.Count > 0).OrderByDescending(p => p.Count).First())
            .Concat(new[] { GraphParts.Customers(g).First(p => p.CustomerId == top.CustomerId) }).ToList();

        foreach (var part in picks)
        {
            SidePanel()?.ClosePanel();
            await WaitFor(() => SidePanel() == null, 5);
            var plot = dash.PlotOf(part.Graph);
            dash.ScrollControlIntoView(plot);
            await Task.Delay(400);
            ChartTheme.HideChartTip(plot);
            using (plot.Plot.GetImage(plot.Width, plot.Height)) { }   // lays the chart out at the control's size so PointOf matches it
            var at = dash.PointOf(part);
            var target = plot.Controls[0];
            var screen = target.PointToScreen(at);
            var onTop = await WaitFor(() => WindowFromPoint(screen) == target.Handle, 3);
            var where = $"{target.GetType().Name} {target.Width}x{target.Height} (plot {plot.ClientSize.Width}x{plot.ClientSize.Height}) at ({at.X},{at.Y})";
            if (!onTop) { Check($"Graph {part.Graph} · {part.Label}", false, $"another window covers the point {where}"); continue; }

            PostClick(target, at);
            var opened = SidePanel();
            if (part.CustomerId > 0)
            {
                var customer = opened as CustomerPanel;
                if (customer != null) await WaitFor(() => customer.Controls.Find("lblTitle", true).FirstOrDefault()?.Text == top.Name, 60);
                var title = customer?.Controls.Find("lblTitle", true).FirstOrDefault()?.Text;
                Check($"Graph 6 dot · {top.Name}", customer != null && title == top.Name,
                    opened == null ? $"nothing opened; {where}" : $"{opened.GetType().Name} '{title}'; {where}");
            }
            else
            {
                var detail = opened as GraphDetailPanel;
                Check($"Graph {part.Graph} · {part.Label}", detail != null && detail.Part.Graph == part.Graph && detail.Part.Key == part.Key,
                    opened == null ? $"nothing opened; {where}" : $"{opened.GetType().Name} for graph {detail?.Part.Graph} '{detail?.Part.Label}'; {where}");
            }
        }
        SidePanel()?.ClosePanel();
    }
}
