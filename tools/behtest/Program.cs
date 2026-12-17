using System.Collections.Generic;
using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using Newtonsoft.Json.Linq;
using Aperture_CRM.Services;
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
using Aperture_CRM.Views.Shared.CustomerManagement.LogCustomerInteraction;

// Off-screen behavior checks for the UI Guide's shared behaviors (search, chips, pager, pickers).
// The shell is placed at -6000,-6000: nothing appears on the visible desktop.
static class Program
{
    const BindingFlags Any = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;
    static int _fails;

    [STAThread]
    static void Main(string[] args)
    {
        var user = args.Length > 0 ? args[0] : "staff";
        UiTheme.LoadFonts();
        var h = new HttpClient { BaseAddress = new Uri("https://localhost:7199/"), Timeout = TimeSpan.FromSeconds(100) };
        h.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        typeof(ApiClient).GetField("Http", Any).SetValue(null, h);
        var seed = JObject.Parse(File.ReadAllText(@"C:\Users\User\Desktop\IT13 Visual Programming\03 Source Code\Aperture CRM\Aperture.api\appsettings.Development.json"))
            ["SeedUsers"].First(u => (string)u["Username"] == user);
        var login = ApiClient.PostAsync<LoginResponse>("auth/login",
            new LoginRequest { Username = user, Password = (string)seed["Password"] }).GetAwaiter().GetResult();
        Session.Start(login);
        ViewBase.ErrorSink = m => Console.WriteLine("  API ERROR: " + m);
        Console.WriteLine($"Inter loaded: {UiTheme.InterLoaded}; signed in as {user}");

        var shell = new MainShellForm
        {
            StartPosition = FormStartPosition.Manual, Location = new System.Drawing.Point(-6000, -6000),
            Size = new System.Drawing.Size(1600, 900), ShowInTaskbar = false, WindowState = FormWindowState.Normal
        };
        Console.WriteLine("  sync context after shell created: " + (SynchronizationContext.Current?.GetType().Name ?? "null"));
        shell.Shown += async (o, e) =>
        {
            try { await RunChecks(shell); }
            catch (Exception ex) { _fails++; Console.WriteLine("CRASH " + ex); }
            shell.Close();
        };
        Application.Run(shell);
        Console.WriteLine(_fails == 0 ? "ALL PASSED" : $"{_fails} FAILED");
    }

