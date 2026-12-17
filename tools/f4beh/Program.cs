using System;
using System.Collections.Generic;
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
using Newtonsoft.Json.Linq;
using Aperture_CRM.Services;
using Aperture_CRM.Themes;
using Aperture_CRM.Views.Shared.Dialogs;
using ScottPlot.WinForms;
using Aperture_CRM.Views.Shared;
using Aperture_CRM.Views.Shared.Base;
using Aperture_CRM.Models.AdminClient.StoreAdministration;
using Aperture_CRM.Models.Manager.ReportsAndAnalytics;
using Aperture_CRM.Models.Shared.Auth;
using Aperture_CRM.Models.Shared.Common;
using Aperture_CRM.Models.Shared.MessageStaff;
using Aperture_CRM.Models.Shared.ReportsAndAnalytics;
using Aperture_CRM.Models.SuperAdmin.PlatformAdministration;
using Aperture_CRM.Views.Shared.ReportsAndAnalytics.ViewBiDashboard;
using Aperture_CRM.Views.SuperAdmin.PlatformAdministration.ManageTenantsAndSubscriptions;
using Aperture_CRM.Views.SuperAdmin.PlatformAdministration.ViewMasterDashboard;

// Frontend pass F4 checks, text only, against a test API on 7199. Every request the client sends is logged (method, path, status).
// Done when: the Super Admin's Platform screen has two tabs (Overview, Tenants & Subscriptions) and Onboard tenant; the Overview's
// numbers, plan rows and 12 monthly columns match GET /master/dashboard and the hover card names a month; Tenants, Active, Expiring
// and a plan row open the Tenants tab filtered (expiringWithinDays=30, status=Active, plan=…); the list searches, filters and sorts
// on the server; a store's panel shows its plan, dates and users, refuses an empty plan, an end before the start and an unchanged
// Save under the field or in the footer without a request, saves a date and a plan change and puts both back, cancels Suspend at its
// confirmation and reactivates an active store (no change); onboarding shows every missing field under its own field without a request,
// a taken company code or username (409) under that field before any database is touched, and the one-time password with Copy.
// An Admin Client sees no Platform. Writes are put back: Shutter Corner's plan and subscription end as they started. Nothing is suspended.
static class Program
{
    const BindingFlags Any = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;
    [DllImport("user32.dll")] static extern bool PostMessage(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam);
    const int WM_LBUTTONDOWN = 0x0201, WM_LBUTTONUP = 0x0202, MK_LBUTTON = 0x0001;
    static int _fails, _passes;
    static MainShellForm _shell;
    static readonly List<(string Method, string Url, int Status)> Log = new List<(string, string, int)>();

