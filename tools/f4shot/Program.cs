using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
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
using Aperture_CRM.Views.SuperAdmin.PlatformAdministration.ManageTenantsAndSubscriptions;
using Aperture_CRM.Views.SuperAdmin.PlatformAdministration.ViewMasterDashboard;

// Frontend pass F4: the Super Admin's Platform (Overview, its hover card, Tenants & Subscriptions filtered from a tile), a store's
// panel (and a refused date), and Onboard tenant (empty, refused, and the one-time password from a made-up 201) against 7199.
// Args: 100|150 <out folder>. "100" makes the thread DPI-unaware before anything loads, so the window renders at 96 DPI.
// Also writes white.txt: the share of pure #FFFFFF pixels in each shot (D3: no pure-white surface).
static class Program
{
    [DllImport("user32.dll")] static extern bool PrintWindow(IntPtr hwnd, IntPtr hdc, uint flags);
    [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr hwnd, out RECT r);
    [DllImport("dwmapi.dll")] static extern int DwmGetWindowAttribute(IntPtr hwnd, int attr, out RECT r, int size);
    [DllImport("user32.dll")] static extern IntPtr SetThreadDpiAwarenessContext(IntPtr ctx);
    [StructLayout(LayoutKind.Sequential)] struct RECT { public int Left, Top, Right, Bottom; }

    const BindingFlags Any = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;
    static string _out, _mode;
    static readonly StringBuilder Log = new StringBuilder();

    [STAThread]
    static void Main(string[] args)
    {
        _mode = args.Length > 0 ? args[0] : "100";
        _out = args.Length > 1 ? args[1] : Path.Combine(Path.GetTempPath(), "f4shot");
        if (_mode == "100") SetThreadDpiAwarenessContext((IntPtr)(-1));
        Directory.CreateDirectory(_out);
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
        Application.ThreadException += (o, e) => { Log.AppendLine("UI EXCEPTION " + e.Exception); Flush(); };
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Environment.CurrentDirectory = AppDomain.CurrentDomain.BaseDirectory;
        UiTheme.LoadFonts();
        var h = new HttpClient { BaseAddress = new Uri("https://localhost:7199/"), Timeout = TimeSpan.FromSeconds(180) };
        h.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        typeof(ApiClient).GetField("Http", Any).SetValue(null, h);
        var host = new Form { ShowInTaskbar = false, Opacity = 0, StartPosition = FormStartPosition.Manual, Location = new Point(-32000, -32000), Size = new Size(10, 10) };
        host.Shown += async (o, e) =>
        {
            try { await RunAsync(); }
            catch (Exception ex) { Log.AppendLine("CRASH " + ex); }
            Flush();
            host.Close();
        };
        Application.Run(host);
    }

    static void Flush() { File.AppendAllText(Path.Combine(_out, "log.txt"), Log.ToString()); Log.Clear(); }

    static string Pass(string user) => (string)((JArray)JObject.Parse(File.ReadAllText(@"C:\Users\User\Desktop\IT13 Visual Programming\03 Source Code\Aperture CRM\Aperture.api\appsettings.Development.json"))["SeedUsers"])
        .First(u => (string)u["Username"] == user)["Password"];

    static MainShellForm NewShell()
    {
        var shell = new MainShellForm { WindowState = FormWindowState.Normal, StartPosition = FormStartPosition.Manual, Location = new Point(0, 0) };
        shell.Show();
        shell.ClientSize = new Size(shell.LogicalToDeviceUnits(1120), shell.LogicalToDeviceUnits(680));
        return shell;
    }

    static async Task SignIn(string user)
    {
        Session.Start(await ApiClient.PostAsync<LoginResponse>("auth/login", new LoginRequest { Username = user, Password = Pass(user) }));
        Log.AppendLine($"{user} · {Session.CompanyName} · {Session.PlanCode} · {Session.Role} · mode {_mode} · {DateTime.Now:yyyy-MM-dd HH:mm}");
    }

