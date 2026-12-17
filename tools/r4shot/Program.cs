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
using ScottPlot.WinForms;
using Aperture_CRM.Services;
using Aperture_CRM.Services.Offline;
using Aperture_CRM.Themes;
using Aperture_CRM.Views.Shared;
using Aperture_CRM.Views.Shared.Base;
using Aperture_CRM.Views.Shared.Components;
using Aperture_CRM.Models.AdminClient.StoreAdministration;
using Aperture_CRM.Models.Manager.ReportsAndAnalytics;
using Aperture_CRM.Models.Shared.Auth;
using Aperture_CRM.Models.Shared.Common;
using Aperture_CRM.Models.Shared.MessageStaff;
using Aperture_CRM.Models.Shared.ReportsAndAnalytics;
using Aperture_CRM.Models.SuperAdmin.PlatformAdministration;
using Aperture_CRM.Views.Manager.ReportsAndAnalytics.ManageRetentionActions;
using Aperture_CRM.Views.Shared.CustomerManagement.LogCustomerInteraction;
using Aperture_CRM.Views.Shared.CustomerManagement.ManageCustomers;
using Aperture_CRM.Views.Shared.CustomerManagement.RecordCustomerTransaction;
using Aperture_CRM.Views.Shared.ReportsAndAnalytics.ViewBiDashboard;

// Revisions R4 screenshots. args: mode (100 = a 96 DPI window, 150 = the display's own scale), output folder, [parts: online, offline].
// Online: the dashboard with its Insight lines, hover cards, the graph detail panel, Log action from a graph (nothing saved).
// Offline: the API is pointed at a closed port; a contact, an inquiry, a sale and an oversell are saved on this computer. The top
// bar, Not synced rows and Sync issues are captured; then the contact, inquiry and sale are discarded on this computer before the
// connection returns, so only the oversell uploads, the server refuses it, and nothing reaches the tenant's database.
static class Program
{
    [DllImport("user32.dll")] static extern bool PrintWindow(IntPtr hwnd, IntPtr hdc, uint flags);
    [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr hwnd, out RECT r);
    [DllImport("dwmapi.dll")] static extern int DwmGetWindowAttribute(IntPtr hwnd, int attr, out RECT r, int size);
    [DllImport("user32.dll")] static extern IntPtr SetThreadDpiAwarenessContext(IntPtr ctx);
    [StructLayout(LayoutKind.Sequential)] struct RECT { public int Left, Top, Right, Bottom; }

    const BindingFlags Any = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;
    const string Good = "https://localhost:7199/", Bad = "https://localhost:7998/";
    static string _out, _mode, _token;
    static HashSet<string> _parts;
    static readonly StringBuilder Log = new StringBuilder();

