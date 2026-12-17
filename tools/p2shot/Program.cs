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
using Aperture_CRM.Models.Shared.CustomerManagement;
using Aperture_CRM.Models.Shared.FollowUps;
using Aperture_CRM.Models.Shared.Home;
using Aperture_CRM.Models.Shared.MessageStaff;
using Aperture_CRM.Models.Shared.ReportsAndAnalytics;
using Aperture_CRM.Models.Shared.Sync;
using Aperture_CRM.Models.SuperAdmin.PlatformAdministration;
using Aperture_CRM.Views.Manager.ReportsAndAnalytics.ManageRetentionActions;

// Layout fixes (2026-12-13). Phase 2: the Follow-ups toggle, the Customers filter strip, the At risk hover tip and dimmed
// tick, and Home's all-done empty state. Phase 3: the Retention board (header gap, per-column scroll, footer bar), Reports'
// File name, the email template dialog (top labels, placeholder pills) and the Rules grid. manager.main and aperture.admin
// on tenant C against the test API on 7199; nothing is saved (the template dialog closes without saving).
// Args: 100|150 <out folder>. Prints PASS/FAIL lines for the measured parts.
static class Program
{
    [DllImport("user32.dll")] static extern bool PrintWindow(IntPtr hwnd, IntPtr hdc, uint flags);
    [DllImport("user32.dll")] static extern IntPtr SetThreadDpiAwarenessContext(IntPtr ctx);
    const BindingFlags Any = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;
    static string _out, _mode;
    static readonly StringBuilder Log = new StringBuilder();
    static int _fails;