    static async Task RunChecks(MainShellForm shell)
    {
        await Settle();
        Console.WriteLine("  sync context in checks: " + (SynchronizationContext.Current?.GetType().Name ?? "null"));

        // ---------------- Customers ----------------
        var v = shell.Open(Feature.Customers); await Settle();
        var host = (IListHost)v;
        int total0 = v.Total;
        Check("customers load", total0 > 0, $"total={total0}; {Pager(v)}");
        var box = Find<TextBox>(v, c => UiTheme.RoleOf(c) == "search");
        box.Text = "be"; await Pump(120);
        Check("debounce: nothing sent before 250 ms", v.Query == "", $"query after 120 ms='{v.Query}'");
        await Settle();
        Check("live search resets to page 1", v.Query == "be" && v.Total < total0 && v.Page == 1, $"query='{v.Query}' total={v.Total}");
        Check("search shown as a chip", Chips(v).Contains("Search:") && Chips(v).Contains("Clear all"), Chips(v));
        Console.WriteLine("  sync context before probe: " + (SynchronizationContext.Current?.GetType().Name ?? "null") + " thread " + Thread.CurrentThread.ManagedThreadId);
        var probe = v.RefreshAsync();
        try { await probe; } catch { }
        Console.WriteLine("  probe refresh: " + (probe.Exception?.GetBaseException().ToString() ?? "no exception"));
        host.OnRemoveFilter("__search"); await Settle();
        Check("removing the search chip clears the box", box.Text == "" && v.Query == "" && v.Total == total0, $"box='{box.Text}' total={v.Total} chips={Chips(v)}");
        var seg = Find<ComboBox>(v, c => c.Name == "cboStatus");
        seg.SelectedItem = "Contact"; Invoke(v, "cboStatus_SelectionChangeCommitted", seg); await Settle();
        Check("status filter adds a chip", v.Total < total0 && Chips(v).Contains("Contact"), $"total={v.Total} chips={Chips(v)}");
        box.Text = "a"; await Settle();
        Check("search and filter combine", Chips(v).Contains("Search") && Chips(v).Contains("Contact"), $"total={v.Total} chips={Chips(v)}");
        host.OnClearFilters(); await Settle();
        Check("Clear all resets search, filter and dropdown", v.Total == total0 && box.Text == "" && seg.SelectedIndex == 0 && Chips(v) == "(none)", $"total={v.Total} status={seg.SelectedItem}");
        box.Text = "zzzzzz"; await Settle();
        var grid = Find<DataGridView>(v, c => true);
        Check("no match: empty state and hidden pager", v.Total == 0 && grid.AccessibleDescription.StartsWith("No one matches") && !OwnVisible(PagerPanel(v)), $"empty='{grid.AccessibleDescription}'");
        typeof(Control).GetMethod("OnKeyDown", Any).Invoke(box, new object[] { new KeyEventArgs(Keys.Escape) }); await Settle();
        Check("Esc clears the search and reloads", box.Text == "" && v.Total == total0, $"total={v.Total}");

        // ---------------- Transactions: pager states, date filter, kept state ----------------
        var t = shell.Open(Feature.Transactions); await Settle();
        var th = (IListHost)t;
        th.OnClearFilters(); await Settle();   // Sales opens on "This month"; the pager checks need every receipt
        Check("page 1: Previous disabled", Pager(t).Contains("prev=False"), Pager(t));
        th.OnPage(5); await Settle();
        Check("middle page shows gaps both sides", t.Page == 5 && Pager(t).Contains("1 … 4 5 6 …"), Pager(t));
        var last = (int)Math.Ceiling(t.Total / (double)t.PageSize);
        th.OnPage(last); await Settle();
        Check("last page: Next disabled", Pager(t).Contains("next=False"), Pager(t));
        th.OnPageSize(100); await Settle();
        Check("page size 100 goes back to page 1", t.Page == 1 && t.PageSize == 100, Pager(t));
        th.OnPageSize(25); await Settle();
        var period = Find<ComboBox>(t, c => c.Name == "cboPeriod");
        period.SelectedItem = "This month"; Invoke(t, "cboPeriod_SelectionChangeCommitted", period); await Settle();
        Check("date filter (This month)", Chips(t).Contains("Period: This month") && t.Total > 0, $"total={t.Total} chips={Chips(t)}");
        shell.Open(Feature.Customers); await Pump(500); shell.Open(Feature.Transactions); await Pump(500);
        Check("state kept when switching views", Chips(t).Contains("Period: This month"), Chips(t));

        // ---------------- Interactions: status filter; the Log interaction panel's customer picker ----------------
        var i = shell.Open(Feature.Interactions); await Settle();
        var st = Find<ComboBox>(i, c => c.Name == "cboStatus");
        st.SelectedItem = "Waiting for stock"; Invoke(i, "cboStatus_SelectionChangeCommitted", st); await Settle();
        Check("status filter", Chips(i).Contains("Status: Waiting for stock"), $"total={i.Total} chips={Chips(i)}");
        // U4: with Follow-ups on, Interactions is a Follow-ups tab whose own header (and btnLog) is hidden; the
        // visible button is then Follow-ups' btnLogInteraction. PerformClick does nothing on a hidden button.
        (Find<Button>(i, c => c.Name == "btnLog" && c.Visible) ?? Find<Button>(shell, c => c.Name == "btnLogInteraction" && c.Visible))
            .PerformClick(); await Settle();
        var panel = shell.Controls.Find("pnlContent", true)[0].Controls.OfType<Aperture_CRM.Views.Shared.CustomerManagement.LogCustomerInteraction.LogInteractionPanel>().First();
        var picker = Find<ComboBox>(panel, c => c.Name == "cboCustomer");
        var pickers = typeof(SearchPicker).GetField("Pickers", Any).GetValue(null);
        var lookup = new object[] { picker, null };
        pickers.GetType().GetMethod("TryGetValue").Invoke(pickers, lookup);
        // The term must match a customer in whichever tenant the run signs in to (COMP001 has "bea", COMP002 others).
        foreach (var term in new[] { "bea", "ana", "mar", "jo" })
        {
            await (Task)typeof(SearchPicker).GetMethod("RefreshPickerAsync", Any).Invoke(null, new object[] { picker, lookup[1], term, false });
            if (picker.Items.Count >= 2) break;
        }
        var items = picker.Items.Cast<object>().Select(o => o.ToString()).ToList();
        Check("customer picker: name · phone, then + Add contact",
            items.Count >= 2 && items.Last().StartsWith("Add contact") && items[0].Contains(" · "), string.Join(" || ", items));
        picker.SelectedIndex = picker.Items.Count - 1;
        Check("the add-new row is never a picked customer", SearchPicker.Picked(picker) == null, "Picked() = null");

    }

