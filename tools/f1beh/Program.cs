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
using System.Text.RegularExpressions;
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
using Aperture_CRM.Models.Shared.MessageStaff;
using Aperture_CRM.Models.Shared.ReportsAndAnalytics;
using Aperture_CRM.Models.SuperAdmin.PlatformAdministration;
using Aperture_CRM.Views.AdminClient.StoreAdministration.ManageBranches;
using Aperture_CRM.Views.AdminClient.StoreAdministration.ManageUsers;
using Aperture_CRM.Views.Manager.ReportsAndAnalytics.ManageRetentionActions;

// Frontend pass F1 checks, text only, against a test API on 7199 (tenant C, Premium, 3 branches). The shell sits off-screen;
// header clicks are posted as WM_LBUTTONDOWN/UP. Every GET the client sends is logged with its answer, so a sorted list is
// compared with the very response it came from.
// Done when: a header click asks the API for sortBy/sortDir (second click reverses), shows the glyph and the rows come in the API's
// order on Customers, Sales, Interactions, Users, At risk and Actions; a plain column doesn't sort; ProblemDetails.errors land
// under their controls (custom fields too) with the rest in the footer; the branch names load; the Admin Client's branch goes on
// branch-scoped GETs only; a Manager can't switch; mobiles read 0917 555 0142; a 401 signs out with a message.
static class Program
{
    const BindingFlags Any = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;
    [DllImport("user32.dll")] static extern bool PostMessage(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam);
    const int WM_LBUTTONDOWN = 0x0201, WM_LBUTTONUP = 0x0202, MK_LBUTTON = 0x0001;
    static int _fails, _passes;
    static MainShellForm _shell;
    static readonly List<(string Url, string Body)> Log = new List<(string, string)>();

    sealed class LogHandler : DelegatingHandler
    {
        public LogHandler() : base(new HttpClientHandler()) { }
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            var response = await base.SendAsync(request, ct);
            if (request.Method == HttpMethod.Get && response.Content != null)
            {
                var body = await response.Content.ReadAsStringAsync();
                lock (Log) Log.Add((request.RequestUri.PathAndQuery.TrimStart('/'), body));
                response.Content = new StringContent(body, Encoding.UTF8, "application/json");
            }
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

    static T Find<T>(Control root, string name) where T : Control => root.Controls.Find(name, true).OfType<T>().FirstOrDefault();
    static SidePanelBase SidePanel() => _shell.Controls.Find("pnlContent", true).First().Controls.OfType<SidePanelBase>().FirstOrDefault(p => !p.IsDisposed && p.Visible);

    static void PostClick(Control target, Point client)
    {
        var lParam = (IntPtr)((client.Y << 16) | (client.X & 0xFFFF));
        PostMessage(target.Handle, WM_LBUTTONDOWN, (IntPtr)MK_LBUTTON, lParam);
        PostMessage(target.Handle, WM_LBUTTONUP, IntPtr.Zero, lParam);
    }

    [STAThread]
    static void Main(string[] args)
    {
        Console.OutputEncoding = Encoding.UTF8;
        UiTheme.LoadFonts();
        var h = new HttpClient(new LogHandler()) { BaseAddress = new Uri("https://localhost:7199/"), Timeout = TimeSpan.FromSeconds(300) };
        h.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        typeof(ApiClient).GetField("Http", Any).SetValue(null, h);
        Mobiles();
        RunAs("aperture.admin", AdminPart);
        RunAs("manager.itpark", ManagerPart);
        Console.WriteLine($"\n{_passes}/{_passes + _fails} passed");
    }

    static void RunAs(string user, Func<Task> part)
    {
        var seed = JObject.Parse(File.ReadAllText(@"C:\Users\User\Desktop\IT13 Visual Programming\03 Source Code\Aperture CRM\Aperture.api\appsettings.Development.json"))
            ["SeedUsers"].First(u => (string)u["Username"] == user);
        Session.Start(ApiClient.PostAsync<LoginResponse>("auth/login", new LoginRequest { Username = user, Password = (string)seed["Password"] }).GetAwaiter().GetResult());
        Console.WriteLine($"\nsigned in as {user} · {Session.CompanyName} · plan {Session.PlanCode} · role {Session.Role} · branch {Session.BranchId}");
        _shell = new MainShellForm
        {
            StartPosition = FormStartPosition.Manual, Location = new Point(-6000, -6000),
            Size = new Size(1600, 950), ShowInTaskbar = false, WindowState = FormWindowState.Normal
        };
        var shell = _shell;
        var done = new TaskCompletionSource<bool>();
        shell.Shown += async (o, e) =>
        {
            try { await Task.Delay(2000); await part(); }
            catch (Exception ex) { _fails++; Console.WriteLine("CRASH " + ex); }
            if (!shell.IsDisposed) shell.Close();
            done.TrySetResult(true);
        };
        Application.Run(shell);
        while (!done.Task.IsCompleted) { Application.DoEvents(); Thread.Sleep(20); }   // a part may outlive its shell (the 401 sign-out)
    }

