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
using Aperture_CRM.Views.Shared.Components;
using Aperture_CRM.Models.AdminClient.StoreAdministration;
using Aperture_CRM.Models.Manager.ReportsAndAnalytics;
using Aperture_CRM.Models.Shared.Auth;
using Aperture_CRM.Models.Shared.Common;
using Aperture_CRM.Models.Shared.MessageStaff;
using Aperture_CRM.Models.Shared.ReportsAndAnalytics;
using Aperture_CRM.Models.SuperAdmin.PlatformAdministration;
using Aperture_CRM.Views.AdminClient.StoreAdministration.ConfigureStoreSettings;
using Aperture_CRM.Views.Manager.ReportsAndAnalytics.ManageRetentionActions;
using Aperture_CRM.Views.Shared.CustomerManagement.ManageCustomers;
using Aperture_CRM.Views.Shared.ReportsAndAnalytics.GeneratePdfReport;
using Aperture_CRM.Views.Shared.ReportsAndAnalytics.ViewBiDashboard;

// Phase 15 screenshots (Lab 2). args: mode (100 = a 96 DPI window, 150 = the display's own scale), output folder, user.
// Read only: nothing is saved (the Log action panel is captured with its justification error, then closed).
static class Program
{
    [DllImport("user32.dll")] static extern bool PrintWindow(IntPtr hwnd, IntPtr hdc, uint flags);
    [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr hwnd, out RECT r);
    [DllImport("dwmapi.dll")] static extern int DwmGetWindowAttribute(IntPtr hwnd, int attr, out RECT r, int size);
    [DllImport("user32.dll")] static extern IntPtr SetThreadDpiAwarenessContext(IntPtr ctx);
    [StructLayout(LayoutKind.Sequential)] struct RECT { public int Left, Top, Right, Bottom; }

    static string _out, _mode, _user;
    static readonly StringBuilder Log = new StringBuilder();