    [STAThread]
    static void Main(string[] args)
    {
        _mode = args.Length > 0 ? args[0] : "150";
        _out = args.Length > 1 ? args[1] : Path.Combine(Path.GetTempPath(), "p2shot");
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
            Log.AppendLine(_fails == 0 ? "ALL PASSED" : $"{_fails} FAILED");
            Flush();
            host.Close();
        };
        Application.Run(host);
    }

    static void Flush() { File.AppendAllText(Path.Combine(_out, "log.txt"), Log.ToString()); Console.Write(Log.ToString()); Log.Clear(); }

    static void Check(bool ok, string what) { Log.AppendLine((ok ? "PASS " : "FAIL ") + what); if (!ok) _fails++; }

    static string Pass(string user) => (string)((JArray)JObject.Parse(File.ReadAllText(@"C:\Users\User\Desktop\IT13 Visual Programming\03 Source Code\Aperture CRM\Aperture.api\appsettings.Development.json"))["SeedUsers"])
        .First(u => (string)u["Username"] == user)["Password"];

    static async Task RunAsync()
    {
        Session.Start(await ApiClient.PostAsync<LoginResponse>("auth/login", new LoginRequest { Username = "manager.main", Password = Pass("manager.main") }));
        var shell = new MainShellForm { WindowState = FormWindowState.Normal, StartPosition = FormStartPosition.Manual, Location = new Point(0, 0) };
        shell.Show();
        shell.ClientSize = new Size(shell.LogicalToDeviceUnits(1120), shell.LogicalToDeviceUnits(680));
        int px(int v) => shell.LogicalToDeviceUnits(v);
        await Task.Delay(7000);
        Quiet(shell);

        // 6. Home: the all-done empty state (the needs list emptied on purpose)
        var needs = (DataGridView)shell.Controls.Find("dgvNeeds", true)[0];
        needs.DataSource = new List<HomeNeedRow>();
        await Task.Delay(400);
        Check(needs.AccessibleDescription == "Nothing needs you today." || needs.AccessibleDescription == "You're all caught up.", $"Home empty text: {needs.AccessibleDescription}");
        Snap(shell, "home-empty");

        // 1. Follow-ups: the 32 px track with 26 px buttons and 3 px padding
        shell.Open(Feature.FollowUps);
        await Task.Delay(4500);
        var scope = (FlowLayoutPanel)shell.Controls.Find("flpScope", true)[0];
        var buttons = scope.Controls.OfType<RadioButton>().ToList();
        Check(scope.Height == px(32), $"toggle track {scope.Height} px = 32 logical ({px(32)})");
        Check(buttons.All(b => b.Height == px(26) && b.Top >= px(3) - 1 && b.Bottom <= scope.Height - px(3) + 1), $"buttons {string.Join(",", buttons.Select(b => b.Top + "-" + b.Bottom))} inside the track");
        Check(buttons.Last().Right <= scope.Width - px(3) + 1, $"last button ends at {buttons.Last().Right} of {scope.Width}");
        var scopeRight = scope.RectangleToScreen(scope.ClientRectangle).Right;
        for (Control c = scope.Parent; c != null && !(c is Form); c = c.Parent)
        {
            var r = c.RectangleToScreen(c.ClientRectangle).Right;
            if (r < scopeRight) Log.AppendLine($"  clipped by {c.Name} ({c.GetType().Name}): its client ends {scopeRight - r} px before the toggle");
        }
        Check(All<Control>(shell).Where(c => c.Contains(scope)).All(c => c.RectangleToScreen(c.ClientRectangle).Right >= scopeRight), "no parent clips the toggle");
        Quiet(shell);
        Snap(shell, "follow-ups");

        // 2. Customers: a filter on, the strip clear of the toolbar and the grid
        var customers = shell.Open(Feature.Customers);
        await Task.Delay(4500);
        var status = (ComboBox)customers.Controls.Find("cboStatus", true)[0];
        status.SelectedIndex = 1;
        customers.GetType().GetMethod("cboStatus_SelectionChangeCommitted", Any).Invoke(customers, new object[] { status, EventArgs.Empty });
        await Task.Delay(4500);
        var strip = (FlowLayoutPanel)customers.Controls.Find("flpFilters", true)[0];
        var chip = strip.Controls.OfType<Button>().FirstOrDefault();
        var grid = (DataGridView)customers.Controls.Find("dgvMain", true)[0];
        var search = customers.Controls.Find("txtSearch", true)[0];
        Check(strip.Visible && chip != null, "filter strip shows a chip");
        if (chip != null)
        {
            var chipTop = customers.PointToClient(chip.PointToScreen(Point.Empty)).Y;
            var chipBottom = chipTop + chip.Height;
            var gridTop = customers.PointToClient(grid.PointToScreen(Point.Empty)).Y;
            var searchBottom = customers.PointToClient(search.PointToScreen(Point.Empty)).Y + search.Height;
            Check(chipTop - searchBottom >= px(8), $"chip {chipTop - searchBottom} px below the search box (>= {px(8)})");
            Check(gridTop - chipBottom >= px(8), $"grid header {gridTop - chipBottom} px below the chip (>= {px(8)})");
        }
        Quiet(shell);
        Snap(shell, "customers-filter");

        // 5. Retention At risk: the dimmed tick and the 11 px hover tip
        var retention = shell.Open(Feature.Retention) as ManageRetentionActionsView;
        retention?.ShowTab("At risk");
        await Task.Delay(6000);
        if (retention != null)
        {
            var risk = retention.AtRisk;
            var dgv = (DataGridView)risk.Controls.Find("dgvMain", true)[0];
            var pick = dgv.Columns["colPick"];
            var row = dgv.Rows.Cast<DataGridViewRow>().FirstOrDefault(r => r.Cells[pick.Index].ToolTipText != "" && r.Cells[pick.Index].ToolTipText != "Tick to email an offer");
            Check(!dgv.ShowCellToolTips, "Windows' cell tooltip is off");
            if (row == null) Log.AppendLine("SKIP no row that can't be emailed on page 1");
            else
            {
                HoverTip.Show(dgv, dgv.GetCellDisplayRectangle(pick.Index, row.Index, true), row.Cells[pick.Index].ToolTipText);
                await Task.Delay(300);
                Check(HoverTip.Text(dgv) == row.Cells[pick.Index].ToolTipText, $"hover tip shows \"{HoverTip.Text(dgv)}\"");
                Snap(shell, "risk-tip");
                HoverTip.Hide(dgv);
            }
        }
        // ---------- phase 3 ----------
        if (retention != null)
        {
            retention.ShowTab("Actions");
            await Task.Delay(3000);
            await retention.Actions.ShowBoardAsync();
            await Task.Delay(4000);
            var board = (ActionBoard)retention.Controls.Find("boardActions", true)[0];
            var cards = ((System.Collections.IEnumerable)typeof(ActionBoard).GetMethod("Cards", Any).Invoke(board, null)).Cast<object>()
                .Select(o => ((ValueTuple<ActionListRow, Rectangle>)o)).ToList();
            var body = (Func<int, Rectangle>)(i => (Rectangle)typeof(ActionBoard).GetMethod("Body", Any).Invoke(board, new object[] { i }));
            var column = (Func<int, Rectangle>)(i => (Rectangle)typeof(ActionBoard).GetMethod("Column", Any).Invoke(board, new object[] { i }));
            var note = (string)typeof(ActionBoard).GetField("_note", Any).GetValue(board);
            var gap = body(0).Top - px(36);
            Check(gap == px(10), $"board: first card starts {gap} px under the header (10 logical = {px(10)})");
            Check(cards.Where(c => c.Item2.Top < body(ActionBoard.Columns.ToList().IndexOf(c.Item1.Status) < 0 ? 0 : ActionBoard.Columns.ToList().IndexOf(c.Item1.Status)).Top).Count() == 0, "board: no card starts above its column's body");
            if (!string.IsNullOrEmpty(note)) Check(board.Height - column(0).Bottom == px(28), $"board: footer bar {board.Height - column(0).Bottom} px (28 logical) for \"{note}\"");
            var tall = Enumerable.Range(0, 4).Where(i => (int)typeof(ActionBoard).GetMethod("ContentHeight", Any).Invoke(board, new object[] { i }) > body(i).Height).ToList();
            Log.AppendLine($"  columns taller than they show (scroll on their own): {string.Join(", ", tall.Select(i => ActionBoard.Columns[i]))}");
            Snap(shell, "retention-board");
        }
        var reports = shell.Open(Feature.Reports);
        await Task.Delay(5000);
        var name = (TextBox)reports.Controls.Find("txtFileName", true)[0];
        var nameLabel = reports.Controls.Find("lblFileName", true)[0];
        var textW = TextRenderer.MeasureText(name.Text, name.Font).Width;
        Check(textW <= name.ClientSize.Width, $"File name \"{name.Text}\" fits ({textW} of {name.ClientSize.Width} px)");
        var frameTop = name.Top + name.Height / 2 - Math.Max(px(30), name.Height + px(8)) / 2;
        Check(frameTop - nameLabel.Bottom >= px(4) - 1, $"File name label {frameTop - nameLabel.Bottom} px above the frame (4 logical)");
        Quiet(shell);
        Snap(shell, "reports");
        Log.AppendLine("  closing the manager window"); Flush();
        shell.Close();
        Session.End();
        Log.AppendLine("  signing in as aperture.admin"); Flush();

        // ---------- Admin: Rules and the email template ----------
        Session.Start(await ApiClient.PostAsync<LoginResponse>("auth/login", new LoginRequest { Username = "aperture.admin", Password = Pass("aperture.admin") }));
        shell = new MainShellForm { WindowState = FormWindowState.Normal, StartPosition = FormStartPosition.Manual, Location = new Point(0, 0) };
        shell.Show();
        shell.ClientSize = new Size(shell.LogicalToDeviceUnits(1120), shell.LogicalToDeviceUnits(680));
        await Task.Delay(6000);
        Log.AppendLine("  opening Store settings"); Flush();
        shell.Open(Feature.StoreSettings);
        await Task.Delay(5000);
        Log.AppendLine("  Store settings open"); Flush();
        var rules = new[] { "nudFollowUp", "nudComplaint", "nudLowStock" }.Select(n => shell.Controls.Find(n, true)[0]).ToList();
        Check(rules.Select(r => r.Top).Distinct().Count() == 1, $"Follow-ups and stock: one aligned row (tops {string.Join(",", rules.Select(r => r.Top))})");
        Check(rules.All(r => r.Width == px(120) - 2), $"boxes {string.Join(",", rules.Select(r => r.Width))} px (120 logical)");
        var riskBoxes = new[] { "nudRecency", "nudLost", "nudMinPurchases", "nudDefaultCycle", "nudMinCycle", "nudEngagement" }.Select(n => shell.Controls.Find(n, true)[0]).Where(c => c.Visible).ToList();
        if (riskBoxes.Count == 6) Check(riskBoxes.Select(r => r.Left).Distinct().Count() == 3 && riskBoxes.Select(r => r.Top).Distinct().Count() == 2, "At-risk rules: 3 columns, rows aligned");
        var help = (Label)shell.Controls.Find("lblRuleHelp", true)[0];
        var before = help.Text;
        rules[1].Focus();
        await Task.Delay(500);
        Check(help.Text != before && help.Text.Contains(":"), $"help banner follows focus: \"{help.Text}\"");
        Snap(shell, "rules");

        var template = (await new RetentionEmailClient().TemplatesAsync(true)).OrderByDescending(t => t.Name.Contains("miss")).First();
        var builder = new Aperture_CRM.Views.AdminClient.StoreAdministration.ConfigureStoreSettings.EmailBuilderForm(template) { StartPosition = FormStartPosition.Manual, Location = new Point(40, 20) };
        Log.AppendLine("  opening the template dialog"); Flush();
        builder.Show(shell);
        await Task.Delay(6000);
        var subject = (TextBox)builder.Controls.Find("txtSubject", true)[0];
        var pills = builder.Controls.Find("flpPlaceholders", true)[0].Controls.OfType<Button>().ToList();
        Check(pills.Count >= 5, $"{pills.Count} placeholder pills: {string.Join(" ", pills.Select(b => b.Text))}");
        subject.Focus();
        subject.SelectionStart = 0; subject.SelectionLength = 0;
        pills.First(b => b.Text == "{FirstName}").PerformClick();
        await Task.Delay(300);
        Check(subject.Text.StartsWith("{FirstName}"), $"pill inserts at the cursor: \"{subject.Text}\"");
        var subjLabel = builder.Controls.Cast<Control>().SelectMany(c => c.Controls.Cast<Control>()).OfType<Label>().First(l => l.Text == "Subject");
        var subjFrameTop = subject.Top + subject.Height / 2 - Math.Max(px(30), subject.Height + px(8)) / 2;
        Check(subjFrameTop - subjLabel.Bottom >= px(4) - 1, $"Subject label {subjFrameTop - subjLabel.Bottom} px above its frame");
        Snap(builder, "template");
        typeof(Aperture_CRM.Views.AdminClient.StoreAdministration.ConfigureStoreSettings.EmailBuilderForm).GetField("_dirty", Any).SetValue(builder, false);   // close without saving
        builder.Close();
        shell.Close();
        Session.End();
    }

    static void Quiet(Control shell)
    {
        foreach (var plot in All<ScottPlot.WinForms.FormsPlot>(shell)) plot.Enabled = false;
        ChartTheme.HideChartTip(shell);
        Application.DoEvents();
    }

    static void Snap(Form f, string name)
    {
        f.Refresh();
        Application.DoEvents();
        var b = new Bitmap(f.Width, f.Height);
        using (var g = Graphics.FromImage(b)) { var hdc = g.GetHdc(); PrintWindow(f.Handle, hdc, 2); g.ReleaseHdc(hdc); }
        var file = $"p2-{name}-{_mode}.png";
        b.Save(Path.Combine(_out, file), ImageFormat.Png);
        b.Dispose();
        Log.AppendLine(file);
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
