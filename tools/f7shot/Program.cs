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
using Aperture_CRM.Views.Shared.Base;
using Aperture_CRM.Models.AdminClient.StoreAdministration;
using Aperture_CRM.Models.Manager.ReportsAndAnalytics;
using Aperture_CRM.Models.Shared.Auth;
using Aperture_CRM.Models.Shared.Common;
using Aperture_CRM.Models.Shared.MessageStaff;
using Aperture_CRM.Models.Shared.ReportsAndAnalytics;
using Aperture_CRM.Models.SuperAdmin.PlatformAdministration;
using Aperture_CRM.Views.Manager.ReportsAndAnalytics.ManageRetentionActions;

// Frontend pass F7: the final set, every screen at 100% and 150% after F1 to F7 (manager.main, aperture.admin and superadmin;
// tenant C) against the test API on 7199, read-only. Args: 100|150 <out folder>. "100" makes the thread DPI-unaware before
// anything loads, so the window renders at 96 DPI (the accepted 100% method while the display stays at 150%).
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
        _out = args.Length > 1 ? args[1] : Path.Combine(Path.GetTempPath(), "f7shot");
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

    static async Task RunAsync()
    {
        // sign-in window first (no session)
        var login = new LoginForm { StartPosition = FormStartPosition.Manual, Location = new Point(0, 0) };
        login.Show();
        await Task.Delay(1500);
        var pw = (TextBox)login.Controls.Find("txtPassword", true)[0];
        pw.Text = "sample-text";   // not a password: shows the masked dots in the shot
        await Task.Delay(200);
        Snap(login, "login");
        pw.Text = "";
        typeof(LoginForm).GetMethod("btnSignIn_Click", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).Invoke(login, new object[] { login, EventArgs.Empty });
        await Task.Delay(600);
        Snap(login, "login-errors");
        login.Close();

        // ---------- Manager: the counter and insights screens ----------
        await SignIn("manager.main");
        var shell = NewShell();
        await Task.Delay(7000);
        Quiet(shell);
        Snap(shell, "home");
        await HomeUndo(shell);
        await ShellParts(shell);
        await Screen(shell, Feature.FollowUps, "follow-ups");
        await FollowUpParts(shell);
        var customers = shell.Open(Feature.Customers);
        await Task.Delay(4000);
        All<TextBox>(customers).FirstOrDefault(t => UiTheme.RoleOf(t) == "search")?.Focus();   // the 2 px focus ring and its halo
        await Task.Delay(500);
        Snap(shell, "customers");
        var first = (await ApiClient.GetAsync<Paged<CustomerSummary>>("tenant/customers?page=1&size=1")).Items.FirstOrDefault();
        await CustomerSplit(shell, customers);
        if (first != null) await Panel(shell, new Aperture_CRM.Views.Shared.CustomerManagement.ManageCustomers.CustomerPanel(first.CustomerId), "customer-panel");
        await Panel(shell, new Aperture_CRM.Views.Shared.CustomerManagement.ManageCustomers.ContactPanel(), "contact-panel");
        await Screen(shell, Feature.Transactions, "sales");
        await Panel(shell, new Aperture_CRM.Views.Shared.CustomerManagement.RecordCustomerTransaction.RecordSalePanel(), "record-sale");
        await Screen(shell, Feature.Interactions, "interactions");
        await Panel(shell, new Aperture_CRM.Views.Shared.CustomerManagement.LogCustomerInteraction.LogInteractionPanel(), "log-interaction");
        await Screen(shell, Feature.ItemAvailability, "stock");
        // the item drawer: price, restock state and the waitlist (an item someone is waiting for, if any)
        var stockItems = (await ApiClient.GetAsync<Paged<AvailabilityView>>("tenant/availability?page=1&size=100")).Items;
        var waited = stockItems.FirstOrDefault(a => a.WaitingCustomers > 0) ?? stockItems.FirstOrDefault();
        if (waited != null) await Panel(shell, new Aperture_CRM.Views.Shared.CustomerManagement.ManageItemAvailability.ItemPanel(waited.ProductId), "item-panel");
        await Screen(shell, Feature.BusinessIntelligence, "dashboard", 9000);
        var dash = shell.Controls.Find("pnlContent", true)[0].Controls.OfType<Aperture_CRM.Views.Shared.ReportsAndAnalytics.ViewBiDashboard.ViewBiDashboardView>().FirstOrDefault();
        if (dash != null)
        {
            // the graphs: View records, the month axes, this month marked "so far"
            var cards = dash.Controls.Find("pnlChart1", true)[0];
            dash.AutoScrollPosition = new Point(0, dash.PointToClient(cards.PointToScreen(Point.Empty)).Y - dash.AutoScrollPosition.Y - dash.LogicalToDeviceUnits(12));
            await Task.Delay(1500);
            Quiet(shell);
            Snap(shell, "dashboard-graphs");
            dash.AutoScrollPosition = new Point(0, 100000);
            await Task.Delay(1500);
            Quiet(shell);
            Snap(shell, "dashboard-graphs-2");
        }
        var retention = shell.Open(Feature.Retention) as ManageRetentionActionsView;
        retention?.ShowTab("At risk");
        await Task.Delay(5000);
        Snap(shell, "retention");
        retention?.ShowTab("Actions");
        await Task.Delay(4000);
        Snap(shell, "retention-actions");
        if (retention != null)   // U6: the Board view, then a card selected (it turns graphite and shows its details)
        {
            await retention.Actions.ShowBoardAsync();
            await Task.Delay(3500);
            Snap(shell, "retention-board");
            var board = (ActionBoard)retention.Controls.Find("boardActions", true)[0];
            var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
            var rows = (System.Collections.Generic.List<Aperture_CRM.Models.Manager.ReportsAndAnalytics.ActionListRow>)typeof(ActionBoard).GetField("_rows", flags).GetValue(board);
            var pick = rows.FirstOrDefault(r => r.Status == "Pending") ?? rows.FirstOrDefault();
            if (pick != null) typeof(ActionBoard).GetMethod("Select", flags, null, new[] { typeof(Aperture_CRM.Models.Manager.ReportsAndAnalytics.ActionListRow) }, null).Invoke(board, new object[] { pick });
            await Task.Delay(2500);
            Snap(shell, "retention-board-selected");
            Log.AppendLine($"retention-board: selected {(board.Selected == null ? "none" : board.Selected.CustomerName + " / " + board.Selected.Status)}");
            Flush();
        }
        await Screen(shell, Feature.Reports, "reports");
        await ReportBytes(shell);
        shell.Close();
        Session.End();

        // ---------- Admin Client: users and store settings ----------
        await SignIn("aperture.admin");
        shell = NewShell();
        await Task.Delay(7000);
        Quiet(shell);
        Snap(shell, "admin-home");
        await Screen(shell, Feature.Users, "users");
        (shell.Controls.Find("pnlContent", true)[0].Controls.OfType<Aperture_CRM.Views.AdminClient.StoreAdministration.ManageUsers.ManageUsersView>().FirstOrDefault())?.ShowTab("Branches");
        await Task.Delay(3500);
        Snap(shell, "branches");
        await Panel(shell, new Aperture_CRM.Views.AdminClient.StoreAdministration.ManageUsers.UserPanel(), "user-panel");
        var settings = shell.Open(Feature.StoreSettings) as Aperture_CRM.Views.AdminClient.StoreAdministration.ConfigureStoreSettings.ConfigureStoreSettingsView;
        await Task.Delay(4000);
        Snap(shell, "settings");
        var rule = shell.Controls.Find("nudRecency", true).OfType<Control>().FirstOrDefault();   // U6: a field's help shows in the Rules header
        rule?.Focus();
        await Task.Delay(800);
        Snap(shell, "settings-rule-help");
        settings?.ShowTab("Email");
        await Task.Delay(3500);
        Snap(shell, "settings-email");
        shell.Close();
        Session.End();

        // ---------- Super Admin ----------
        await SignIn("superadmin");
        shell = NewShell();
        await Task.Delay(5000);
        Snap(shell, "platform");
        (shell.Controls.Find("pnlContent", true)[0].Controls.OfType<Aperture_CRM.Views.SuperAdmin.PlatformAdministration.ManageTenantsAndSubscriptions.PlatformView>().FirstOrDefault())?.ShowTab("Tenants");
        await Task.Delay(3500);
        Snap(shell, "platform-tenants");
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

    /// <summary>U2: the command bar (empty and with a search), the bell and avatar menus, and the folded rail.</summary>
    static async Task ShellParts(MainShellForm shell)
    {
        var flags = BindingFlags.NonPublic | BindingFlags.Instance;
        typeof(MainShellForm).GetMethod("OpenCommandBar", flags).Invoke(shell, null);
        await Task.Delay(800);
        var bar = Application.OpenForms.OfType<CommandBarForm>().FirstOrDefault();
        if (bar != null)
        {
            Snap(bar, "cmdbar");
            var box = All<TextBox>(bar).First();
            box.Text = "an";
            await Task.Delay(3500);
            Snap(bar, "cmdbar-search");
            bar.Close();
        }
        await Task.Delay(300);
        var bell = (Button)shell.Controls.Find("btnBell", true)[0];
        if (bell.Visible)
        {
            typeof(MainShellForm).GetMethod("btnBell_Click", flags).Invoke(shell, new object[] { bell, EventArgs.Empty });
            await Task.Delay(1200);
            SnapMenu((ContextMenuStrip)typeof(MainShellForm).GetField("_bellMenu", flags).GetValue(shell), "bell-menu");
        }
        typeof(MainShellForm).GetMethod("ShowUserMenu", flags).Invoke(shell, null);
        await Task.Delay(600);
        SnapMenu((ContextMenuStrip)typeof(MainShellForm).GetField("_userMenu", flags).GetValue(shell), "avatar-menu");
        typeof(MainShellForm).GetMethod("SetCollapsed", flags).Invoke(shell, new object[] { true });
        await Task.Delay(600);
        Snap(shell, "rail");
        typeof(MainShellForm).GetMethod("SetCollapsed", flags).Invoke(shell, new object[] { false });
        await Task.Delay(400);
    }

    /// <summary>U3: Mark contacted's Undo toast. Undone before its 5 seconds end, so the test data never changes.</summary>
    static async Task HomeUndo(MainShellForm shell)
    {
        var home = shell.Controls.Find("pnlContent", true)[0].Controls.OfType<Aperture_CRM.Views.Shared.HomeView>().FirstOrDefault();
        var grid = home == null ? null : (DataGridView)home.Controls.Find("dgvNeeds", true)[0];
        var row = grid?.Rows.Cast<DataGridViewRow>().Select(r => r.DataBoundItem as Aperture_CRM.Models.Shared.Home.HomeNeedRow).FirstOrDefault(r => r?.Type == "ready");
        if (row == null) { Log.AppendLine("home-undo: no ready-to-call row"); Flush(); return; }
        try
        {
            typeof(Aperture_CRM.Views.Shared.HomeView).GetMethod("MarkContacted", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(home, new object[] { row });
            await Task.Delay(500);
            Snap(shell, "home-undo");
        }
        finally { UndoToast.UndoCurrent(); }
        await Task.Delay(500);
    }

    /// <summary>U4: the Inquiries pill, then a record open in the docked pane (reads only).</summary>
    static async Task FollowUpParts(MainShellForm shell)
    {
        var view = shell.Controls.Find("pnlContent", true)[0].Controls.OfType<FollowUpsView>().FirstOrDefault(v => v.Visible);
        if (view == null) return;
        view.ShowGroup(FollowUpsView.GroupInquiries);
        await Task.Delay(800);
        Snap(shell, "follow-ups-inquiries");
        view.ShowGroup(FollowUpsView.GroupComplaints);
        var chips = (FlowLayoutPanel)view.Controls.Find("flpFollowUpChips", true)[0];
        chips.Controls.OfType<RadioButton>().First().Checked = true;   // back to All
        await Task.Delay(600);
        var grid = new[] { "dgvComplaints", "dgvReady", "dgvInquiries", "dgvRetention" }
            .Select(n => (DataGridView)view.Controls.Find(n, true)[0]).FirstOrDefault(g => g.Rows.Count > 0);
        if (grid == null) return;
        var row = grid.Rows[0].DataBoundItem;
        grid.Rows[0].Selected = true;
        await (Task)typeof(FollowUpsView).GetMethod("RunAsync", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(view, new object[] { grid, row, null });
        await Task.Delay(3500);
        Snap(shell, "follow-ups-pane");
        foreach (var p in All<SidePanelBase>(view).ToList()) p.ClosePanel();
        await Task.Delay(300);
    }

    /// <summary>U5: the split view, then 20 rows arrowed through at 80 ms each: the pane should load only a few times.</summary>
    static async Task CustomerSplit(MainShellForm shell, Control customers)
    {
        var grid = (DataGridView)customers.Controls.Find("dgvMain", true)[0];
        if (grid.Rows.Count == 0) return;
        var col = grid.Columns.Cast<DataGridViewColumn>().First(c => c.Visible).Index;
        grid.Focus();
        grid.CurrentCell = grid.Rows[0].Cells[col];
        await Task.Delay(2500);
        Snap(shell, "customers-split");
        var before = Aperture_CRM.Views.Shared.CustomerManagement.ManageCustomers.CustomerPanel.RecordLoads;
        var n = Math.Min(20, grid.Rows.Count);
        for (var i = 1; i < n; i++) { grid.CurrentCell = grid.Rows[i].Cells[col]; await Task.Delay(80); }
        await Task.Delay(1500);
        Log.AppendLine($"customers-split: arrowed through {n} rows, {Aperture_CRM.Views.Shared.CustomerManagement.ManageCustomers.CustomerPanel.RecordLoads - before} record loads");
        Flush();
        Snap(shell, "customers-split-after");
        foreach (var p in All<SidePanelBase>(customers).ToList()) p.ClosePanel();
        await Task.Delay(300);
    }

    /// <summary>U7: the saved PDF is the previewed bytes. Saves into the scratch folder next to the harness, not Documents.</summary>
    static async Task ReportBytes(MainShellForm shell)
    {
        var view = shell.Controls.Find("pnlContent", true)[0].Controls.OfType<Aperture_CRM.Views.Shared.ReportsAndAnalytics.GeneratePdfReport.GeneratePdfReportView>().FirstOrDefault();
        if (view == null) return;
        for (var i = 0; i < 40 && !view.PreviewReady; i++) await Task.Delay(250);
        await Task.Delay(3000);   // WebView2 starts and the viewer draws the first page
        Snap(shell, "reports-preview");
        Log.AppendLine($"reports-preview: pages in WebView2 = {view.ShowsPages}");
        if (!view.PreviewReady) { Log.AppendLine("reports-preview: no PDF arrived"); Flush(); return; }
        view.SaveFolder = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "report-check");
        var shown = view.PreviewBytes;
        var ok = await view.ExportAsync();
        var same = ok && System.IO.File.ReadAllBytes(view.SavedPath).SequenceEqual(shown);
        Log.AppendLine($"reports-preview: {shown.Length} bytes previewed, saved {(ok ? view.SavedPath : "failed")}, identical={same}");
        Flush();
        await Task.Delay(500);
        Snap(shell, "reports-saved");
    }

    static void SnapMenu(ToolStripDropDown menu, string name)
    {
        if (!menu.Visible) { Log.AppendLine($"{name}: not shown"); Flush(); return; }
        menu.Refresh();
        Application.DoEvents();
        using (var shot = Grab(menu.Handle)) shot.Save(Path.Combine(_out, $"f7-{name}-{_mode}.png"), ImageFormat.Png);
        Log.AppendLine($"f7-{name}-{_mode}.png");
        menu.Close();
        Flush();
    }

    static void Snap(Form f, string name)
    {
        f.Refresh();
        Application.DoEvents();
        using (var shot = Grab(f.Handle))
        {
            var file = $"f7-{name}-{_mode}.png";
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
