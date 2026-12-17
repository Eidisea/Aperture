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
using Aperture_CRM.Services;
using Aperture_CRM.Themes;
using Aperture_CRM.Views.Shared;
using Aperture_CRM.Views.Shared.Base;
using Aperture_CRM.Models.AdminClient.StoreAdministration;
using Aperture_CRM.Models.Manager.ReportsAndAnalytics;
using Aperture_CRM.Models.Shared.Auth;
using Aperture_CRM.Models.Shared.Common;
using Aperture_CRM.Models.Shared.CustomerManagement;
using Aperture_CRM.Models.Shared.FollowUps;
using Aperture_CRM.Models.Shared.Home;
using Aperture_CRM.Models.Shared.MessageStaff;
using Aperture_CRM.Models.Shared.ReportsAndAnalytics;
using Aperture_CRM.Models.Shared.Sync;
using Aperture_CRM.Models.SuperAdmin.PlatformAdministration;
using Aperture_CRM.Views.Shared.CustomerManagement.ManageCustomers;
using Aperture_CRM.Views.Shared.ReportsAndAnalytics.ViewBiDashboard;

// Frontend pass F7 checks, text only, against a test API on 7199, read-only (one sign-in with an unknown username).
// Done when: empty sign-in boxes each get their own message under them and a wrong sign-in stays one form message; Staff see no
// Deactivate on a contact while a Manager does; a saved contact carries no Address; Home is titled with the day, no greeting;
// a list says "Loading…" (never its empty text) until its first page, and its empty text is one sentence that respects filters.
static class Program
{
    const BindingFlags Any = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;
    static int _fails, _passes;
    static MainShellForm _shell;
    static string _user;
    static readonly List<string> Pairs = new List<string>();
    static void Pair(string what, int screen, int list) => Pairs.Add($"{_user,-15} {what,-44} on screen {screen,5}   list {list,5}   {(screen == list ? "equal" : "DIFFERENT")}");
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
        SignInForm();
        var json = Newtonsoft.Json.JsonConvert.SerializeObject(new CustomerSave { CustomerName = "x", ContactNumber = "09175550142" });
        Check("a saved contact carries no Address", !json.Contains("\"Address\""), json);
        RunAs("staff.itpark", StaffPart);
        RunAs("manager.itpark", ManagerPart);
        Console.WriteLine($"\n{_passes}/{_passes + _fails} passed");
    }

    static void SignInForm()
    {
        var form = new LoginForm { StartPosition = FormStartPosition.Manual, Location = new Point(-6000, -6000), ShowInTaskbar = false };
        var done = false;
        form.Shown += async (o, e) =>
        {
            try
            {
                var user = Find<TextBox>(form, "txtUsername"); var pass = Find<TextBox>(form, "txtPassword");
                var errU = Find<Label>(form, "errUsername"); var errP = Find<Label>(form, "errPassword"); var lblError = Find<Label>(form, "lblError");
                user.Text = ""; pass.Text = "";
                Call(form, "btnSignIn_Click", form, EventArgs.Empty);
                await Task.Delay(300);
                Check("sign-in, both empty: a message under each box, none for the form", errU.Text == "Enter your username." && errP.Text == "Enter your password." && lblError.Text == "",
                    $"'{errU.Text}' '{errP.Text}' '{lblError.Text}'");
                Check("sign-in: the error labels sit under their boxes", errU.Top >= user.Bottom && errU.Bottom <= Find<Label>(form, "lblPassword").Top + 2 && errP.Top >= pass.Bottom && errP.Bottom <= lblError.Top + 2,
                    $"u {user.Bottom}/{errU.Top}-{errU.Bottom} p {pass.Bottom}/{errP.Top}-{errP.Bottom} form {lblError.Top}");
                user.Text = "f7.nobody";
                Call(form, "btnSignIn_Click", form, EventArgs.Empty);
                await Task.Delay(300);
                Check("sign-in, password empty: only the password's message", errU.Text == "" && errP.Text == "Enter your password.", $"'{errU.Text}' '{errP.Text}'");
                pass.Text = "not-a-password";
                Call(form, "btnSignIn_Click", form, EventArgs.Empty);
                await WaitFor(() => lblError.Text.Length > 0, 60);
                Check("sign-in, unknown user: one form message, no field messages", lblError.Text.Length > 0 && errU.Text == "" && errP.Text == "", $"'{lblError.Text}' '{errU.Text}' '{errP.Text}'");
                Console.WriteLine($"  the API's message: {lblError.Text}");
            }
            catch (Exception ex) { _fails++; Console.WriteLine("CRASH " + ex); }
            finally { done = true; form.Close(); }
        };
        Application.Run(form);
        while (!done) { Application.DoEvents(); Thread.Sleep(20); }
    }

    static void RunAs(string user, Func<Task> part)
    {
        _user = user;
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

    static async Task<bool> DeactivateShown()
    {
        var customers = (ManageCustomersView)_shell.Open(Feature.Customers);
        await WaitFor(() => !customers.UseWaitCursor && customers.Total > 0, 60);
        var row = Find<DataGridView>(customers, "dgvMain").Rows[0].DataBoundItem;
        var id = (int)row.GetType().GetProperty("CustomerId").GetValue(row);
        var panel = new ContactPanel((int?)id);
        _shell.OpenPanel(panel);
        var btn = Find<Button>(panel, "btnDeactivate");
        await WaitFor(() => Find<TextBox>(panel, "txtName").Text.Length > 0, 60);
        await Task.Delay(500);
        var shown = btn.Visible;
        panel.ClosePanel();
        await Task.Delay(300);
        return shown;
    }

    static async Task StaffPart()
    {
        Check("Staff: a contact has no Deactivate (the API refuses Staff)", !await DeactivateShown());
    }

    static async Task ManagerPart()
    {
        Check("Manager: a contact has Deactivate", await DeactivateShown());

        // Home: the day is the title
        var home = _shell.Open(Feature.Home);
        await Task.Delay(1500);
        var title = Find<Label>(home, "lblTitle").Text;
        var sub = Find<Label>(home, "lblSubtitle").Text;
        Check("Home: titled with the day, no greeting", title == DateTime.Today.ToString("dddd, MMMM d", System.Globalization.CultureInfo.InvariantCulture) && !title.StartsWith("Good"), title);
        Check("Home: the branch under the day", sub == "IT Park Branch", sub);

        // a list opening: Loading…, never its empty text
        var log = (ViewBase)_shell.Open(Feature.Interactions);
        var grid = Find<DataGridView>(log, "dgvMain");
        Check("a list waiting for its first page is Loading…", UiTheme.IsLoading(grid), $"loading {UiTheme.IsLoading(grid)} rows {grid.Rows.Count}");
        await WaitFor(() => !log.UseWaitCursor && log.Total > 0, 60);
        Check("…and stops loading once the page is in", !UiTheme.IsLoading(grid));

        // empty texts: one sentence; filters say nothing matches
        string Empty(ViewBase v) => (string)Call(v, "EmptyText");
        bool OneLine(string t) => t.Count(ch => ch == '.') <= 1 && !t.Contains("\n") && t.Length <= 60;
        var texts = new List<string> { Empty(log) };
        var search = Find<TextBox>(log, "txtSearch");
        search.Text = "zzz-none-f7";
        await WaitFor(() => !log.UseWaitCursor && log.Total == 0, 30);
        await Task.Delay(1200);
        await WaitFor(() => !log.UseWaitCursor, 30);
        Check("Interactions: a search that finds nothing names it", grid.Rows.Count == 0 && grid.AccessibleDescription == "Nothing matches \"zzz-none-f7\".", grid.AccessibleDescription);
        texts.Add(grid.AccessibleDescription);
        var dash = (ViewBiDashboardView)_shell.Open(Feature.BusinessIntelligence);
        await WaitFor(() => dash.Data != null && !dash.UseWaitCursor, 90);
        var customers = (ManageCustomersView)dash.OpenKpi("Active customers");
        await WaitFor(() => !customers.UseWaitCursor, 30);
        texts.Add(Empty(customers));
        Check("Customers with a filter: the empty text says nothing matches", Empty(customers) == "No one matches these filters.", Empty(customers));
        foreach (var f in new[] { Feature.Transactions, Feature.ItemAvailability, Feature.Retention, Feature.FollowUps })
        {
            var v = _shell.Open(f) as ViewBase;
            await Task.Delay(1500);
            if (v is Aperture_CRM.Views.Manager.ReportsAndAnalytics.ManageRetentionActions.ManageRetentionActionsView r) { texts.Add(Empty(r.AtRisk)); texts.Add(Empty(r.Actions)); }
            else if (v != null) texts.Add(Empty(v));
        }
        foreach (var t in texts) Console.WriteLine("  empty text: " + t);
        Check("every empty text checked is one short sentence", texts.All(OneLine), string.Join(" | ", texts.Where(t => !OneLine(t))));
    }
}