    [STAThread]
    static void Main(string[] args)
    {
        _mode = args[0]; _out = args[1];
        _parts = new HashSet<string>(args.Length > 2 ? args.Skip(2) : new[] { "online", "offline" });
        if (_mode == "100") SetThreadDpiAwarenessContext((IntPtr)(-1));
        Directory.CreateDirectory(_out);
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
        Application.ThreadException += (o, e) => { Log.AppendLine("UI EXCEPTION " + e.Exception); Flush(); };
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Environment.CurrentDirectory = AppDomain.CurrentDomain.BaseDirectory;
        UiTheme.LoadFonts();
        SetApi(Good);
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

    static void SetApi(string url)
    {
        var h = new HttpClient { BaseAddress = new Uri(url), Timeout = TimeSpan.FromSeconds(180) };
        h.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        if (_token != null) h.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", _token);
        typeof(ApiClient).GetField("Http", Any).SetValue(null, h);
    }

    static void Flush() { File.AppendAllText(Path.Combine(_out, "log.txt"), Log.ToString()); Log.Clear(); }
    static void Note(string s) => Log.AppendLine(s);

    static async Task<bool> WaitFor(Func<bool> done, int seconds = 60)
    {
        var until = DateTime.Now.AddSeconds(seconds);
        while (DateTime.Now < until) { if (done()) { await Task.Delay(600); return true; } await Task.Delay(200); }
        return false;
    }

    static string Pass(string user) => (string)((JArray)JObject.Parse(File.ReadAllText(@"C:\Users\User\Desktop\IT13 Visual Programming\03 Source Code\Aperture CRM\Aperture.api\appsettings.Development.json"))["SeedUsers"])
        .First(u => (string)u["Username"] == user)["Password"];

    static T Open<T>(Control content) where T : SidePanelBase => content.Controls.OfType<T>().FirstOrDefault(p => !p.IsDisposed);

    static async Task RunAsync()
    {
        Session.Start(await ApiClient.PostAsync<LoginResponse>("auth/login", new LoginRequest { Username = "manager2", Password = Pass("manager2") }));
        _token = Session.Token;
        SetApi(Good);
        Note($"manager2 · {Session.CompanyName} · {Session.PlanCode} · mode {_mode} · {DateTime.Now:yyyy-MM-dd HH:mm}");
        var shell = new MainShellForm { WindowState = FormWindowState.Normal, StartPosition = FormStartPosition.Manual, Location = new Point(0, 0) };
        shell.Show();
        shell.ClientSize = new Size(shell.LogicalToDeviceUnits(1120), shell.LogicalToDeviceUnits(680));
        await Task.Delay(6000);
        var content = Find<Panel>(shell, c => c.Name == "pnlContent");
        if (_parts.Contains("online")) await Online(shell, content);
        if (_parts.Contains("offline")) await Offline_(shell, content);
        shell.Close();
    }

    // ---------------- the dashboard, hover, detail, Log action ----------------
    static async Task Online(MainShellForm shell, Panel content)
    {
        var dash = (ViewBiDashboardView)shell.Open(Feature.BusinessIntelligence);
        await WaitFor(() => dash.Data != null, 120);
        await Task.Delay(1500);
        var g = dash.Data.Graphs;
        for (var i = 1; i <= 6; i++) Note($"card {i}: {dash.CardText(i).Title} | {dash.CardText(i).Insight}");
        ChartTheme.HideChartTip(shell);   // the real mouse may be over a graph
        Snap(shell, "r4-dashboard-top");

        // hover on a bar: Graph 3, its top bar
        var delay = GraphParts.All(g, 3).First();
        Hover(dash, delay);
        Snap(shell, "r4-hover-bar-graph3");
        ChartTheme.HideChartTip(dash.PlotOf(3));
        for (var i = 1; i <= 6; i++) dash.PlotOf(i).Enabled = true;

        // the bottom row, then hover on a column: Graph 5, its slowest month (no graph has line points after Revisions R2)
        dash.AutoScrollPosition = new Point(0, dash.DisplayRectangle.Height);
        Settle();
        ChartTheme.HideChartTip(shell);   // the real mouse may be over a graph
        Snap(shell, "r4-dashboard-bottom");
        var slow = GraphParts.All(g, 5).OrderByDescending(p => g.ResolutionSpeed.First(m => m.Month == p.Key).Average).First();
        Hover(dash, slow);
        Snap(shell, "r4-hover-column-graph5");
        ChartTheme.HideChartTip(dash.PlotOf(5));
        for (var i = 1; i <= 6; i++) dash.PlotOf(i).Enabled = true;

        // the graph detail panel: Graph 3's top bar
        dash.AutoScrollPosition = new Point(0, 0);
        Settle();
        var detail = dash.OpenDetail(delay);
        await WaitFor(() => detail.Records != null && !detail.UseWaitCursor, 60);
        await Task.Delay(800);
        Note($"detail: {detail.Texts.Title} / {detail.Texts.Subtitle} · {detail.Records.Total} records");
        ChartTheme.HideChartTip(shell);   // the real mouse may be over a graph
        Snap(shell, "r4-graph-detail-source-records");
        var body = Find<Panel>(detail, c => c.Name == "pnlBody");
        body.AutoScrollPosition = new Point(0, body.DisplayRectangle.Height);
        Settle();
        ChartTheme.HideChartTip(shell);   // the real mouse may be over a graph
        Snap(shell, "r4-graph-detail-suggests");
        detail.ClosePanel();
        await Task.Delay(600);

        // Log action from a graph: Graph 6's top band, the first customer picked (nothing saved)
        var band = GraphParts.All(g, 6).First();
        var d6 = dash.OpenDetail(band);
        await WaitFor(() => d6.Records != null, 60);
        Find<Button>(d6, c => c.Name == "btnLogAction").PerformClick();
        LogActionPanel log = null;
        await WaitFor(() => (log = Open<LogActionPanel>(content)) != null && log.BasedOnChip != null
                            && Find<ComboBox>(log, c => c.Name == "cboAction").Items.Count > 1, 60);
        await log.PickAsync(log.Choices[0]);
        await WaitFor(() => Find<Label>(log, c => c.Name == "lblTitle").Text != "Log action", 30);
        await Task.Delay(800);
        Note($"log action: based on {log.BasedOnChip} · {log.Choices.Count} customers · picked {Find<Label>(log, c => c.Name == "lblTitle").Text}");
        ChartTheme.HideChartTip(shell);   // the real mouse may be over a graph
        Snap(shell, "r4-log-action-from-graph");
        log.ClosePanel();
        await Task.Delay(600);
    }

    static void Settle() { for (var i = 0; i < 15; i++) { Application.DoEvents(); System.Threading.Thread.Sleep(40); } }

    /// <summary>
    /// The window is on the real screen: while a hover is captured the graphs ignore the real mouse (Enabled = false only stops
    /// mouse input; the charts draw the same), so the card shown is the one asked for. They are enabled again after the shot.
    /// </summary>
    static void Hover(ViewBiDashboardView dash, GraphPart part)
    {
        for (var i = 1; i <= 6; i++) dash.PlotOf(i).Enabled = false;
        var p = dash.PlotOf(part.Graph);
        dash.ScrollControlIntoView(p);
        p.Refresh();
        Settle();
        var at = dash.PointOf(part);
        dash.GetType().GetMethod("plot_MouseMove", Any).Invoke(dash, new object[] { p, new MouseEventArgs(MouseButtons.None, 0, at.X, at.Y, 0) });
        Settle();
        Note($"hover {part.Graph}: {string.Join(" | ", ChartTheme.ChartTipText(p) ?? new[] { "(no card)" })}");
    }

    // ---------------- offline: top bar, Not synced rows, Sync issues ----------------
    static async Task Offline_(MainShellForm shell, Panel content)
    {
        await WaitFor(() => Offline.CacheRefreshedAt > DateTime.MinValue, 150);
        shell.Open(Feature.Home);
        await Task.Delay(1500);
        SetApi(Bad);
        try { await ApiClient.GetAsync<JObject>("ping"); } catch (ApiException) { }
        await WaitFor(() => Offline.IsOffline, 15);
        Note("offline: " + Offline.IsOffline);

        // Add contact
        var name = "Nico Santiago";
        var mobile = "0917" + new Random().Next(1000000, 9999999);
        var cp = new ContactPanel((int?)null);
        shell.OpenPanel(cp);
        await WaitFor(() => All<RadioButton>(Find<Panel>(cp, c => c.Name == "pnlCustomFields")).Any(), 30);
        Find<TextBox>(cp, c => c.Name == "txtName").Text = name;
        Find<TextBox>(cp, c => c.Name == "txtMobile").Text = mobile;
        var canon = All<RadioButton>(Find<Panel>(cp, c => c.Name == "pnlCustomFields")).FirstOrDefault(r => r.Text == "Sony") ??
                    All<RadioButton>(Find<Panel>(cp, c => c.Name == "pnlCustomFields")).First();
        canon.Checked = true;
        await Task.Delay(900);
        var c0 = OfflineStore.Rows(OfflineStore.Contacts).Count;
        Find<Button>(cp, c => c.Name == "btnSave").PerformClick();
        await WaitFor(() => OfflineStore.Rows(OfflineStore.Contacts).Count > c0, 15);
        var contact = OfflineStore.Rows(OfflineStore.Contacts).Last();
        cp.ClosePanel();
        await Task.Delay(500);

        // Log interaction: an inquiry for the new contact
        var lp = new LogInteractionPanel((PickItem)null);
        shell.OpenPanel(lp);
        await WaitFor(() => Find<ComboBox>(lp, c => c.Name == "cboComplaintType").Items.Count > 0, 30);
        var localPick = Offline.CustomerPicks(mobile).First(p => (int)p.Value < 0);
        SearchPicker.SetPicked(Find<ComboBox>(lp, c => c.Name == "cboCustomer"), localPick);
        Find<TextBox>(lp, c => c.Name == "txtSubject").Text = "Does the Sony 50mm f/1.8 come with a lens hood?";
        var i0 = OfflineStore.Rows(OfflineStore.Interactions).Count;
        Find<Button>(lp, c => c.Name == "btnSave").PerformClick();
        await WaitFor(() => OfflineStore.Rows(OfflineStore.Interactions).Count > i0, 15);
        var inquiry = OfflineStore.Rows(OfflineStore.Interactions).Last();
        lp.ClosePanel();
        await Task.Delay(500);

        // Record sale: a service for the new contact, receipt left blank
        var sp = new RecordSalePanel((PickItem)null);
        shell.OpenPanel(sp);
        await WaitFor(() => (Find<TextBox>(sp, c => c.Name == "txtReceipt").AccessibleDescription ?? "").Contains(Offline.NumberOnUpload), 30);
        SearchPicker.SetPicked(Find<ComboBox>(sp, c => c.Name == "cboCustomer"), localPick);
        var service = OfflineStore.Items().Where(i => i.Kind == "Service").Select(i => Offline.Item(i.ProductId)).First();
        var line = Find<Panel>(sp, c => c.Name == "pnlLines").Controls.OfType<Panel>().First();
        SearchPicker.SetPicked(line.Controls.OfType<ComboBox>().First(), Lookups.ToSalePick(service));
        var boxes = line.Controls.OfType<TextBox>().ToList();
        boxes[0].Text = "1";
        boxes[1].Text = "1500.00";
        var s0 = OfflineStore.Rows(OfflineStore.Sales).Count;
        Find<Button>(sp, c => c.Name == "btnSave").PerformClick();
        await WaitFor(() => OfflineStore.Rows(OfflineStore.Sales).Count > s0, 15);
        var sale = OfflineStore.Rows(OfflineStore.Sales).Last();
        sp.ClosePanel();
        await Task.Delay(500);

        // A sale that will oversell: this computer's copy of the stock is out of date (5 more than the cloud has)
        var items = OfflineStore.Items();
        var target = items.Where(i => i.Kind == "Product" && i.OnHand >= 1).OrderBy(i => i.OnHand).First();
        var realOnHand = target.OnHand;
        target.OnHand = realOnHand + 5;
        OfflineStore.ReplaceItems(items);
        var buyer = Offline.CustomerPicks("").First(p => (int)p.Value > 0);
        var op = new RecordSalePanel((PickItem)null);
        shell.OpenPanel(op);
        await WaitFor(() => (Find<TextBox>(op, c => c.Name == "txtReceipt").AccessibleDescription ?? "").Contains(Offline.NumberOnUpload), 30);
        SearchPicker.SetPicked(Find<ComboBox>(op, c => c.Name == "cboCustomer"), buyer);
        var oline = Find<Panel>(op, c => c.Name == "pnlLines").Controls.OfType<Panel>().First();
        SearchPicker.SetPicked(oline.Controls.OfType<ComboBox>().First(), Lookups.ToSalePick(Offline.Item(target.ProductId)));
        var obox = oline.Controls.OfType<TextBox>().ToList();
        obox[0].Text = (realOnHand + 2).ToString();
        obox[1].Text = "1000.00";
        var o0 = OfflineStore.Rows(OfflineStore.Sales).Count;
        Find<Button>(op, c => c.Name == "btnSave").PerformClick();
        await WaitFor(() => OfflineStore.Rows(OfflineStore.Sales).Count > o0, 15);
        var oversell = OfflineStore.Rows(OfflineStore.Sales).Last();
        op.ClosePanel();
        await Task.Delay(500);
        Note($"queued offline: contact {name} {contact.ClientRowId}, inquiry {inquiry.ClientRowId}, sale {sale.ClientRowId}, oversell {oversell.ClientRowId} " +
             $"({buyer.Text} · {target.Name} × {realOnHand + 2}; the cloud has {realOnHand}) · waiting {Offline.WaitingCount}");

        // the screens while offline
        shell.Open(Feature.Home);
        await Task.Delay(2500);
        Note("top bar: " + Find<Label>(shell, c => c.Name == "lblSyncPill").Text);
        Snap(shell, "r4-offline-topbar-waiting");
        var cv = shell.Open(Feature.Customers);
        await WaitFor(() => Find<DataGridView>(cv, c => c.Name == "dgvMain").Rows.Count > 0, 30);
        await Task.Delay(800);
        Snap(shell, "r4-list-not-synced-customers");
        var sv = shell.Open(Feature.Transactions);
        await WaitFor(() => Find<DataGridView>(sv, c => c.Name == "dgvMain").Rows.Count > 0, 30);
        await Task.Delay(800);
        Snap(shell, "r4-list-not-synced-sales");
        var waiting = new SyncIssuesPanel();
        shell.OpenPanel(waiting);
        await Task.Delay(1500);
        Snap(shell, "r4-sync-issues-waiting");
        waiting.ClosePanel();
        await Task.Delay(500);

        // the contact, inquiry and sale are discarded on this computer, so only the oversell uploads
        foreach (var r in new[] { inquiry, sale, contact }) Offline.Discard(OfflineStore.AllRows().First(x => x.ClientRowId == r.ClientRowId));
        Note($"discarded on this computer before reconnecting: contact, inquiry, sale · waiting {Offline.WaitingCount}");

        // the connection returns: the 30-second check finds the API and uploads by itself
        SetApi(Good);
        await WaitFor(() => !Offline.IsOffline && Offline.WaitingCount == 0, 90);
        await Task.Delay(2500);
        var issue = OfflineStore.AllRows().First(r => r.ClientRowId == oversell.ClientRowId);
        Note($"back online · oversell {issue.Status}: {issue.LastError}");
        var home = shell.Open(Feature.Home);
        // Home was loaded while offline: it reloads when opened again (eight calls to the cloud database)
        await WaitFor(() => Find<DataGridView>(home, c => c.Name == "dgvNeeds").Rows.Count > 0 && !home.UseWaitCursor, 60);
        await Task.Delay(800);
        Note("home after reconnecting: " + Find<DataGridView>(home, c => c.Name == "dgvNeeds").Rows.Count + " rows in Needs you today");
        Note("top bar: " + Find<Label>(shell, c => c.Name == "lblUpdated").Text + " · " + Find<Label>(shell, c => c.Name == "lnkSyncIssues").Text);
        Snap(shell, "r4-online-topbar-sync-issue");
        var issues = new SyncIssuesPanel();
        shell.OpenPanel(issues);
        await Task.Delay(1500);
        Snap(shell, "r4-sync-issues-refused");
        issues.ClosePanel();
        await Task.Delay(500);
        Offline.Discard(issue);
        Note($"oversell discarded on this computer · issues {Offline.IssueCount} · waiting {Offline.WaitingCount}");
        File.AppendAllText(Path.Combine(_out, "ids.txt"), $"{contact.ClientRowId}\n{inquiry.ClientRowId}\n{sale.ClientRowId}\n{oversell.ClientRowId}\n{target.ProductId} {realOnHand}\n");
    }

    // ---------------- capture ----------------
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
            Settle();
        }
        f.Refresh();
        using (var shot = Grab(f.Handle)) { shot.Save(Path.Combine(_out, name + ".png"), ImageFormat.Png); Note($"{name}: {shot.Width}x{shot.Height}"); }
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

    static T Find<T>(Control root, Func<T, bool> match) where T : Control => All<T>(root).FirstOrDefault(match);
}