    [STAThread]
    static void Main(string[] args)
    {
        _mode = args[0]; _out = args[1]; _user = args[2];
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
        typeof(ApiClient).GetField("Http", BindingFlags.NonPublic | BindingFlags.Static).SetValue(null, h);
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

    static void Flush() => File.AppendAllText(Path.Combine(_out, "log.txt"), Log.ToString());
    static void Note(string s) => Log.AppendLine(s);

    static async Task<bool> WaitFor(Func<bool> done, int seconds = 60)
    {
        var until = DateTime.Now.AddSeconds(seconds);
        while (DateTime.Now < until) { if (done()) { await Task.Delay(600); return true; } await Task.Delay(200); }
        return false;
    }

    static string Pass(string user) => (string)((JArray)JObject.Parse(File.ReadAllText(@"C:\Users\User\Desktop\IT13 Visual Programming\03 Source Code\Aperture CRM\Aperture.api\appsettings.Development.json"))["SeedUsers"])
        .First(u => (string)u["Username"] == user)["Password"];

    static async Task RunAsync()
    {
        Session.Start(await ApiClient.PostAsync<LoginResponse>("auth/login", new LoginRequest { Username = _user, Password = Pass(_user) }));
        Note($"{_user} · {Session.CompanyName} · {Session.PlanCode} · mode {_mode}");
        var shell = new MainShellForm { WindowState = FormWindowState.Normal, StartPosition = FormStartPosition.Manual, Location = new Point(0, 0) };
        shell.Show();
        shell.ClientSize = new Size(shell.LogicalToDeviceUnits(1120), shell.LogicalToDeviceUnits(680));
        await Task.Delay(6000);
        var content = Find<Panel>(shell, c => c.Name == "pnlContent");
        var p = _user == "manager2" ? "b-mgr" : _user == "lenslight.admin" ? "b-admin" : "a-mgr";

        if (_user == "manager2")
        {
            // S7 Dashboard
            var dash = (ViewBiDashboardView)shell.Open(Feature.BusinessIntelligence);
            await WaitFor(() => dash.Data != null, 120);
            await Task.Delay(1500);
            Snap(shell, $"{p}-s7-dashboard");

            // S8 Retention, At risk, with the Log action panel showing the justification error
            var ret = (ManageRetentionActionsView)shell.Open(Feature.Retention);
            ret.ShowTab("At risk");
            var rgrid = Find<DataGridView>(ret.AtRisk, c => c.Name == "dgvMain");
            await WaitFor(() => rgrid.Rows.Count > 0);
            Snap(shell, $"{p}-s8-retention-at-risk");
            var risk = (await ApiClient.GetAsync<JObject>("tenant/risk?q=Bianca%20Reyes"))["items"][0].ToObject<RiskRow>();
            var log = new LogActionPanel(risk, null);
            shell.OpenPanel(log);
            await WaitFor(() => Find<ComboBox>(log, c => c.Name == "cboAction").Items.Count > 0 && Find<ComboBox>(log, c => c.Name == "cboAssigned").Items.Count > 0);
            // as the mock: an action and "based on" picked, the justification left empty
            var action = Find<ComboBox>(log, c => c.Name == "cboAction");
            var sensor = action.Items.Cast<object>().FirstOrDefault(i => action.GetItemText(i).Contains("Sensor cleaning"));
            if (sensor != null) action.SelectedItem = sensor; else if (action.SelectedIndex < 0) action.SelectedIndex = 0;
            var graph6 = All<RadioButton>(Find<FlowLayoutPanel>(log, c => c.Name == "flpSource")).FirstOrDefault(r => r.Text == "Customer segments");
            if (graph6 != null) graph6.Checked = true;
            Note("based-on chips: " + string.Join(" | ", All<RadioButton>(Find<FlowLayoutPanel>(log, c => c.Name == "flpSource")).Select(r => r.Text)));
            Find<Button>(log, c => c.Name == "btnSave").PerformClick();
            await Task.Delay(1500);
            Note("log action labels: " + string.Join(" | ", All<Label>(log).Where(l => l.Visible && l.Text.Length > 0).Select(l => l.Text)));
            Snap(shell, $"{p}-s8-log-action-error");
            log.ClosePanel();
            await Task.Delay(600);

            // S9 Retention actions
            ret.ShowTab("Actions");
            var agrid = Find<DataGridView>(ret.Actions, c => c.Name == "dgvMain");
            await WaitFor(() => agrid.Rows.Count > 0);
            Note("actions columns: " + string.Join(", ", agrid.Columns.Cast<DataGridViewColumn>().Select(c => $"{c.Name}:{c.Width}/{c.FillWeight}/{c.MinimumWidth}/{c.AutoSizeMode}")));
            Snap(shell, $"{p}-s9-retention-actions");

            // Follow-ups with Retention actions due
            var fu = shell.Open(Feature.FollowUps);
            await Task.Delay(5000);
            Snap(shell, $"{p}-follow-ups");
            var scroller = All<ScrollableControl>(fu).FirstOrDefault(s => s.AutoScroll && s.VerticalScroll.Visible);
            if (scroller != null)
            {
                scroller.AutoScrollPosition = new Point(0, scroller.DisplayRectangle.Height);
                await Task.Delay(600);
                Snap(shell, $"{p}-follow-ups-retention");
            }

            // Customers with the Segment column
            var cust = shell.Open(Feature.Customers);
            var cgrid = Find<DataGridView>(cust, c => c.Name == "dgvMain");
            await WaitFor(() => cgrid.Rows.Count > 0);
            Note("customers columns: " + string.Join(", ", cgrid.Columns.Cast<DataGridViewColumn>().Where(c => c.Visible).Select(c => c.HeaderText)));
            Snap(shell, $"{p}-customers-segment");

            // A customer panel with the Why line and the Missing callout (Bianca Reyes)
            var cp = new CustomerPanel(risk.CustomerId);
            shell.OpenPanel(cp);
            await WaitFor(() => Find<Label>(cp, c => c.Name == "lblTitle").Text == risk.CustomerName && Find<Label>(cp, c => c.Name == "lblMissing").Text.Length > 9);
            await Task.Delay(1500);
            Note("why: " + Find<Label>(cp, c => c.Name == "lblWhy").Text + " · missing: " + Find<Label>(cp, c => c.Name == "lblMissing").Text);
            Snap(shell, $"{p}-customer-panel-why-missing");
            cp.ClosePanel();
            await Task.Delay(600);

            // Reports with the BI chip
            var rep = (GeneratePdfReportView)shell.Open(Feature.Reports);
            var preview = Find<Label>(rep, c => c.Name == "lblPreview");
            await WaitFor(() => preview.Text.Contains("interaction"));
            ChipGroup.SelectChip(Find<FlowLayoutPanel>(rep, c => c.Name == "flpReport"), "BI report");
            await WaitFor(() => preview.Text.Contains("KPIs"));
            Note("reports preview: " + preview.Text);
            Snap(shell, $"{p}-reports-bi");
        }
        else if (_user == "lenslight.admin")
        {
            var st = (ConfigureStoreSettingsView)shell.Open(Feature.StoreSettings);
            await Task.Delay(2500);
            st.ShowTab("Thresholds");
            await WaitFor(() => Find<NumericUpDown>(st, c => c.Name == "nudComplaint")?.Value > 1);
            await Task.Delay(2500);
            Snap(shell, $"{p}-settings-thresholds");
            var scroller = All<ScrollableControl>(st).FirstOrDefault(s => s.AutoScroll && s.VerticalScroll.Visible);
            if (scroller != null)
            {
                scroller.AutoScrollPosition = new Point(0, scroller.DisplayRectangle.Height);
                await Task.Delay(800);
                Snap(shell, $"{p}-settings-thresholds-at-risk-rules");
            }
            st.ShowTab("Retention actions");
            await Task.Delay(4000);
            Snap(shell, $"{p}-settings-retention-actions");
        }
        else
        {
            var home = shell.Open(Feature.Home);
            await Task.Delay(4000);
            Snap(shell, $"{p}-sidebar-home");
            var cust = shell.Open(Feature.Customers);
            var cgrid = Find<DataGridView>(cust, c => c.Name == "dgvMain");
            await WaitFor(() => cgrid.Rows.Count > 0);
            Note("customers columns: " + string.Join(", ", cgrid.Columns.Cast<DataGridViewColumn>().Where(c => c.Visible).Select(c => c.HeaderText)));
            Snap(shell, $"{p}-customers-no-segment");
        }
        shell.Close();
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
        if (f.WindowState != FormWindowState.Normal)
        {
            Note($"   ({name}: the window was {f.WindowState}; restored)");
            f.WindowState = FormWindowState.Normal;
            f.ClientSize = new Size(f.LogicalToDeviceUnits(1120), f.LogicalToDeviceUnits(680));
            for (var i = 0; i < 20; i++) { Application.DoEvents(); System.Threading.Thread.Sleep(50); }
        }
        f.Refresh();
        using (var shot = Grab(f.Handle)) { shot.Save(Path.Combine(_out, name + ".png"), ImageFormat.Png); Note($"{name}: {shot.Width}x{shot.Height}"); }
        Flush(); Log.Clear();
    }

    static IEnumerable<T> All<T>(Control root) where T : Control
    {
        foreach (Control c in root.Controls)
        {
            if (c is T t) yield return t;
            foreach (var d in All<T>(c)) yield return d;
        }
    }

    static T Find<T>(Control root, Func<T, bool> match) where T : Control => All<T>(root).FirstOrDefault(match);
}