    static async Task Screen(MainShellForm shell, Feature f, string name, int wait = 4000)
    {
        if (shell.Open(f) == null) { Log.AppendLine($"{name}: not open for this role"); return; }
        await Task.Delay(wait);
        Quiet(shell);
        Snap(shell, name);
    }

    static async Task Panel(MainShellForm shell, Aperture_CRM.Views.Shared.Base.SidePanelBase panel, string name)
    {
        shell.OpenPanel(panel);
        await Task.Delay(3500);
        Snap(shell, name);
        panel.ClosePanel();
        await Task.Delay(800);
    }

    /// <summary>The real mouse can sit over the window: no hover card in a plain shot.</summary>
    static void Quiet(Control shell)
    {
        foreach (var plot in All<ScottPlot.WinForms.FormsPlot>(shell)) plot.Enabled = false;
        ChartTheme.HideChartTip(shell);
        Application.DoEvents();
    }

    static T Find<T>(Control root, string name) where T : Control => root.Controls.Find(name, true).OfType<T>().FirstOrDefault();

    static async Task RunAsync()
    {
        await SignIn("superadmin");
        var shell = NewShell();
        await Task.Delay(3000);
        var screen = (PlatformView)shell.Open(Feature.Platform);
        await Task.Delay(6000);
        Quiet(shell);
        Snap(shell, "overview");

        // the hover card over the newest month (the chart on, the card placed as the mouse would)
        var plot = Find<ScottPlot.WinForms.FormsPlot>(screen.Overview, "plotRevenue");
        plot.Enabled = true;
        var bars = plot.Plot.GetPlottables().OfType<ScottPlot.Plottables.BarPlot>().SelectMany(x => x.Bars).ToList();
        if (bars.Count > 0)
        {
            var last = bars.Last();
            var px = plot.Plot.GetPixel(new ScottPlot.Coordinates(last.Position, last.Value * 0.6));
            var k = plot.Width / plot.Plot.RenderManager.LastRender.FigureRect.Width;
            var mouse = new Point((int)(px.X * k), (int)(px.Y * k));
            screen.Overview.GetType().GetMethod("plotRevenue_MouseMove", Any).Invoke(screen.Overview, new object[] { plot, new MouseEventArgs(MouseButtons.None, 0, mouse.X, mouse.Y, 0) });
            await Task.Delay(800);
            Snap(shell, "overview-hover");
            screen.Overview.GetType().GetMethod("plotRevenue_MouseLeave", Any).Invoke(screen.Overview, new object[] { plot, EventArgs.Empty });
        }
        Quiet(shell);

        screen.ShowTenants(null, null);
        await Task.Delay(4000);
        Snap(shell, "tenants");
        screen.ShowTenants("PREMIUM", null);
        await Task.Delay(4000);
        Snap(shell, "tenants-premium");
        screen.ShowTenants(null, null);
        await Task.Delay(3000);

        var tenants = (await ApiClient.GetAsync<Paged<TenantSummary>>("master/tenants?page=1&size=20")).Items;
        var c = tenants.First(t => t.CompanyCode == "COMP003");
        var panel = new TenantPanel(c.CompanyId);
        shell.OpenPanel(panel);
        await Task.Delay(4500);
        Snap(shell, "tenant-panel");
        Find<DateTimePicker>(panel, "dtpSubscriptionEnd").Value = c.SubscriptionStart.Date.AddDays(-1);
        Find<Button>(panel, "btnSave").PerformClick();
        await Task.Delay(1500);
        Snap(shell, "tenant-panel-error");
        panel.ClosePanel();
        await Task.Delay(800);

        var onboard = new OnboardPanel();
        shell.OpenPanel(onboard);
        await Task.Delay(3500);
        Snap(shell, "onboard");
        Find<Button>(onboard, "btnSave").PerformClick();
        await Task.Delay(1500);
        Snap(shell, "onboard-errors");
        Find<TextBox>(onboard, "txtCompanyCode").Text = "COMP003";
        Find<TextBox>(onboard, "txtCompanyName").Text = "Sample Store";
        Find<TextBox>(onboard, "txtAdminFullName").Text = "Sample Owner";
        Find<TextBox>(onboard, "txtAdminUsername").Text = "sample.owner";
        Find<TextBox>(onboard, "txtServerName").Text = "sample.invalid";
        Find<TextBox>(onboard, "txtDatabaseName").Text = "sample";
        Find<TextBox>(onboard, "txtSqlUserId").Text = "sample";
        Find<TextBox>(onboard, "txtSqlPassword").Text = "not-a-real-login";
        Find<Button>(onboard, "btnSave").PerformClick();   // 409 before any database is touched
        await Task.Delay(5000);
        Snap(shell, "onboard-taken-code");
        var fake = new TenantOnboarded
        {
            Tenant = new TenantDetail { Tenant = new TenantSummary { CompanyName = "Sample Store", CompanyCode = "COMP004", PlanName = "Basic" } },
            AdminUsername = "sample.owner", AdminFullName = "Sample Owner", TemporaryPassword = "Sample-Only-7Q4"
        };
        onboard.GetType().GetMethod("ShowCreated", Any).Invoke(onboard, new object[] { fake });
        typeof(Aperture_CRM.Views.Shared.Base.SidePanelBase).GetMethod("ShowSaved", Any).Invoke(onboard, null);   // as after a real 201
        await Task.Delay(1000);
        Snap(shell, "onboard-password");
        onboard.ClosePanel();
        await Task.Delay(800);
        shell.Close();
        Session.End();
    }