    static Task Pump(int ms) => Task.Delay(ms);   // continues on the UI thread (WindowsFormsSynchronizationContext)

    /// <summary>
    /// Waits for every open list to finish loading (no wait cursor, no "Loading…"/"Searching…") for 0.6 s in a row,
    /// instead of a fixed sleep; the cloud database's latency varies too much for fixed waits. Gives up after 90 s.
    /// </summary>
    static IEnumerable<T> All<T>(Control root) where T : Control
    {
        foreach (Control c in root.Controls)
        {
            if (c is T t) yield return t;
            foreach (var d in All<T>(c)) yield return d;
        }
    }

    static async Task Settle()
    {
        await Task.Delay(500);   // past the 250 ms search debounce
        var calm = 0;
        var until = DateTime.Now.AddSeconds(90);
        while (calm < 3 && DateTime.Now < until)
        {
            var busy = Application.OpenForms.Cast<Form>().SelectMany(f => All<Control>(f))
                .Any(c => c is Aperture_CRM.Views.Shared.Base.ViewBase vb && vb.Visible && (vb.UseWaitCursor
                    || All<Label>(vb).Any(l => l.Name == "lblCount" && (l.Text.EndsWith("…") || l.Text.EndsWith("...")))));
            calm = busy ? 0 : calm + 1;
            await Task.Delay(200);
        }
    }

    static void Check(string name, bool ok, string detail)
    {
        if (!ok) _fails++;
        Console.WriteLine($"{(ok ? "PASS" : "FAIL")}  {name}  -- {detail}");
    }

    static void Invoke(object o, string method, object sender) => o.GetType().GetMethod(method, Any).Invoke(o, new[] { sender, EventArgs.Empty });

    static T Find<T>(Control root, Func<T, bool> match) where T : Control
    {
        foreach (Control c in root.Controls)
        {
            if (c is T t && match(t)) return t;
            var f = Find(c, match);
            if (f != null) return f;
        }
        return null;
    }

    // Visible reads false when a parent is hidden; the control's own flag is what the code set.
    static bool OwnVisible(Control c) => (bool)typeof(Control).GetMethod("GetState", Any).Invoke(c, new object[] { 2 });

    static FlowLayoutPanel PagerPanel(Control v) => Find<FlowLayoutPanel>(v, c => UiTheme.RoleOf(c) == "pager");

    static string Chips(Control v)
    {
        var f = Find<FlowLayoutPanel>(v, c => UiTheme.RoleOf(c) == "filter-chips");
        return !OwnVisible(f) || f.Controls.Count == 0 ? "(none)" : string.Join(" | ", f.Controls.Cast<Control>().Select(c => c.Text));
    }

    static string Pager(Control v)
    {
        var p = PagerPanel(v);
        var pills = string.Join(" ", p.Controls.Cast<Control>().Where(c => c.Name == "pagerPill").Select(c => c.Text));
        return $"info='{p.Controls["pagerInfo"].Text}' pills=[{pills}] prev={p.Controls["pagerPrev"].Enabled} next={p.Controls["pagerNext"].Enabled}";
    }
}