    // ---------------- mobiles ----------------
    static void Mobiles()
    {
        Console.WriteLine("== mobile format");
        Check("09175550142 reads 0917 555 0142", Formats.Mobile("09175550142") == "0917 555 0142", Formats.Mobile("09175550142"));
        Check("+63 917 555 0142 reads 0917 555 0142", Formats.Mobile("+63 917 555 0142") == "0917 555 0142", Formats.Mobile("+63 917 555 0142"));
        Check("an email or a short number stays as it is", Formats.Mobile("bea@example.com") == "bea@example.com" && Formats.Mobile("12345") == "12345");
    }

    // ---------------- sorting ----------------
    static string ItemsName(string body, string field, int i)
    {
        var json = JToken.Parse(body);
        var items = json is JArray a ? a : (json["items"] as JArray ?? json.Children<JProperty>().Select(p => p.Value).OfType<JArray>().First());
        return i < items.Count ? (string)items[i][field] : null;
    }

    static async Task SortCheck(string list, ViewBase view, string apiPath, string nameColumn, string nameField, string nameKey, string otherColumn, string otherKey, string plainColumn)
    {
        Console.WriteLine($"\n== {list}: sorting");
        await WaitFor(() => !view.UseWaitCursor && view.Visible, 60);
        var grid = (DataGridView)typeof(ViewBase).GetProperty("MainGrid", Any).GetValue(view);
        DataGridViewColumn Col(string prop) => grid.Columns.Cast<DataGridViewColumn>().First(c => c.DataPropertyName == prop);

        async Task<(string Url, string Body)> ClickHeader(string prop)
        {
            var col = Col(prop);
            int before; lock (Log) before = Log.Count;
            var r = grid.GetCellDisplayRectangle(col.Index, -1, false);
            PostClick(grid, new Point(r.X + r.Width / 2, r.Y + r.Height / 2));
            (string, string) hit = (null, null);
            await WaitFor(() => { lock (Log) hit = Log.Skip(before).LastOrDefault(l => l.Url.StartsWith(apiPath + "?")); return hit.Item1 != null && !view.UseWaitCursor; }, 60);
            await Task.Delay(400);
            return hit;
        }

        foreach (var dir in new[] { "asc", "desc" })
        {
            var (url, body) = await ClickHeader(nameColumn);
            Check($"{list}: name header asks sortBy={nameKey}&sortDir={dir}", url != null && url.Contains("sortBy=" + nameKey) && url.Contains("sortDir=" + dir), url ?? "no request");
            var glyph = Col(nameColumn).HeaderCell.SortGlyphDirection;
            Check($"{list}: glyph {dir}", glyph == (dir == "asc" ? SortOrder.Ascending : SortOrder.Descending), glyph.ToString());
            if (url == null) continue;
            var n = Math.Min(grid.Rows.Count, 8);
            var shown = Enumerable.Range(0, n).Select(i => grid.Rows[i].Cells[Col(nameColumn).Index].Value?.ToString()).ToList();
            var api = Enumerable.Range(0, n).Select(i => ItemsName(body, nameField, i)).ToList();
            Check($"{list}: rows in the API's {dir} order ({n} shown)", n > 0 && shown.SequenceEqual(api), $"shown [{string.Join("|", shown)}] api [{string.Join("|", api)}]");
            if (dir == "asc") Console.WriteLine($"  first rows: {string.Join(", ", shown.Take(3))}");
        }
        if (otherColumn != null)
        {
            var (url, _) = await ClickHeader(otherColumn);
            Check($"{list}: '{otherColumn}' header asks sortBy={otherKey}", url != null && url.Contains("sortBy=" + otherKey), url ?? "no request");
            Check($"{list}: the name glyph clears", Col(nameColumn).HeaderCell.SortGlyphDirection == SortOrder.None);
        }
        if (plainColumn != null)
        {
            var col = Col(plainColumn);
            // the compact layout can leave the column scrolled out of view: bring it in, or the click lands on Name at x=0
            if (col.Visible && !col.Displayed) { grid.FirstDisplayedScrollingColumnIndex = col.Index; await Task.Delay(300); }
            if (!col.Visible)
            {
                // Customers hides its mobile column while the docked pane is open (ManageCustomersView): nothing to click,
                // so only the sort mode is checked.
                Check($"{list}: '{plainColumn}' (no API key) doesn't sort", col.SortMode == DataGridViewColumnSortMode.NotSortable, $"hidden, mode={col.SortMode}");
                return;
            }
            int before; lock (Log) before = Log.Count;
            var r = grid.GetCellDisplayRectangle(col.Index, -1, false);
            PostClick(grid, new Point(r.X + r.Width / 2, r.Y + r.Height / 2));
            await Task.Delay(1500);
            bool asked; lock (Log) asked = Log.Skip(before).Any(l => l.Url.StartsWith(apiPath + "?"));
            string sent; lock (Log) sent = string.Join(" ; ", Log.Skip(before).Select(l => l.Url));
            Check($"{list}: '{plainColumn}' (no API key) doesn't sort", !asked && col.SortMode == DataGridViewColumnSortMode.NotSortable, $"asked={asked} mode={col.SortMode} header={r} sent={sent}");
        }
    }

