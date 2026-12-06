using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows.Forms;
using Newtonsoft.Json.Linq;
using Aperture_CRM.Models;
using Aperture_CRM.Services;
using Aperture_CRM.Themes;
using Aperture_CRM.Views.Shared;

// Revision task 4.4 (PERF-14, PERF-20) check, against the test API on 7199 and its log:
// - Home's first load sends GET /tenant/home and no GET /tenant/follow-ups (the badge comes with Home).
// - Real clicks on five nav buttons (WM_LBUTTONDOWN and WM_LBUTTONUP posted to each button's window) send no follow-ups call.
// - One sync event (AppEvents.Synced) on Customers: Customers reloads once, the counts once (after the 0.5 s wait), and the
//   hidden Sales screen sends nothing until it is clicked, when it reloads; Home, hidden, reloads when clicked again.
// The shell's 60 s counts timer may tick once during the run: a window it falls in may hold one more follow-ups call.
// args: [out folder]. Prints "PASS|FAIL  <check>  -- <detail>" and ends with ALL PASSED or "<n> FAILED".
static class Program
{
    [DllImport("user32.dll")] static extern bool PostMessage(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam);

    const int WM_LBUTTONDOWN = 0x0201, WM_LBUTTONUP = 0x0202, MK_LBUTTON = 0x0001;
    const BindingFlags Any = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;
    static readonly string Settings = @"C:\Users\User\Desktop\IT13 Visual Programming\03 Source Code\Aperture CRM\Aperture.api\appsettings.Development.json";
    static readonly string ApiLog = @"C:\Users\User\AppData\Local\Temp\aperture-work\revision\api-7199.log";
    static readonly StringBuilder Log = new StringBuilder();
    static MainShellForm _shell;
    static DateTime _loadedAt;
    static int _fails;

    static void Say(string line) { Console.WriteLine(line); Log.AppendLine(line); }

    static void Check(string name, bool ok, string detail)
    {
        if (!ok) _fails++;
        Say($"{(ok ? "PASS" : "FAIL")}  {name}  -- {detail}");
    }

    [STAThread]
    static void Main(string[] args)
    {
        var outDir = args.Length > 0 ? args[0] : Path.Combine(Path.GetTempPath(), "navbeh");
        Directory.CreateDirectory(outDir);
        Console.OutputEncoding = Encoding.UTF8;
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Environment.CurrentDirectory = AppDomain.CurrentDomain.BaseDirectory;
        UiTheme.LoadFonts();
        var h = new HttpClient { BaseAddress = new Uri("https://localhost:7199/"), Timeout = TimeSpan.FromSeconds(300) };
        h.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        typeof(ApiClient).GetField("Http", Any).SetValue(null, h);
        var seed = JObject.Parse(File.ReadAllText(Settings))["SeedUsers"].First(u => (string)u["Username"] == "manager2");
        Session.Start(ApiClient.PostAsync<LoginResponse>("auth/login", new LoginRequest { Username = "manager2", Password = (string)seed["Password"] }).GetAwaiter().GetResult());
        Say($"navbeh: manager2 · {Session.CompanyName} · plan {Session.PlanCode} · {DateTime.Now:yyyy-MM-dd HH:mm}");

        var start = LogLines().Length;
        _shell = new MainShellForm { StartPosition = FormStartPosition.Manual, Location = new Point(0, 0), ShowInTaskbar = false };
        _shell.Load += (o, e) => _loadedAt = DateTime.Now;
        _shell.Shown += async (o, e) =>
        {
            try { await Run(start); }
            catch (Exception ex) { _fails++; Say("CRASH " + ex); }
            _shell.Close();
        };
        Application.Run(_shell);
        Say(_fails == 0 ? "ALL PASSED" : $"{_fails} FAILED");
        File.WriteAllText(Path.Combine(outDir, "navbeh.txt"), Log.ToString(), Encoding.UTF8);
        Environment.ExitCode = _fails == 0 ? 0 : 1;
    }