    static Bitmap Grab(IntPtr h)
    {
        GetWindowRect(h, out var win);
        var full = new Bitmap(Math.Max(1, win.Right - win.Left), Math.Max(1, win.Bottom - win.Top), PixelFormat.Format32bppArgb);
        using (var g = Graphics.FromImage(full)) { var hdc = g.GetHdc(); PrintWindow(h, hdc, 2); g.ReleaseHdc(hdc); }
        if (DwmGetWindowAttribute(h, 9, out var vis, Marshal.SizeOf(typeof(RECT))) != 0) return full;
        var scale = _mode == "100" ? 96.0 / 144.0 : 1.0;
        var crop = new Rectangle((int)Math.Round(vis.Left * scale) - win.Left, (int)Math.Round(vis.Top * scale) - win.Top,
            (int)Math.Round((vis.Right - vis.Left) * scale), (int)Math.Round((vis.Bottom - vis.Top) * scale));
        crop.Intersect(new Rectangle(0, 0, full.Width, full.Height));
        if (crop.Width < 10 || crop.Height < 10) return full;
        var cut = full.Clone(crop, full.PixelFormat);
        full.Dispose();
        return cut;
    }

    static void Snap(Form f, string name)
    {
        f.Refresh();
        Application.DoEvents();
        using (var shot = Grab(f.Handle))
        {
            var file = $"f4-{name}-{_mode}.png";
            shot.Save(Path.Combine(_out, file), ImageFormat.Png);
            long white = 0, all = (long)shot.Width * shot.Height;
            var data = shot.LockBits(new Rectangle(0, 0, shot.Width, shot.Height), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
            var px = new int[shot.Width * shot.Height];
            Marshal.Copy(data.Scan0, px, 0, px.Length);
            shot.UnlockBits(data);
            foreach (var p in px) if ((p & 0xFFFFFF) == 0xFFFFFF) white++;
            Log.AppendLine($"{file}: {shot.Width}x{shot.Height} · pure white {100.0 * white / all:0.00}%");
        }
        Flush();
    }

    static IEnumerable<T> All<T>(Control root) where T : Control
    {
        foreach (Control c in root.Controls)
        {
            if (c is T t) yield return t;
            foreach (var d in All<T>(c)) yield return d;
        }
    }
}