    // ---------------- the parts ----------------
    static async Task AdminPart()
    {
        Console.WriteLine("\n== branches in the session");
        await WaitFor(() => Session.Branches.Count > 1, 30);
        Check("the store's branches load (3 active)", Session.Branches.Count == 3, string.Join(", ", Session.Branches.Select(b => b.BranchName)));
        Check("the Admin Client on Premium can switch branch", Session.CanSwitchBranch);
        // Since the workspace card (7a412f9) the branch is shown on the card's branch line, not in the header's role line.
        var role = Find<Label>(_shell, "lblBranchPill")?.Text;
        Check("the workspace card names the real branch", role != null && (role.Contains(Session.NameOfBranch(Session.BranchId)) || role == "All branches") && !role.Contains("Branch 1"), role);

        await SortCheck("Users", ((ManageUsersView)_shell.Open(Feature.Users)).Users, "tenant/users", "FullName", "fullName", "fullName", "LastSignIn", "lastSignInAt", null);

        // ---------- field errors from ProblemDetails.errors ----------
        Console.WriteLine("\n== field errors");
        var ensure = typeof(ApiClient).GetMethod("EnsureSuccessAsync", Any);
        var response = new HttpResponseMessage((System.Net.HttpStatusCode)400)
        {
            Content = new StringContent("{\"title\":\"One or more fields need attention.\",\"status\":400,\"errors\":{\"username\":[\"Use letters, numbers and . only.\"],\"fieldValues.99\":[\"Enter a number.\"],\"storeCode\":[\"Check the store code.\"]}}", Encoding.UTF8, "application/problem+json")
        };
        ApiException ex = null;
        try { await (Task)ensure.Invoke(null, new object[] { response }); } catch (ApiException e) { ex = e; }
        Check("ApiException carries all 3 errors, the first as Field", ex != null && ex.Errors.Count == 3 && ex.Field == "username", ex == null ? "no exception" : $"{ex.Errors.Count} · {ex.Field}");

        _shell.OpenPanel(new UserPanel());
        await WaitFor(() => SidePanel() is UserPanel, 20);
        await Task.Delay(1500);
        var panel = SidePanel();
        var body = Find<Panel>(panel, "pnlBody") ?? (Control)panel;
        var fld = new TextBox { Name = "fld99", Location = new Point(10, 900), Width = 100 };
        var err = new Label { Name = "err99", Tag = "field-error", AutoSize = true, Location = new Point(10, 930) };
        body.Controls.Add(fld); body.Controls.Add(err);   // a custom field the way the contact panel builds one
        typeof(SidePanelBase).GetMethod("ShowError", Any).Invoke(panel, new object[] { ex, new (string, Control)[0] });
        await Task.Delay(300);
        var errUser = Find<Label>(panel, "errUsername");
        var footer = Find<Label>(panel, "lblMessage");
        Check("'username' shows under Username", errUser?.Text == "Use letters, numbers and . only." && errUser.Visible, $"'{errUser?.Text}' visible={errUser?.Visible}");
        Check("'fieldValues.99' shows under the custom field", err.Text == "Enter a number.", $"'{err.Text}'");
        Check("a key with no control goes to the footer, alone", footer?.Text == "Check the store code.", $"'{footer?.Text}'");
        var close = typeof(SidePanelBase).GetMethod("ClosePanel", Any);
        close?.Invoke(panel, null);
        await Task.Delay(800);

        // ---------- the branch on requests ----------
        Console.WriteLine("\n== branch filter");
        var view = _shell.Open(Feature.Home);
        await Task.Delay(2500);
        int before; lock (Log) before = Log.Count;
        Session.SetActiveBranch(2);
        (string, string) hit = (null, null);
        await WaitFor(() => { lock (Log) hit = Log.Skip(before).LastOrDefault(l => l.Url.StartsWith("tenant/home")); return hit.Item1 != null; }, 30);
        Check("picking branch 2 reloads the open screen (Home) with branchId=2", hit.Item1 != null && hit.Item1.Contains("branchId=2"), hit.Item1 ?? "no request");
        Check("a branch-scoped route gets branchId (bi/summary)", ApiClient.WithBranch("tenant/bi/summary?from=2026-12-01").EndsWith("&branchId=2"));
        Check("a customer's detail stays store-wide", ApiClient.WithBranch("tenant/customers/12") == "tenant/customers/12");
        Check("the branch list itself stays store-wide", ApiClient.WithBranch("tenant/branches?page=1") == "tenant/branches?page=1");
        Session.SetActiveBranch(null);
        await Task.Delay(1500);

        // ---------- a 401 signs out ----------
        Console.WriteLine("\n== 401 sign-out");
        var shell = _shell;   // the next sign-in replaces _shell once this one closes
        ApiClient.SetToken("not-a-token");
        _ = view.RefreshAsync();
        await WaitFor(() => shell.IsDisposed || shell.LoggedOut, 30);
        Check("a 401 on a tenant call signs out", shell.LoggedOut, "still signed in");
        Check("the sign-in window gets a message", !string.IsNullOrWhiteSpace(shell.EndedMessage), "no message");
        Console.WriteLine($"  message: {shell.EndedMessage}");
        var login = new LoginForm { Notice = shell.EndedMessage, StartPosition = FormStartPosition.Manual, Location = new Point(-6000, -6000), ShowInTaskbar = false };
        login.Show();
        await Task.Delay(800);
        var lbl = Find<Label>(login, "lblError");
        Check("the sign-in window shows it under the form", lbl?.Text == shell.EndedMessage && lbl.Visible, $"'{lbl?.Text}'");
        login.Close();
    }

