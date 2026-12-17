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

// Frontend pass F3 checks, text only, against a test API on 7199. Every request the client sends is logged (method, path, status).
// Done when: the Admin Client on Premium (tenant C) gets "Users & Branches" with two tabs, a Branch column and filter, a Branches
// tab (inactive included, user counts), a branch panel (Main can't close, a missing or taken name shows under the field, an edit
// saves and is put back), a user moved to another branch and back from their panel, a branch picker on Add user, "See its users",
// and the top-bar switcher (All branches + 3; a pick scopes Home and the Add user default). A Premium Manager sees a read-only pill;
// a Basic Admin Client (tenant A) sees plain Users with no tabs, Branch column, picker, switcher or pill.
// Writes are put back: the IT Park address and staff.seaside's branch end as they started.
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

    static string Footer(SidePanelBase p) => Find<Label>(p, "lblMessage")?.Text ?? "";

    [STAThread]
    static void Main(string[] args)
    {
        Console.OutputEncoding = Encoding.UTF8;
        UiTheme.LoadFonts();
        var h = new HttpClient(new LogHandler()) { BaseAddress = new Uri("https://localhost:7199/"), Timeout = TimeSpan.FromSeconds(300) };
        h.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        typeof(ApiClient).GetField("Http", Any).SetValue(null, h);
        RunAs("aperture.admin", AdminPart);
        RunAs("manager.itpark", ManagerPart);
        RunAs("admin", BasicAdminPart);
        Console.WriteLine($"\n{_passes}/{_passes + _fails} passed");
    }

    static void RunAs(string user, Func<Task> part)
    {
        var seed = JObject.Parse(File.ReadAllText(@"C:\Users\User\Desktop\IT13 Visual Programming\03 Source Code\Aperture CRM\Aperture.api\appsettings.Development.json"))
            ["SeedUsers"].First(u => (string)u["Username"] == user);
        Session.Start(ApiClient.PostAsync<LoginResponse>("auth/login", new LoginRequest { Username = user, Password = (string)seed["Password"] }).GetAwaiter().GetResult());
        Console.WriteLine($"\nsigned in as {user} · {Session.CompanyName} · plan {Session.PlanCode} · role {Session.Role} · branch {Session.BranchId}");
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

    static ComboBox Switcher => Find<ComboBox>(_shell, "cboBranchSwitch");
    static Label Pill => Find<Label>(_shell, "lblBranchPill");

    // ---------------- Admin Client, Premium ----------------
    static async Task AdminPart()
    {
        await WaitFor(() => Session.Branches.Count >= 3 && Switcher.Items.Count > 1, 30);
        var names = Session.Branches.Select(b => b.BranchName).ToList();
        Console.WriteLine("== top bar");
        Check("the switcher shows for the Admin Client on Premium (the branch line opens a menu)", Pill.Visible && Pill.AccessibleRole == AccessibleRole.ButtonDropDown);
        Check("its items: All branches, then the 3 active branches", Switcher.Items.Cast<string>().SequenceEqual(new[] { "All branches" }.Concat(names)),
            string.Join("|", Switcher.Items.Cast<string>()));
        Check("it starts on All branches", (string)Switcher.SelectedItem == "All branches" && Session.ActiveBranchId == null);
        Check("the branch line reads All branches", Pill.Text == "All branches", Pill.Text);
        var bell = Find<Button>(_shell, "btnBell"); var updated = Find<Label>(_shell, "lblUpdated");
        var homeView = (ViewBase)_shell.Open(Feature.Home);
        await WaitFor(() => Subtitle(homeView).EndsWith("All branches"), 20);
        Check("Home's line under the day says All branches", Subtitle(homeView) == "All branches", Subtitle(homeView));
        Check("the switcher is on the sidebar's workspace card", Pill.Parent?.Name == "pnlWorkspace", Pill.Parent?.Name);

        Console.WriteLine("\n== Users & Branches");
        var screen = (ManageUsersView)_shell.Open(Feature.Users);
        await WaitFor(() => screen.Users.Visible && !screen.Users.UseWaitCursor && Grid(screen.Users).Rows.Count > 0, 60);
        Check("the title reads Users & Branches", Title(screen) == "Users & Branches", Title(screen));
        Check("two tabs: Users and Branches", screen.ShowsTabs && Find<TabControl>(screen, "tabUsersBranches").TabPages.Cast<TabPage>().Select(t => t.Text).SequenceEqual(new[] { "Users", "Branches" }));
        var add = Find<Button>(screen, "btnAdd");
        Check("the button reads Add user on the Users tab", add.Text == "Add user", add.Text);
        var grid = Grid(screen.Users);
        var branchCol = grid.Columns.Cast<DataGridViewColumn>().First(c => c.DataPropertyName == "Branch");
        var shownBranches = grid.Rows.Cast<DataGridViewRow>().Select(r => r.Cells[branchCol.Index].Value?.ToString()).ToList();
        Check("a Branch column with branch names", branchCol.Visible && shownBranches.All(b => names.Contains(b)) && shownBranches.Distinct().Count() > 1, string.Join("|", shownBranches));
        Check("a Branch filter", Find<ComboBox>(screen.Users, "cboBranch").Visible);

        var mark = Mark();
        var r = grid.GetCellDisplayRectangle(branchCol.Index, -1, false);
        var lParam = (IntPtr)(((r.Y + r.Height / 2) << 16) | ((r.X + r.Width / 2) & 0xFFFF));
        PostMessage(grid.Handle, WM_LBUTTONDOWN, (IntPtr)MK_LBUTTON, lParam); PostMessage(grid.Handle, WM_LBUTTONUP, IntPtr.Zero, lParam);
        var sorted = await WaitRequest(mark, "GET", "tenant/users?");
        Check("the Branch header sorts by branchId", sorted.Url != null && sorted.Url.Contains("sortBy=branchId") && sorted.Status == 200, sorted.Url ?? "no request");

        var itPark = Session.Branches.First(b => b.BranchName.Contains("IT Park"));
        mark = Mark();
        Pick(screen.Users, Find<ComboBox>(screen.Users, "cboBranch"), itPark.BranchName, "cboBranch_SelectionChangeCommitted");
        var filtered = await WaitRequest(mark, "GET", "tenant/users?");
        await WaitFor(() => !screen.Users.UseWaitCursor, 30);
        var onlyItPark = grid.Rows.Cast<DataGridViewRow>().Select(x => x.Cells[branchCol.Index].Value?.ToString()).ToList();
        Check($"the Branch filter asks branchId={itPark.BranchId} and lists only {itPark.BranchName}",
            filtered.Url != null && filtered.Url.Contains("branchId=" + itPark.BranchId) && onlyItPark.Count > 0 && onlyItPark.All(b => b == itPark.BranchName),
            $"{filtered.Url} [{string.Join("|", onlyItPark)}]");
        Pick(screen.Users, Find<ComboBox>(screen.Users, "cboBranch"), "All branches", "cboBranch_SelectionChangeCommitted");
        await Task.Delay(1500);

        // ---------- the Branches tab ----------
        mark = Mark();
        screen.ShowTab("Branches");
        var branchesReq = await WaitRequest(mark, "GET", "tenant/branches?");
        await WaitFor(() => !screen.Branches.UseWaitCursor && Grid(screen.Branches).Rows.Count >= 3, 30);
        Check("the Branches tab asks for inactive branches too", branchesReq.Url != null && branchesReq.Url.Contains("includeInactive=true"), branchesReq.Url ?? "no request");
        Check("the button reads Add branch on the Branches tab", add.Text == "Add branch", add.Text);
        var all = await ApiClient.GetAsync<Paged<BranchView>>("tenant/branches?page=1&size=50&includeInactive=true");
        var bgrid = Grid(screen.Branches);
        string Cell(int row, string prop) => bgrid.Rows[row].Cells[bgrid.Columns.Cast<DataGridViewColumn>().First(c => c.DataPropertyName == prop).Index].Value?.ToString();
        var rows = Enumerable.Range(0, bgrid.Rows.Count).Select(i => (Name: Cell(i, "BranchName"), Users: Cell(i, "Users"), Status: Cell(i, "Status"))).ToList();
        Console.WriteLine("  branches: " + string.Join(", ", rows.Select(x => $"{x.Name} ({x.Users}, {x.Status})")));
        Check("each branch shows its user count and status", all.Items.All(b => rows.Any(x => x.Name == b.BranchName && x.Users == b.UserCount.ToString() && x.Status == (b.IsActive ? "Active" : "Inactive"))));

        // ---------- the branch panel ----------
        Console.WriteLine("\n== branch panel");
        var main = all.Items.First(b => b.IsMain);
        var mainPanel = await OpenPanel(new BranchPanel(main));
        Check("Main Branch: Open can't be turned off", !Find<CheckBox>(mainPanel, "chkIsActive").Enabled && Find<CheckBox>(mainPanel, "chkIsActive").Checked);
        Check("Main Branch: See its users shows", Find<Button>(mainPanel, "btnShowUsers").Visible);

        var addPanel = await OpenPanel(new BranchPanel(null));
        Check("Add branch: the title and button", Find<Button>(addPanel, "btnSave").Text == "Add branch");
        mark = Mark();
        await Save(addPanel);
        Check("an empty name: the message under Branch name, nothing sent",
            Find<Label>(addPanel, "errBranchName").Text == "Enter the branch name." && !Since(mark).Any(l => l.Method == "POST"), Find<Label>(addPanel, "errBranchName").Text);
        Find<TextBox>(addPanel, "txtBranchName").Text = main.BranchName;
        mark = Mark();
        await Save(addPanel);
        var post = Since(mark).FirstOrDefault(l => l.Method == "POST");
        var taken = Find<Label>(addPanel, "errBranchName").Text;
        Check("a taken name: 409 and its message under Branch name", post.Status == 409 && taken.Contains("already exists"), $"{post.Status} '{taken}' footer '{Footer(addPanel)}'");

        var original = all.Items.First(b => b.BranchId == itPark.BranchId);
        var oldAddress = original.Address ?? "";
        try
        {
            var edit = await OpenPanel(new BranchPanel(original));
            Check("Edit branch: the fields hold the branch", Find<TextBox>(edit, "txtBranchName").Text == original.BranchName && Find<TextBox>(edit, "txtAddress").Text == oldAddress);
            Find<TextBox>(edit, "txtAddress").Text = oldAddress + " (F3 check)";
            mark = Mark();
            await Save(edit);
            var put = Since(mark).FirstOrDefault(l => l.Method == "PUT");
            Check("Save branch: PUT 200 and Branch saved.", put.Status == 200 && Footer(edit) == "Branch saved.", $"{put.Status} {put.Url} '{Footer(edit)}'");
            await WaitFor(() => !screen.Branches.UseWaitCursor, 20);
            await Task.Delay(1500);
            var newAddress = Enumerable.Range(0, bgrid.Rows.Count).Where(i => Cell(i, "BranchName") == original.BranchName).Select(i => Cell(i, "Address")).FirstOrDefault();
            Check("the Branches tab shows the new address", newAddress == oldAddress + " (F3 check)", newAddress);
            Check("See its users is offered after saving", Find<Button>(edit, "btnShowUsers").Visible);
            mark = Mark();
            Find<Button>(edit, "btnShowUsers").PerformClick();
            var seeUsers = await WaitRequest(mark, "GET", "tenant/users?");
            await Task.Delay(800);
            Check("See its users: the Users tab, filtered to the branch", screen.ShowsTabs && Find<TabControl>(screen, "tabUsersBranches").SelectedIndex == 0
                && seeUsers.Url != null && seeUsers.Url.Contains("branchId=" + itPark.BranchId) && (string)Find<ComboBox>(screen.Users, "cboBranch").SelectedItem == itPark.BranchName,
                seeUsers.Url ?? "no request");
            Pick(screen.Users, Find<ComboBox>(screen.Users, "cboBranch"), "All branches", "cboBranch_SelectionChangeCommitted");
        }
        finally
        {
            var back = await ApiClient.PutAsync<BranchView>($"tenant/branches/{original.BranchId}", new { branchName = original.BranchName, address = original.Address, isActive = original.IsActive });
            Check("the IT Park address is put back", (back.Address ?? "") == oldAddress, back.Address);
        }

        // ---------- moving a user ----------
        Console.WriteLine("\n== a user's branch");
        var seaside = (await ApiClient.GetAsync<Paged<UserView>>("tenant/users?q=staff.seaside&page=1&size=5")).Items.First(u => u.Username == "staff.seaside");
        var home = seaside.BranchId;
        try
        {
            var userPanel = await OpenPanel(new UserPanel(seaside));
            var move = Find<ComboBox>(userPanel, "cboMoveBranch");
            Check("the user panel offers a Branch picker on their branch", move.Visible && (string)move.SelectedItem == Session.NameOfBranch(home), (string)move.SelectedItem);
            mark = Mark();
            var key = new KeyEventArgs(Keys.Down);
            move.Focus();
            Call(userPanel, "cboMoveBranch_KeyDown", move, key);
            await Task.Delay(1500);
            Check("an arrow key on the closed picker opens it and moves nobody", key.SuppressKeyPress && !Since(mark).Any(l => l.Method == "PUT")
                && (string)move.SelectedItem == Session.NameOfBranch(home), $"suppressed {key.SuppressKeyPress} sel {move.SelectedItem}");
            move.DroppedDown = false;
            await Task.Delay(300);
            mark = Mark();
            Pick(userPanel, move, itPark.BranchName, "cboMoveBranch_SelectionChangeCommitted");
            var put = await WaitRequest(mark, "PUT", "tenant/users/");
            await WaitFor(() => move.Enabled, 20);
            Check("picking IT Park moves them at once (PUT 200) and says so", put.Status == 200 && Footer(userPanel).Contains("now works at " + itPark.BranchName), $"{put.Status} '{Footer(userPanel)}'");
            var now = (await ApiClient.GetAsync<Paged<UserView>>("tenant/users?q=staff.seaside&page=1&size=5")).Items.First(u => u.Username == "staff.seaside");
            Check("the API has them at IT Park", now.BranchId == itPark.BranchId, now.BranchId.ToString());
            mark = Mark();
            Pick(userPanel, move, Session.NameOfBranch(home), "cboMoveBranch_SelectionChangeCommitted");
            await WaitRequest(mark, "PUT", "tenant/users/");
            await WaitFor(() => move.Enabled, 20);
        }
        finally
        {
            var now = (await ApiClient.GetAsync<Paged<UserView>>("tenant/users?q=staff.seaside&page=1&size=5")).Items.First(u => u.Username == "staff.seaside");
            if (now.BranchId != home) await ApiClient.PutAsync<UserView>($"tenant/users/{now.UserId}", new { fullName = now.FullName, role = now.Role, branchId = home });
            now = (await ApiClient.GetAsync<Paged<UserView>>("tenant/users?q=staff.seaside&page=1&size=5")).Items.First(u => u.Username == "staff.seaside");
            Check("staff.seaside is back at their own branch", now.BranchId == home, now.BranchId.ToString());
        }

        var addUser = await OpenPanel(new UserPanel(null));
        var pick = Find<ComboBox>(addUser, "cboBranch");
        Check("Add user: a Branch picker with the 3 branches, Main first", pick.Visible && pick.Items.Cast<string>().SequenceEqual(names) && (string)pick.SelectedItem == names[0],
            $"{string.Join("|", pick.Items.Cast<string>())} sel {pick.SelectedItem}");

        // ---------- the switcher ----------
        Console.WriteLine("\n== switcher");
        Call(SidePanel(), "ClosePanel");
        await Task.Delay(300);
        Pick(_shell, Switcher, itPark.BranchName, "cboBranchSwitch_SelectionChangeCommitted");
        Check("a pick sets the branch shown", Session.ActiveBranchId == itPark.BranchId, Session.ActiveBranchId?.ToString() ?? "null");
        mark = Mark();
        _shell.Open(Feature.Home);
        var homeReq = await WaitRequest(mark, "GET", "tenant/home");
        Check("Home then asks for that branch", homeReq.Url != null && homeReq.Url.Contains("branchId=" + itPark.BranchId), homeReq.Url ?? "no request");
        await Task.Delay(500);
        Check("and the line under the day names it", Subtitle(homeView) == itPark.BranchName, Subtitle(homeView));
        addUser = await OpenPanel(new UserPanel(null));
        Check("Add user starts on the branch shown", (string)Find<ComboBox>(addUser, "cboBranch").SelectedItem == itPark.BranchName, (string)Find<ComboBox>(addUser, "cboBranch").SelectedItem);
        Call(SidePanel(), "ClosePanel");
        await Task.Delay(300);
        mark = Mark();
        Pick(_shell, Switcher, "All branches", "cboBranchSwitch_SelectionChangeCommitted");
        homeReq = await WaitRequest(mark, "GET", "tenant/home");
        Check("All branches: no branchId again", Session.ActiveBranchId == null && homeReq.Url != null && !homeReq.Url.Contains("branchId="), homeReq.Url ?? "no request");
    }

    // ---------------- Manager, Premium ----------------
    static async Task ManagerPart()
    {
        await WaitFor(() => Session.Branches.Count >= 3, 30);
        await Task.Delay(500);
        Check("no switcher for a Manager", Pill.AccessibleRole != AccessibleRole.ButtonDropDown);
        Check("a read-only pill with their branch", Pill.Visible && Pill.Text == Session.BranchName, Pill.Text);
        var homeView = (ViewBase)_shell.Open(Feature.Home);
        await WaitFor(() => Subtitle(homeView).EndsWith(Session.BranchName), 20);
        Check("Home's line under the day names their branch, not a number", Subtitle(homeView) == Session.BranchName && !Subtitle(homeView).Contains("Branch 2"), Subtitle(homeView));
        var bell = Find<Button>(_shell, "btnBell");
        Check("their branch is on the sidebar's workspace card", Pill.Parent?.Name == "pnlWorkspace" && Pill.Width > 20, Pill.Parent?.Name);
    }

    // ---------------- Admin Client, Basic ----------------
    static async Task BasicAdminPart()
    {
        await Task.Delay(1500);
        Check("Basic: no switcher", Pill.AccessibleRole != AccessibleRole.ButtonDropDown);
        var screen = (ManageUsersView)_shell.Open(Feature.Users);
        await WaitFor(() => screen.Users.Visible && !screen.Users.UseWaitCursor && Grid(screen.Users).Rows.Count > 0, 60);
        Check("Basic: plain Users, no tab bar", !screen.ShowsTabs && Title(screen) == "Users" && screen.Users.Visible, $"tabs {screen.ShowsTabs} title {Title(screen)}");
        var grid = Grid(screen.Users);
        Check("Basic: no Branch column and no Branch filter", !grid.Columns.Cast<DataGridViewColumn>().First(c => c.DataPropertyName == "Branch").Visible
            && !Find<ComboBox>(screen.Users, "cboBranch").Visible);
        var search = Find<TextBox>(screen.Users, "txtSearch");
        var title = (Label)typeof(ViewBase).GetField("lblTitle", Any).GetValue(screen);
        Check("Basic: the list has no gutter of its own (it lines up as before)", screen.Users.Padding.Left == 0 && screen.Users.Padding.Right == 0, screen.Users.Padding.ToString());
        Check("Basic: the list fills the screen under the header", screen.Users.Top >= Find<Control>(screen, "pnlTop").Bottom && screen.Users.Height > 300,
            $"top {screen.Users.Top} height {screen.Users.Height}");
        var addUser = await OpenPanel(new UserPanel(null));
        Check("Basic: Add user has no Branch picker", !Find<ComboBox>(addUser, "cboBranch").Visible);
    }
}