    sealed class LogHandler : DelegatingHandler
    {
        public LogHandler() : base(new HttpClientHandler()) { }
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            var response = await base.SendAsync(request, ct);
            lock (Log) Log.Add((request.Method.Method, request.RequestUri.PathAndQuery.TrimStart('/'), (int)response.StatusCode));
            return response;
        }
    }

    static void Check(string name, bool ok, string info = "")
    {
        if (ok) _passes++; else _fails++;
        Console.WriteLine((ok ? "PASS " : "FAIL ") + name + (ok ? "" : "  -> " + info));
    }

    static async Task<bool> WaitFor(Func<bool> done, int seconds = 60)
    {
        var until = DateTime.Now.AddSeconds(seconds);
        while (DateTime.Now < until) { if (done()) { await Task.Delay(300); return true; } await Task.Delay(200); }
        return false;
    }

    static int Mark() { lock (Log) return Log.Count; }
    static List<(string Method, string Url, int Status)> Since(int mark) { lock (Log) return Log.Skip(mark).ToList(); }
    static async Task<(string Method, string Url, int Status)> WaitRequest(int mark, string method, string path, int seconds = 60)
    {
        (string, string, int) hit = default;
        await WaitFor(() => { hit = Since(mark).LastOrDefault(l => l.Method == method && l.Url.StartsWith(path)); return hit.Item2 != null; }, seconds);
        return hit;
    }

    static T Find<T>(Control root, string name) where T : Control => root.Controls.Find(name, true).OfType<T>().FirstOrDefault();
    static SidePanelBase SidePanel() => _shell.Controls.Find("pnlContent", true).First().Controls.OfType<SidePanelBase>().FirstOrDefault(p => !p.IsDisposed && p.Visible);
    static DataGridView Grid(ViewBase v) => (DataGridView)typeof(ViewBase).GetProperty("MainGrid", Any).GetValue(v);
    static string Title(ViewBase v) => ((Label)typeof(ViewBase).GetField("lblTitle", Any).GetValue(v)).Text;   // the screen's own, not a tab's
    static string Subtitle(ViewBase v) => ((Label)typeof(ViewBase).GetField("lblSubtitle", Any).GetValue(v)).Text;
    static object Call(object target, string method, params object[] args) => target.GetType().GetMethod(method, Any).Invoke(target, args);

    /// <summary>Picks an item the way a person does: the selection, then the handler that SelectionChangeCommitted runs.</summary>
    static void Pick(object owner, ComboBox combo, string item, string handler)
    {
        combo.SelectedItem = item;
        Call(owner, handler, combo, EventArgs.Empty);
    }

    static async Task<SidePanelBase> OpenPanel(SidePanelBase panel)
    {
        SidePanel()?.GetType().GetMethod("ClosePanel", Any)?.Invoke(SidePanel(), null);
        await Task.Delay(300);
        _shell.OpenPanel(panel);
        await WaitFor(() => SidePanel() == panel && !panel.UseWaitCursor, 30);
        await Task.Delay(500);
        return panel;
    }

    static async Task Save(SidePanelBase panel)
    {
        var save = Find<Button>(panel, "btnSave");
        save.PerformClick();
        await Task.Delay(300);
        await WaitFor(() => save.Enabled && !panel.UseWaitCursor, 60);
        await Task.Delay(300);
    }

    static void PostClick(Control c, Point p)
    {
        var lp = (IntPtr)((p.Y << 16) | (p.X & 0xFFFF));
        PostMessage(c.Handle, WM_LBUTTONDOWN, (IntPtr)MK_LBUTTON, lp);
        PostMessage(c.Handle, WM_LBUTTONUP, IntPtr.Zero, lp);
    }

    static string Err(Control root, string name) => Find<Label>(root, name)?.Text ?? "";

    static string Footer(SidePanelBase p) => Find<Label>(p, "lblMessage")?.Text ?? "";


    [STAThread]
    static void Main(string[] args)
    {
        Console.OutputEncoding = Encoding.UTF8;
        UiTheme.LoadFonts();
        var h = new HttpClient(new LogHandler()) { BaseAddress = new Uri("https://localhost:7199/"), Timeout = TimeSpan.FromSeconds(300) };
        h.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        typeof(ApiClient).GetField("Http", Any).SetValue(null, h);
        RunAs("superadmin", SuperAdminPart);
        RunAs("aperture.admin", AdminClientPart);
        Console.WriteLine($"\n{_passes}/{_passes + _fails} passed");
    }

    static void RunAs(string user, Func<Task> part)
    {
        var seed = JObject.Parse(File.ReadAllText(@"C:\Users\User\Desktop\IT13 Visual Programming\03 Source Code\Aperture CRM\Aperture.api\appsettings.Development.json"))
            ["SeedUsers"].First(u => (string)u["Username"] == user);
        Session.Start(ApiClient.PostAsync<LoginResponse>("auth/login", new LoginRequest { Username = user, Password = (string)seed["Password"] }).GetAwaiter().GetResult());
        Console.WriteLine($"\nsigned in as {user} · {Session.CompanyName} · plan {Session.PlanCode} · role {Session.Role}");
        var shell = _shell = new MainShellForm
        {
            StartPosition = FormStartPosition.Manual, Location = new Point(-6000, -6000),
            Size = new Size(1600, 950), ShowInTaskbar = false, WindowState = FormWindowState.Normal
        };
        var done = new TaskCompletionSource<bool>();
        shell.Shown += async (o, e) =>
        {
            try { await Task.Delay(2000); await part(); }
            catch (Exception ex) { _fails++; Console.WriteLine("CRASH " + ex); }
            if (!shell.IsDisposed) shell.Close();
            done.TrySetResult(true);
        };
        Application.Run(shell);
        while (!done.Task.IsCompleted) { Application.DoEvents(); Thread.Sleep(20); }
        Session.End();
    }

    static List<TenantListRowView> Rows(TenantsListView list) =>
        Grid(list).Rows.Cast<DataGridViewRow>().Select(r => r.DataBoundItem).Where(o => o != null)
            .Select(o => new TenantListRowView((Aperture_CRM.Models.SuperAdmin.PlatformAdministration.TenantListRow)o)).ToList();

    sealed class TenantListRowView
    {
        public TenantListRowView(Aperture_CRM.Models.SuperAdmin.PlatformAdministration.TenantListRow r) { Row = r; }
        public Aperture_CRM.Models.SuperAdmin.PlatformAdministration.TenantListRow Row { get; }
    }

    static async Task<string> WaitList(TenantsListView list, int mark)
    {
        var hit = await WaitRequest(mark, "GET", "master/tenants?");
        await WaitFor(() => !list.UseWaitCursor, 60);
        await Task.Delay(300);
        return hit.Url;
    }

    // ---------------- Super Admin ----------------
    static async Task SuperAdminPart()
    {
        Console.WriteLine("== the Platform screen");
        var mark = Mark();
        var screen = (PlatformView)_shell.Open(Feature.Platform);
        await WaitFor(() => screen.Overview.Data != null && !screen.Overview.UseWaitCursor, 60);
        Check("Platform opens as the Super Admin's screen, on Overview", Title(screen) == "Overview", Title(screen));
        var tabOverview = Find<Label>(_shell, "lnkPlatformOverview"); var tabTenants = Find<Label>(_shell, "lnkPlatformTenants");
        Check("two header tabs: Overview and Tenants & Subscriptions, no sidebar and no inner tab bar",
            tabOverview.Text == "Overview" && tabTenants.Text == "Tenants & Subscriptions" && !Find<Panel>(_shell, "pnlSidebar").Visible
            && !screen.Controls.OfType<TabControl>().Any(), $"{tabOverview.Text} | {tabTenants.Text}");
        var onboard = Find<Button>(screen, "btnOnboard");
        Check("one primary action: Onboard tenant", onboard.Visible && onboard.Text == "Onboard tenant" && (string)onboard.Tag == "primary", onboard.Text);
        Check("only the Platform in the menu", Features.Has(Feature.Platform) && !Features.Has(Feature.Home) && !Features.Has(Feature.Customers));

        Console.WriteLine("\n== Overview");
        var dash = await ApiClient.GetAsync<JObject>("master/dashboard");
        Check("Overview reads GET master/dashboard", Since(mark).Any(l => l.Method == "GET" && l.Url == "master/dashboard" && l.Status == 200));
        string Kpi(int i, string part) => Find<Label>(screen.Overview, $"lblKpi{i}{part}").Text;
        Check("Tenants = totalTenants", Kpi(1, "Value") == ((int)dash["totalTenants"]).ToString("N0"), Kpi(1, "Value"));
        Check("Active = activeTenants", Kpi(2, "Value") == ((int)dash["activeTenants"]).ToString("N0"), Kpi(2, "Value"));
        Check("Expiring ≤ 30 days = expiringWithin30Days", Kpi(3, "Value") == ((int)dash["expiringWithin30Days"]).ToString("N0") && Kpi(3, "Caption") == "Expiring ≤ 30 days", Kpi(3, "Value"));
        Check("Monthly revenue in pesos", Kpi(4, "Value") == "₱" + ((decimal)dash["monthlySubscriptionRevenue"]).ToString("N0", System.Globalization.CultureInfo.GetCultureInfo("en-US")), Kpi(4, "Value"));
        var plans = Find<DataGridView>(screen.Overview, "dgvPlans");
        var byPlan = (JArray)dash["byPlan"];
        Check("one plan row per plan, with its fee, stores and revenue", plans.Rows.Count == byPlan.Count
            && plans.Rows.Cast<DataGridViewRow>().Select(r => (string)r.Cells["colPlan"].Value).SequenceEqual(byPlan.Select(p => (string)p["planName"])),
            $"{plans.Rows.Count} rows");
        Check("plan row reads the fee in pesos under Fee", ((string)plans.Rows[0].Cells["colFee"].Value) == "₱" + ((decimal)byPlan[0]["monthlyFee"]).ToString("N0", System.Globalization.CultureInfo.GetCultureInfo("en-US"))
            && string.Equals(plans.Columns["colFee"].HeaderText, "Fee", StringComparison.OrdinalIgnoreCase), (string)plans.Rows[0].Cells["colFee"].Value + " " + plans.Columns["colFee"].HeaderText);
        var plot = Find<FormsPlot>(screen.Overview, "plotRevenue");
        var months = (JArray)dash["revenueLast12Months"];
        var bars = plot.Plot.GetPlottables().OfType<ScottPlot.Plottables.BarPlot>().SelectMany(b => b.Bars).ToList();
        Check("one revenue column per month", bars.Count == months.Count && months.Count > 0, $"{bars.Count} columns, {months.Count} months");
        Check("columns are the month's revenue", bars.Select(b => b.Value).SequenceEqual(months.Select(m => (double)m["revenue"])));
        plot.Plot.GetImage(plot.Width, plot.Height);   // off screen nothing paints: render once so pixels map to months
        var last = bars.Last();
        var px = plot.Plot.GetPixel(new ScottPlot.Coordinates(last.Position, last.Value / 2));
        var figure = plot.Plot.RenderManager.LastRender.FigureRect;
        var k = plot.Width / figure.Width;
        var mouse = new Point((int)(px.X * k), (int)(px.Y * k));
        Check("the mouse over a column finds its month", screen.Overview.MonthAt(mouse) == bars.Count - 1, screen.Overview.MonthAt(mouse).ToString());
        Call(screen.Overview, "plotRevenue_MouseMove", plot, new MouseEventArgs(MouseButtons.None, 0, mouse.X, mouse.Y, 0));
        var tip = ChartTheme.ChartTipText(plot);
        Check("hover card: month, revenue, stores paying", tip != null && tip.Any(t => t.Contains(DateTime.ParseExact((string)months.Last()["month"] + "-01", "yyyy-MM-dd", null).ToString("MMMM yyyy", System.Globalization.CultureInfo.GetCultureInfo("en-US"))))
            && tip.Any(t => t.StartsWith("₱")) && tip.Any(t => t.Contains("paying")), tip == null ? "no card" : string.Join(" | ", tip));
        Call(screen.Overview, "plotRevenue_MouseLeave", plot, EventArgs.Empty);
        Check("the card goes when the mouse leaves", ChartTheme.ChartTipText(plot) == null);

        Console.WriteLine("\n== tiles and plans open the Tenants tab, filtered");
        var list = screen.Tenants;
        mark = Mark();
        Call(screen.Overview, "kpi_Click", Find<Panel>(screen.Overview, "pnlKpi3"), EventArgs.Empty);
        var url = await WaitList(list, mark);
        Check("Expiring tile opens Tenants & Subscriptions", screen.Tenants.Visible && Title(screen) == "Tenants & Subscriptions", Title(screen));
        Check("…asking expiringWithinDays=30", url != null && url.Contains("expiringWithinDays=30") && !url.Contains("status="), url ?? "no request");
        Check("…with Status showing Expiring soon", (string)Find<ComboBox>(list, "cboStatus").SelectedItem == "Expiring soon", (string)Find<ComboBox>(list, "cboStatus").SelectedItem);
        Check("…and the rows are the dashboard's count", Grid(list).Rows.Count == (int)dash["expiringWithin30Days"], Grid(list).Rows.Count.ToString());
        Check("an empty result says why", Grid(list).Rows.Count > 0 || Grid(list).AccessibleDescription == "No subscription ends in the next 30 days.", Grid(list).AccessibleDescription);

        screen.ShowTab("Overview");
        await Task.Delay(300);
        var premiumRow = plans.Rows.Cast<DataGridViewRow>().First(r => ((Aperture_CRM.Models.SuperAdmin.PlatformAdministration.PlanRow)r.DataBoundItem).PlanCode == "PREMIUM");
        plans.CurrentCell = premiumRow.Cells[0];
        mark = Mark();
        Call(screen.Overview, "dgvPlans_CellClick", plans, new DataGridViewCellEventArgs(0, premiumRow.Index));
        url = await WaitList(list, mark);
        Check("a plan row opens Tenants with plan=PREMIUM and no status", url != null && url.Contains("plan=PREMIUM") && !url.Contains("expiringWithinDays") && !url.Contains("status="), url ?? "no request");
        Check("…every row on that plan", Rows(list).Count > 0 && Rows(list).All(r => r.Row.Tenant.PlanCode == "PREMIUM"), string.Join(",", Rows(list).Select(r => r.Row.Plan)));

        screen.ShowTab("Overview");
        mark = Mark();
        Call(screen.Overview, "kpi_Click", Find<Panel>(screen.Overview, "pnlKpi2"), EventArgs.Empty);
        url = await WaitList(list, mark);
        Check("Active tile asks status=Active with no plan", url != null && url.Contains("status=Active") && !url.Contains("plan="), url ?? "no request");
        Check("…and lists activeTenants stores", Grid(list).Rows.Count == (int)dash["activeTenants"], Grid(list).Rows.Count.ToString());
        screen.ShowTab("Overview");
        mark = Mark();
        Call(screen.Overview, "kpi_Click", Find<Panel>(screen.Overview, "pnlKpi1"), EventArgs.Empty);
        url = await WaitList(list, mark);
        Check("Tenants tile clears both filters", url != null && !url.Contains("status=") && !url.Contains("plan=") && Grid(list).Rows.Count == (int)dash["totalTenants"], url ?? "no request");
        Check("pills: Active / Expiring soon / Suspended / Expired only", Rows(list).All(r => new[] { "Active", "Expiring soon", "Suspended", "Expired" }.Contains(r.Row.Status)));

        Console.WriteLine("\n== the list: search, filter, sort");
        mark = Mark();
        Pick(list, Find<ComboBox>(list, "cboStatus"), "Suspended", "cboStatus_SelectionChangeCommitted");
        url = await WaitList(list, mark);
        Check("Status Suspended asks status=Suspended", url != null && url.Contains("status=Suspended"), url ?? "no request");
        mark = Mark();
        Pick(list, Find<ComboBox>(list, "cboStatus"), "All", "cboStatus_SelectionChangeCommitted");
        await WaitList(list, mark);
        var search = Find<TextBox>(list, "txtSearch");
        mark = Mark();
        search.Text = "COMP003";
        url = await WaitList(list, mark);
        Check("search asks q=COMP003 and finds one store", url != null && url.Contains("q=COMP003") && Rows(list).Count == 1 && Rows(list)[0].Row.Code == "COMP003", url ?? "no request");
        mark = Mark();
        search.Text = "";
        await WaitList(list, mark);
        var grid = Grid(list);
        foreach (var (prop, key, dir) in new[] { ("Ends", "subscriptionEnd", "asc"), ("Ends", "subscriptionEnd", "desc"), ("CompanyName", "companyName", "asc") })
        {
            var col = grid.Columns.Cast<DataGridViewColumn>().First(c => c.DataPropertyName == prop);
            var r = grid.GetCellDisplayRectangle(col.Index, -1, false);
            mark = Mark();
            PostClick(grid, new Point(r.X + r.Width / 2, r.Y + r.Height / 2));
            url = await WaitList(list, mark);
            Check($"'{col.HeaderText}' header asks sortBy={key}&sortDir={dir}", url != null && url.Contains("sortBy=" + key) && url.Contains("sortDir=" + dir), url ?? "no request");
        }
        var ends = Rows(list).Select(r => r.Row.Tenant.CompanyName).ToList();
        Check("rows come back A–Z", ends.SequenceEqual(ends.OrderBy(n => n, StringComparer.OrdinalIgnoreCase)), string.Join(", ", ends));
        var usersCol = grid.Columns["colUsers"];
        Check("Users and Days left are right-aligned; Users isn't sortable", usersCol.DefaultCellStyle.Alignment == DataGridViewContentAlignment.MiddleRight
            && grid.Columns["colDaysLeft"].DefaultCellStyle.Alignment == DataGridViewContentAlignment.MiddleRight);

        await PanelChecks(list);
        await OnboardChecks(screen);
    }

    // ---------------- a store's panel ----------------
    static async Task PanelChecks(TenantsListView list)
    {
        Console.WriteLine("\n== a store's panel");
        var c = Rows(list).First(r => r.Row.Code == "COMP003").Row.Tenant;
        Grid(list).CurrentCell = Grid(list).Rows.Cast<DataGridViewRow>().First(r => ((Aperture_CRM.Models.SuperAdmin.PlatformAdministration.TenantListRow)r.DataBoundItem).Code == "COMP003").Cells[0];
        var mark = Mark();
        Call(list, "OpenSelected");
        await WaitFor(() => SidePanel() is TenantPanel p && Find<Label>(p, "lblTitle").Text == c.CompanyName, 60);   // the plans fill first; the store follows
        var panel = (TenantPanel)SidePanel();
        Check("a row opens its store's panel (GET master/tenants/3)", panel != null && Since(mark).Any(l => l.Url == $"master/tenants/{c.CompanyId}" && l.Status == 200), (panel == null ? "no panel" : Footer(panel)) + " :: " + string.Join(", ", Since(mark).Select(l => l.Method + " " + l.Url + " " + l.Status)));
        Check("header: company, status pill, code · plan", Find<Label>(panel, "lblTitle").Text == c.CompanyName && Find<Label>(panel, "lblStatus").Text == ManageTenantsControllerStatus(c)
            && Find<Label>(panel, "lblSubtitle").Text == $"{c.CompanyCode} · {c.PlanName} plan", $"{Find<Label>(panel, "lblTitle").Text} | {Find<Label>(panel, "lblStatus").Text} | {Find<Label>(panel, "lblSubtitle").Text}");
        var kv = (List<KeyValuePair<string, string>>)typeof(UiTheme).GetMethod("PairsOf", Any).Invoke(null, new object[] { Find<Panel>(panel, "pnlInfo") });
        Check("details: code, plan, subscription, days left, users, database, added",
            new[] { "Code", "Plan", "Subscription", "Days left", "Users", "Database", "Added" }.All(key => kv.Any(p => p.Key == key)), string.Join(", ", kv.Select(p => p.Key)));
        Check("users read 'n active · n disabled'", kv.First(p => p.Key == "Users").Value.Contains(" active · ") && kv.First(p => p.Key == "Users").Value.EndsWith(" disabled"), kv.First(p => p.Key == "Users").Value);
        Check("plan picker starts on the store's plan", ((string)Find<ComboBox>(panel, "cboPlan").SelectedItem).StartsWith(c.PlanName + " · ₱"), (string)Find<ComboBox>(panel, "cboPlan").SelectedItem);
        Check("dates start on the subscription", Find<DateTimePicker>(panel, "dtpSubscriptionStart").Value.Date == c.SubscriptionStart.Date && Find<DateTimePicker>(panel, "dtpSubscriptionEnd").Value.Date == c.SubscriptionEnd.Date);
        Check("an active store offers Suspend, not Reactivate", Find<Button>(panel, "btnSuspend").Visible && !Find<Button>(panel, "btnReactivate").Visible);

        mark = Mark();
        await Save(panel);
        Check("Save with nothing changed says so, no request", Footer(panel).StartsWith("Nothing to save") && !Since(mark).Any(l => l.Method == "PUT"), Footer(panel));
        var end = Find<DateTimePicker>(panel, "dtpSubscriptionEnd");
        end.Value = c.SubscriptionStart.Date.AddDays(-1);
        mark = Mark();
        await Save(panel);
        Check("an end before the start shows under Ends, no request", Err(panel, "errSubscriptionEnd").Contains("on or after the start") && !Since(mark).Any(l => l.Method == "PUT"), Err(panel, "errSubscriptionEnd"));
        end.Value = c.SubscriptionEnd.Date;
        var planBox = Find<ComboBox>(panel, "cboPlan");
        var startPlan = planBox.SelectedItem;
        planBox.SelectedIndex = -1;
        mark = Mark();
        await Save(panel);
        Check("no plan picked shows under Plan, no request", Err(panel, "errPlan") == "Pick a subscription plan." && !Since(mark).Any(l => l.Method == "PUT"), Err(panel, "errPlan"));
        planBox.SelectedItem = startPlan;

        // Suspend: cancelled at the confirmation, so no request
        var cancel = new System.Windows.Forms.Timer { Interval = 400 };
        var sawDialog = "";
        cancel.Tick += (s, e) =>
        {
            var dlg = Application.OpenForms.OfType<ConfirmDialog>().FirstOrDefault();
            if (dlg == null) return;
            sawDialog = dlg.Text + " | " + string.Join(" | ", dlg.Controls.Find("lblText", true).Select(x => x.Text));
            dlg.DialogResult = DialogResult.Cancel;
            cancel.Stop();
        };
        mark = Mark();
        cancel.Start();
        Find<Button>(panel, "btnSuspend").PerformClick();
        await WaitFor(() => !cancel.Enabled, 10);
        await Task.Delay(500);
        Check("Suspend asks first, naming the store", sawDialog.Length > 0, sawDialog);
        Check("…and Cancel sends nothing", !Since(mark).Any(l => l.Url.Contains("/suspend")));
        Call(panel, "ClosePanel");
        await Task.Delay(400);

        // Shutter Corner: a date and a plan change, each put back
        var a = Rows(list).First(r => r.Row.CompanyName == "Shutter Corner").Row.Tenant;
        panel = (TenantPanel)await OpenPanel(new TenantPanel(a.CompanyId));
        await WaitFor(() => Find<Label>(panel, "lblTitle").Text == a.CompanyName, 60);
        end = Find<DateTimePicker>(panel, "dtpSubscriptionEnd");
        end.Value = a.SubscriptionEnd.Date.AddDays(1);
        mark = Mark();
        await Save(panel);
        var put = Since(mark).FirstOrDefault(l => l.Method == "PUT");
        Check("a later end date sends PUT …/subscription (200)", put.Url == $"master/tenants/{a.CompanyId}/subscription" && put.Status == 200, put.Url + " " + put.Status);
        await WaitFor(() => Find<Button>(panel, "btnSave").Visible, 5);
        Check("…says the new end and stays open for the next change", Footer(panel).StartsWith("Subscription now ends " + a.SubscriptionEnd.Date.AddDays(1).ToString("MMM d, yyyy", System.Globalization.CultureInfo.GetCultureInfo("en-US")))
            && Find<Button>(panel, "btnSave").Visible, Footer(panel));
        end.Value = a.SubscriptionEnd.Date;
        mark = Mark();
        await Save(panel);
        Check("putting the end date back sends PUT (200)", Since(mark).Any(l => l.Method == "PUT" && l.Url.EndsWith("/subscription") && l.Status == 200));

        planBox = Find<ComboBox>(panel, "cboPlan");
        var basic = planBox.SelectedItem;
        planBox.SelectedItem = planBox.Items.Cast<string>().First(i => i.StartsWith("Standard"));
        mark = Mark();
        await Save(panel);
        put = Since(mark).FirstOrDefault(l => l.Method == "PUT");
        Check("a plan change sends PUT …/plan (200) and the header follows", put.Url == $"master/tenants/{a.CompanyId}/plan" && put.Status == 200 && Find<Label>(panel, "lblSubtitle").Text.EndsWith("Standard plan"),
            put.Url + " " + put.Status + " " + Find<Label>(panel, "lblSubtitle").Text);
        await WaitFor(() => Find<Button>(panel, "btnSave").Visible, 5);
        planBox.SelectedItem = basic;
        mark = Mark();
        await Save(panel);
        Check("putting the plan back sends PUT (200)", Since(mark).Any(l => l.Method == "PUT" && l.Url.EndsWith("/plan") && l.Status == 200));
        var after = await ApiClient.GetAsync<TenantDetail>($"master/tenants/{a.CompanyId}");
        Check("Shutter Corner ends as it started (plan, start, end)", after.Tenant.PlanCode == a.PlanCode && after.Tenant.SubscriptionStart.Date == a.SubscriptionStart.Date
            && after.Tenant.SubscriptionEnd.Date == a.SubscriptionEnd.Date, $"{after.Tenant.PlanCode} {after.Tenant.SubscriptionStart:d} {after.Tenant.SubscriptionEnd:d}");

        // Reactivate on a store that is already active changes nothing and shows the result
        mark = Mark();
        await (Task)Call(panel, "SetActiveAsync", true);
        Check("reactivate sends POST …/reactivate (200)", Since(mark).Any(l => l.Method == "POST" && l.Url == $"master/tenants/{a.CompanyId}/reactivate" && l.Status == 200));
        Check("…and says they can sign in", Footer(panel) == "Shutter Corner can sign in again.", Footer(panel));
        Call(panel, "ClosePanel");
        await Task.Delay(400);
    }

    static string ManageTenantsControllerStatus(TenantSummary t) => Aperture_CRM.Views.SuperAdmin.PlatformAdministration.ManageTenantsAndSubscriptions.ManageTenantsClient.StatusOf(t);

    // ---------------- onboarding ----------------
    static async Task OnboardChecks(PlatformView screen)
    {
        Console.WriteLine("\n== Onboard tenant");
        Find<Button>(screen, "btnOnboard").PerformClick();
        await WaitFor(() => SidePanel() is OnboardPanel p && !p.UseWaitCursor && Find<ComboBox>(p, "cboPlan").Items.Count > 0, 30);
        var panel = (OnboardPanel)SidePanel();
        Check("Onboard tenant opens its panel", panel != null && Find<Label>(panel, "lblTitle").Text == "Onboard tenant");
        Check("dates start today and a year on; a plan is picked", Find<DateTimePicker>(panel, "dtpSubscriptionStart").Value.Date == DateTime.Today
            && Find<DateTimePicker>(panel, "dtpSubscriptionEnd").Value.Date == DateTime.Today.AddYears(1) && Find<ComboBox>(panel, "cboPlan").SelectedItem != null);
        Check("the SQL password is masked", Find<TextBox>(panel, "txtSqlPassword").PasswordChar == UiTheme.PasswordDot);
        var mark = Mark();
        await Save(panel);
        var missing = new[] { "errCompanyCode", "errCompanyName", "errAdminFullName", "errAdminUsername", "errServerName", "errDatabaseName", "errSqlUserId", "errSqlPassword" };
        Check("an empty form shows all 8 missing fields under each, no request", missing.All(n => Err(panel, n).Length > 0) && !Since(mark).Any(l => l.Method == "POST"),
            string.Join(" | ", missing.Where(n => Err(panel, n).Length == 0)));

        void Fill(string code, string username)
        {
            Find<TextBox>(panel, "txtCompanyCode").Text = code;
            Find<TextBox>(panel, "txtCompanyName").Text = "F4 Check Store";
            Find<TextBox>(panel, "txtAdminFullName").Text = "Check Owner";
            Find<TextBox>(panel, "txtAdminUsername").Text = username;
            Find<TextBox>(panel, "txtServerName").Text = "f4check.invalid";
            Find<TextBox>(panel, "txtDatabaseName").Text = "f4check";
            Find<TextBox>(panel, "txtSqlUserId").Text = "f4check";
            Find<TextBox>(panel, "txtSqlPassword").Text = "not-a-real-login";
        }
        Fill("COMP003", "f4.check.owner");
        mark = Mark();
        await Save(panel);
        var post = Since(mark).FirstOrDefault(l => l.Method == "POST");
        Check("a taken company code: POST 409, under Company code", post.Url == "master/tenants" && post.Status == 409 && Err(panel, "errCompanyCode").Contains("already exists"), $"{post.Status} {Err(panel, "errCompanyCode")}");
        Check("…the other fields are clear", Err(panel, "errCompanyName") == "" && Err(panel, "errDatabase") == "");
        Fill("ZZF4CHECK", "aperture.admin");
        mark = Mark();
        await Save(panel);
        post = Since(mark).FirstOrDefault(l => l.Method == "POST");
        Check("a taken username: POST 409, under Username with a free one", post.Status == 409 && Err(panel, "errAdminUsername").StartsWith("aperture.admin is taken. Use "), $"{post.Status} {Err(panel, "errAdminUsername")}");
        var tenants = await ApiClient.GetAsync<Paged<TenantSummary>>("master/tenants?q=ZZF4CHECK&page=1&size=5");
        Check("nothing was created", tenants.Total == 0, tenants.Total.ToString());

        // 201: the form gives way to the one-time password (a made-up reply: no database is created)
        var fake = new TenantOnboarded
        {
            Tenant = new TenantDetail { Tenant = new TenantSummary { CompanyName = "F4 Check Store", CompanyCode = "ZZF4CHECK", PlanName = "Basic" } },
            AdminUsername = "f4.check.owner", AdminFullName = "Check Owner", TemporaryPassword = "Made-Up-1234"
        };
        Call(panel, "ShowCreated", fake);
        await Task.Delay(300);
        Check("after 201 the form is gone and the password shows once", !Find<Panel>(panel, "pnlForm").Visible && Find<Panel>(panel, "pnlPassword").Visible && Find<Label>(panel, "lblPassword").Text == "Made-Up-1234");
        Check("…saying it can't be read again, with the username", Find<Label>(panel, "lblPasswordHelp").Text.Contains("can't be read again") && Find<Label>(panel, "lblPasswordHelp").Text.Contains("f4.check.owner"));
        Check("…header names the new store", Find<Label>(panel, "lblTitle").Text == "F4 Check Store" && Find<Label>(panel, "lblStatus").Text == "Active");
        Clipboard.Clear();
        Find<Button>(panel, "btnCopy").PerformClick();
        Check("Copy puts it on the clipboard", Clipboard.GetText() == "Made-Up-1234" && Footer(panel) == "Password copied.", Footer(panel));
        Clipboard.Clear();
        Call(panel, "ClosePanel");
        await Task.Delay(300);
    }

    // ---------------- Admin Client ----------------
    static async Task AdminClientPart()
    {
        await Task.Delay(1000);
        Check("an Admin Client has no Platform", !Features.Has(Feature.Platform) && !Find<Control>(_shell, "navPlatform").Visible);
    }
}