    static async Task ManagerPart()
    {
        Console.WriteLine("\n== a Manager's branch");
        await WaitFor(() => Session.Branches.Count > 1, 30);
        Check("a Manager can't switch branch", !Session.CanSwitchBranch);
        Session.SetActiveBranch(1);
        Check("SetActiveBranch is ignored for a Manager", Session.ActiveBranchId == null && ApiClient.WithBranch("tenant/customers?page=1") == "tenant/customers?page=1");
        Check("the session names the Manager's own branch", Session.BranchName != "Main Branch" && !Session.BranchName.StartsWith("Branch "), Session.BranchName);
        Console.WriteLine($"  branch: {Session.BranchName}");

        var customers = _shell.Open(Feature.Customers);
        await SortCheck("Customers", customers, "tenant/customers", "CustomerName", "customerName", "name", "LifetimeValue", "lifetimeValue", "ContactNumber");
        var grid = (DataGridView)typeof(ViewBase).GetProperty("MainGrid", Any).GetValue(customers);
        var col = grid.Columns.Cast<DataGridViewColumn>().First(c => c.DataPropertyName == "ContactNumber");
        var mobiles = grid.Rows.Cast<DataGridViewRow>().Select(r => r.Cells[col.Index].Value?.ToString() ?? "").Where(m => m.Length > 0).ToList();
        var odd = mobiles.Where(m => !Regex.IsMatch(m, @"^09\d\d \d{3} \d{4}$")).ToList();
        Check($"Customers: mobiles read 0917 555 0142 ({mobiles.Count} rows)", mobiles.Count > 0 && odd.Count == 0, string.Join(", ", odd.Take(3)));

        await SortCheck("Sales", _shell.Open(Feature.Transactions), "tenant/sales", "CustomerName", "customerName", "customerName", "Total", "total", "Items");
        await SortCheck("Interactions", _shell.Open(Feature.Interactions), "tenant/interactions", "CustomerName", "customerName", "customerName", "Date", "createdAt", "Summary");
        var retention = _shell.Open(Feature.Retention) as ManageRetentionActionsView;
        retention.ShowTab("At risk");
        await Task.Delay(1500);
        await SortCheck("At risk", retention.AtRisk, "tenant/risk", "CustomerName", "customerName", "customerName", "LifetimeValue", "lifetimeValue", "Why");
        retention.ShowTab("Actions");
        await Task.Delay(1500);
        await SortCheck("Actions", retention.Actions, "tenant/retention/actions", "CustomerName", "customerName", "customerName", "Due", "dueDate", "Action");
    }
}