    /// <summary>The API log's lines (the API keeps the file open for writing).</summary>
    static string[] LogLines()
    {
        using (var s = new FileStream(ApiLog, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
        using (var r = new StreamReader(s)) return r.ReadToEnd().Split('\n');
    }

    /// <summary>How many requests the API logged for exactly this path since line <paramref name="from"/>.</summary>
    static int Requests(int from, string path) =>
        LogLines().Skip(from).Count(l => Regex.IsMatch(l, @"^\s*GET " + Regex.Escape(path) + @" \d+ \d+ ms "));

    /// <summary>1 when the shell's 60 s counts timer ticked between the two times, else 0.</summary>
    static int Ticks(DateTime from, DateTime to) =>
        (int)Math.Floor((to - _loadedAt).TotalSeconds / 60) - (int)Math.Floor((from - _loadedAt).TotalSeconds / 60);

    static async Task<bool> WaitFor(Func<bool> done, int seconds)
    {
        var until = DateTime.Now.AddSeconds(seconds);
        while (DateTime.Now < until) { if (done()) return true; await Task.Delay(150); }
        return done();
    }

    static T Find<T>(string name) where T : Control => _shell.Controls.Find(name, true).OfType<T>().FirstOrDefault();

    static string Crumb => Find<Label>("lblCrumb")?.Text ?? "";

    /// <summary>A real left click in the middle of a nav button, then waits for its screen's crumb and its first load.</summary>
    static async Task Click(string button)
    {
        var b = Find<Button>(button);
        var at = new Point(b.Width / 2, b.Height / 2);
        var lParam = (IntPtr)((at.Y << 16) | (at.X & 0xFFFF));   // MAKELPARAM(x, y)
        PostMessage(b.Handle, WM_LBUTTONDOWN, (IntPtr)MK_LBUTTON, lParam);
        PostMessage(b.Handle, WM_LBUTTONUP, IntPtr.Zero, lParam);
        var opened = await WaitFor(() => Crumb.EndsWith(b.Text), 5);
        await Task.Delay(3000);   // its own load
        Say($"      clicked {button}: {(opened ? Crumb : "the crumb did not change (" + Crumb + ")")}");
    }

    static async Task Run(int start)
    {
        // Home's first load
        var needs = Find<DataGridView>("dgvNeeds");
        await WaitFor(() => needs?.DataSource != null, 60);
        await Task.Delay(1500);   // the API's logger writes on a background thread
        var homeCalls = Requests(start, "/tenant/home");
        var followUps = Requests(start, "/tenant/follow-ups");
        Check("Home loads with one request", homeCalls == 1, $"GET /tenant/home {homeCalls} time(s)");
        Check("no follow-ups call while Home loads", followUps <= Ticks(_loadedAt, DateTime.Now), $"GET /tenant/follow-ups {followUps} time(s)");
        // read only: the count each shortcut paints (NavShell keeps it beside the button)
        var look = typeof(Aperture_CRM.Views.Shared.Components.NavShell).GetMethod("NavLookOf", Any).Invoke(null, new object[] { Find<Button>("btnOverdue") });
        var count = look.GetType().GetField("Count", Any)?.GetValue(look) as string;
        Check("the Shortcuts show Home's counts", !string.IsNullOrEmpty(count) && count.All(char.IsDigit), $"Overdue shortcut count \"{count}\"");

        // opening screens
        var mark = LogLines().Length;
        var from = DateTime.Now;
        foreach (var nav in new[] { "navCustomers", "navTransactions", "navInteractions", "navItemAvailability", "navReports" })
            await Click(nav);
        await Task.Delay(1000);
        followUps = Requests(mark, "/tenant/follow-ups");
        Check("opening five screens sends no follow-ups call", followUps <= Ticks(from, DateTime.Now),
            $"GET /tenant/follow-ups {followUps} time(s) in {(DateTime.Now - from).TotalSeconds:0} s");

        // one sync event on Customers
        await Click("navCustomers");
        mark = LogLines().Length;
        from = DateTime.Now;
        AppEvents.Raise(AppEvents.Synced);
        await Task.Delay(3000);
        var customers = Requests(mark, "/tenant/customers");
        followUps = Requests(mark, "/tenant/follow-ups");
        var sales = Requests(mark, "/tenant/sales");
        var home = Requests(mark, "/tenant/home");
        Check("a sync reloads Customers once", customers == 1, $"GET /tenant/customers {customers} time(s)");
        Check("a sync asks for the counts once", followUps >= 1 && followUps <= 1 + Ticks(from, DateTime.Now), $"GET /tenant/follow-ups {followUps} time(s)");
        Check("hidden screens send nothing on a sync", sales == 0 && home == 0, $"GET /tenant/sales {sales}, /tenant/home {home}");

        mark = LogLines().Length;
        await Click("navTransactions");
        await Task.Delay(500);
        sales = Requests(mark, "/tenant/sales");
        Check("Sales, marked stale, reloads when clicked", sales >= 1, $"GET /tenant/sales {sales} time(s)");
        mark = LogLines().Length;
        await Click("navHome");
        await Task.Delay(500);
        home = Requests(mark, "/tenant/home");
        Check("Home, marked stale, reloads once when clicked", home == 1, $"GET /tenant/home {home} time(s)");
        Say($"      run took {(DateTime.Now - _loadedAt).TotalSeconds:0} s after the shell loaded");
    }
}
