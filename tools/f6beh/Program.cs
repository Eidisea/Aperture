using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Reflection;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using Newtonsoft.Json.Linq;
using Aperture_CRM.Models;
using Aperture_CRM.Models.Rows;
using Aperture_CRM.Services;
using Aperture_CRM.Themes;
using Aperture_CRM.Views.View_BI_Dashboard;
using Aperture_CRM.Views.Shared;
using Aperture_CRM.Views.Shared.Base;

// Frontend pass F6 checks, text only, against a test API on 7199, read-only. Every request is logged.
// Done when: each of the 7 dashboard tiles opens its list with the handoff's filters (customers segment=New,Active; repeatFrom/To;
// interactions type=Inquiry status=Converted from/to; type=Complaint from/to sorted open first; type=Feedback from/to rating asc;
// risk segment=At risk; retention actions outcomeFrom/To for everyone) and the list's total equals the tile's count (numerator
// or denominator, as the count pairs say); each shows removable chips; a tile click (not only the method) opens it; opening a tile
// again starts the list over (an earlier filter or search is gone); tiles show a hand and "Click to see …" in their tooltip; a
// period KPI whose earlier base is under 30 shows "n = <base>" in grey with no arrow, and Change() reads the four cases right.
static class Program
{
    const BindingFlags Any = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;
    static int _fails, _passes;
    static MainShellForm _shell;
    static readonly List<(string Method, string Url, int Status)> Log = new List<(string, string, int)>();

    sealed class LogHandler : DelegatingHandler
    {
        public LogHandler() : base(new HttpClientHandler()) { }
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            var response = await base.SendAsync(request, ct);
            lock (Log) Log.Add((request.Method.Method, Uri.UnescapeDataString(request.RequestUri.PathAndQuery.TrimStart('/')), (int)response.StatusCode));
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
    static T Find<T>(Control root, string name) where T : Control => root.Controls.Find(name, true).OfType<T>().FirstOrDefault();
    static object Call(object target, string method, params object[] args) => target.GetType().GetMethod(method, Any).Invoke(target, args);
    static List<string> Chips(ViewBase v) =>
        ((System.Collections.IDictionary)typeof(ViewBase).GetField("_filters", Any).GetValue(v)).Values.Cast<object>()
            .Select(kv => (string)kv.GetType().GetProperty("Key").GetValue(kv)).ToList();

    [STAThread]
    static void Main(string[] args)
    {
        Console.OutputEncoding = Encoding.UTF8;
        UiTheme.LoadFonts();
        var h = new HttpClient(new LogHandler()) { BaseAddress = new Uri("https://localhost:7199/"), Timeout = TimeSpan.FromSeconds(300) };
        h.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        typeof(ApiClient).GetField("Http", Any).SetValue(null, h);
        ChangeCases();
        RunAs("aperture.admin", Part);
        RunAs("manager.itpark", Part);
        RunAs("manager2", Part);
        Console.WriteLine($"\n{_passes}/{_passes + _fails} passed");
    }

    static void ChangeCases()
    {
        BiKpi K(decimal? v, decimal? p, bool today = false, int? b = null, bool shown = true) =>
            new BiKpi { Name = "x", Unit = "percent", Value = v, Previous = p, AsOfToday = today, PreviousBase = b, ChangeShown = shown };
        Check("Change: as of today", ViewBiDashboardView.Change(K(10, null, true)) == "as of today");
        Check("Change: a shown change has its arrow", ViewBiDashboardView.Change(K(41.4m, 30m, b: 40)) == "▲ 11.4 pts", ViewBiDashboardView.Change(K(41.4m, 30m, b: 40)));
        Check("Change: base under 30 reads n = 23, no arrow", ViewBiDashboardView.Change(K(41.4m, null, b: 23, shown: false)) == "n = 23");
        Check("Change: no data this period wins", ViewBiDashboardView.Change(K(null, null, b: 23, shown: false)) == "no data in this period");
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

    static async Task<ViewBiDashboardView> Dashboard()
    {
        var dash = (ViewBiDashboardView)_shell.Open(Feature.BusinessIntelligence);
        await WaitFor(() => dash.Data != null && !dash.UseWaitCursor, 90);
        return dash;
    }

    /// <summary>Opens a tile's list and waits for its first page.</summary>
    static async Task<(ViewBase List, string Url)> Open(ViewBiDashboardView dash, string kpi, string path, bool click = false)
    {
        var mark = Mark();
        ViewBase list;
        if (click)
        {
            var i = dash.Data.Kpis.FindIndex(k => k.Name == kpi);
            var tile = Find<Panel>(dash, "pnlKpi" + (i + 1));
            Call(dash, "kpi_Click", tile.Controls[1], EventArgs.Empty);   // the value label, as a click on the number
            await Task.Delay(500);
            list = null;
        }
        else list = dash.OpenKpi(kpi);
        (string, string, int) hit = default;
        await WaitFor(() => { hit = Since(mark).LastOrDefault(l => l.Method == "GET" && l.Url.StartsWith(path)); return hit.Item2 != null; }, 60);
        await Task.Delay(800);
        if (list != null) await WaitFor(() => !list.UseWaitCursor, 30);
        return (list, hit.Item2 ?? "");
    }

    static async Task Part()
    {
        var dash = await Dashboard();
        var d = dash.Data;
        Check("the dashboard loads 7 tiles", d?.Kpis.Count == 7, $"{d?.Kpis.Count}");
        if (d == null || d.Kpis.Count < 7) return;
        var from = d.From.ToString("yyyy-MM-dd");
        var to = d.To.ToString("yyyy-MM-dd");
        Console.WriteLine($"period {from} to {to}");
        BiKpi K(string n) => d.Kpis.First(k => k.Name == n);

        if (!ViewBiDashboardView.CanOpen("Active customers"))
        {
            // an Admin Client has the dashboard but not the lists: the tiles stay plain and a click opens nothing
            var tipA = (ToolTip)typeof(ViewBiDashboardView).GetField("ttKpi", Any).GetValue(dash);
            var plain = Enumerable.Range(1, 7).Select(i => Find<Panel>(dash, "pnlKpi" + i)).ToList();
            Check("no lists for this role: tiles have no hand and no 'Click to see'", plain.All(t => t.Cursor != Cursors.Hand && !tipA.GetToolTip(t).Contains("Click to see")),
                string.Join(" | ", plain.Select(t => tipA.GetToolTip(t))));
            var m = Mark();
            Call(dash, "kpi_Click", plain[0].Controls[1], EventArgs.Empty);
            await Task.Delay(1500);
            Check("no lists for this role: a tile click opens nothing", dash.Visible && dash.OpenKpi("Active customers") == null
                && !Since(m).Any(l => l.Url.StartsWith("tenant/customers") || l.Url.StartsWith("tenant/interactions") || l.Url.StartsWith("tenant/risk")), string.Join(", ", Since(m).Select(l => l.Url)));
            foreach (var k in d.Kpis.Where(ViewBiDashboardView.SmallBase))
                Check($"tile {k.Name}: earlier base {k.PreviousBase} < 30 shows n = …", Find<Label>(dash, $"lblKpi{d.Kpis.IndexOf(k) + 1}Change").Text == $"n = {k.PreviousBase:N0}");
            return;
        }

        // tiles: a hand, a tooltip that says what a click shows, the small-base text
        var tip = (ToolTip)typeof(ViewBiDashboardView).GetField("ttKpi", Any).GetValue(dash);
        for (var i = 0; i < 7; i++)
        {
            var tile = Find<Panel>(dash, "pnlKpi" + (i + 1));
            var k = d.Kpis[i];
            Check($"tile {k.Name}: hand cursor and 'Click to see' tooltip", tile.Cursor == Cursors.Hand && tile.Controls.Cast<Control>().All(c => c.Cursor == Cursors.Hand)
                && tip.GetToolTip(tile).Contains("Click to see " + ViewBiDashboardView.ListName(k.Name)), tip.GetToolTip(tile));
            var change = Find<Label>(dash, $"lblKpi{i + 1}Change");
            if (ViewBiDashboardView.SmallBase(k))
                Check($"tile {k.Name}: earlier base {k.PreviousBase} < 30 shows n = …, grey, no arrow",
                    change.Text == $"n = {k.PreviousBase:N0}" && change.ForeColor == Tokens.Muted && tip.GetToolTip(tile).Contains("too few to compare"), $"{change.Text} {change.ForeColor}");
            Console.WriteLine($"  {k.Name}: value {k.Value} num {k.Numerator} den {k.Denominator} prevBase {k.PreviousBase} shown {k.ChangeShown} → '{change.Text}'");
        }

        // 1 Active customers → customers?segment=New,Active, total = the value
        var (list, url) = await Open(dash, "Active customers", "tenant/customers?");
        Check("Active customers: segment=New,Active", url.Contains("segment=New,Active"), url);
        Check("Active customers: total = the tile", list.Total == K("Active customers").Numerator, $"{list.Total} vs {K("Active customers").Numerator}");
        Check("Active customers: chip Segment: New or Active", Chips(list).Contains("Segment: New or Active"), string.Join(" | ", Chips(list)));

        // 2 Repeat customer rate → customers?repeatFrom&repeatTo, total = the numerator (repeat buyers)
        dash = await Dashboard();
        (list, url) = await Open(dash, "Repeat customer rate", "tenant/customers?");
        Check("Repeat: repeatFrom/repeatTo = the period, no segment", url.Contains("repeatFrom=" + from) && url.Contains("repeatTo=" + to) && !url.Contains("segment="), url);
        Check("Repeat: total = repeat buyers", list.Total == K("Repeat customer rate").Numerator, $"{list.Total} vs {K("Repeat customer rate").Numerator}");
        Check("Repeat: one chip, the period", Chips(list).Count == 1 && Chips(list)[0] == "Repeat buyers: " + Formats.Period(d.From, d.To), string.Join(" | ", Chips(list)));

        // 3 Inquiry conversion → Converted inquiries in the period = the numerator; by a real tile click
        dash = await Dashboard();
        (list, url) = await Open(dash, "Inquiry conversion", "tenant/interactions?", click: true);
        Check("Inquiry conversion (tile click): type=Inquiry status=Converted from/to", url.Contains("type=Inquiry") && url.Contains("status=Converted")
            && url.Contains("from=" + from) && url.Contains("to=" + to), url);
        var log = (Aperture_CRM.Views.Log_Customer_Interaction.LogCustomerInteractionView)_shell.Controls.Find("pnlContent", true).First().Controls
            .OfType<Aperture_CRM.Views.Log_Customer_Interaction.LogCustomerInteractionView>().FirstOrDefault();
        if (log != null)
        {
            await WaitFor(() => !log.UseWaitCursor, 30);
            Check("Inquiry conversion: total = converted", log.Total == K("Inquiry conversion").Numerator, $"{log.Total} vs {K("Inquiry conversion").Numerator}");
            Check("Inquiry conversion: chips Type, Status, Period", Chips(log).SequenceEqual(new[] { "Type: Inquiry", "Status: Converted", "Period: " + Formats.Period(d.From, d.To) }), string.Join(" | ", Chips(log)));
            Check("Inquiry conversion: the Status dropdown says Converted", (string)Find<ComboBox>(log, "cboStatus").SelectedItem == "Converted");
        }
        else Check("the interactions list is on screen after the tile click", false);

        // 4 Complaint resolution → the period's complaints = the denominator, open first; the earlier Status filter is gone
        dash = await Dashboard();
        (list, url) = await Open(dash, "Complaint resolution", "tenant/interactions?");
        Check("Complaint resolution: type=Complaint, from/to, no status, sorted by status asc", url.Contains("type=Complaint") && !url.Contains("status=")
            && url.Contains("sortBy=status") && url.Contains("sortDir=asc"), url);
        Check("Complaint resolution: total = the period's complaints", list.Total == K("Complaint resolution").Denominator, $"{list.Total} vs {K("Complaint resolution").Denominator}");
        var rows = Find<DataGridView>(list, "dgvMain").Rows.Cast<DataGridViewRow>().Select(r => r.DataBoundItem as InteractionListRow).Where(r => r != null).ToList();
        var firstResolved = rows.FindIndex(r => r.Status == "Resolved");
        Check("Complaint resolution: open ones come first", firstResolved < 0 || rows.Skip(firstResolved).All(r => r.Status == "Resolved"), string.Join(",", rows.Select(r => r.Status)));
        Check("Complaint resolution: the Status dropdown is back to All", (string)Find<ComboBox>(list, "cboStatus").SelectedItem == "All");

        // 5 Average rating → the period's feedback = the denominator, lowest first; a search typed before is gone
        var search = list.Controls.Find("txtSearch", true).OfType<TextBox>().FirstOrDefault();
        dash = await Dashboard();
        (list, url) = await Open(dash, "Average rating", "tenant/interactions?");
        Check("Average rating: type=Feedback, from/to, rating asc", url.Contains("type=Feedback") && url.Contains("sortBy=rating") && url.Contains("sortDir=asc"), url);
        Check("Average rating: total = the period's feedback", list.Total == K("Average rating").Denominator, $"{list.Total} vs {K("Average rating").Denominator}");
        rows = Find<DataGridView>(list, "dgvMain").Rows.Cast<DataGridViewRow>().Select(r => r.DataBoundItem as InteractionListRow).Where(r => r != null).ToList();
        var stars = rows.Select(r => int.Parse(r.Summary.Substring(0, 1))).ToList();
        Check("Average rating: lowest rating first", stars.Count > 0 && stars.SequenceEqual(stars.OrderBy(x => x)), string.Join(",", stars));

        // starting over: a search, then the tile again
        if (search != null)
        {
            search.Text = "zzz-none";
            await Task.Delay(1500);
            dash = await Dashboard();
            (list, url) = await Open(dash, "Average rating", "tenant/interactions?");
            Check("opening a tile again drops an earlier search", !url.Contains("q=zzz") && search.Text != "zzz-none" && list.Total == K("Average rating").Denominator, $"{url} '{search.Text}'");
        }

        // 6 At-risk customers → risk?segment=At risk = the value
        dash = await Dashboard();
        (list, url) = await Open(dash, "At-risk customers", "tenant/risk?");
        Check("At-risk: segment=At risk", url.Contains("segment=At risk"), url);
        Check("At-risk: total = the tile", list.Total == K("At-risk customers").Numerator, $"{list.Total} vs {K("At-risk customers").Numerator}");
        var riskRow = Find<FlowLayoutPanel>(list, "flpFilters");
        Check("At-risk: the chip row shows its chip whole", riskRow.Visible && riskRow.Controls.Count == 2 && riskRow.Height >= riskRow.Controls[0].Bottom,
            $"row {riskRow.Height}, chip bottom {(riskRow.Controls.Count > 0 ? riskRow.Controls[0].Bottom : -1)}");
        Check("At-risk: the At risk tab and its chip", Chips(list).Contains("Show: At risk") && list.Visible, string.Join(" | ", Chips(list)));

        // 7 Retention success → actions with an outcome in the period, everyone's = the denominator
        dash = await Dashboard();
        (list, url) = await Open(dash, "Retention success", "tenant/retention/actions?");
        Check("Retention success: outcomeFrom/outcomeTo, everyone", url.Contains("outcomeFrom=" + from) && url.Contains("outcomeTo=" + to) && url.Contains("assigned=everyone"), url);
        Check("Retention success: total = actions given an outcome", list.Total == K("Retention success").Denominator, $"{list.Total} vs {K("Retention success").Denominator}");
        var chipRow = Find<FlowLayoutPanel>(list, "flpFilters");
        Check("Retention success: the chip row shows its chip whole", chipRow.Visible && chipRow.Controls.Count == 2 && chipRow.Height >= chipRow.Controls[0].Bottom,
            $"row {chipRow.Height}, chip bottom {(chipRow.Controls.Count > 0 ? chipRow.Controls[0].Bottom : -1)}");
        Check("Retention success: chip Outcome given: …", Chips(list).Contains("Outcome given: " + Formats.Period(d.From, d.To)), string.Join(" | ", Chips(list)));
    }
}
