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

// U8/U9 live check against backend 05 (B1 messaging, B2 email blocks) on the test API 7199, read-only: nothing is sent or
// saved (opening a conversation marks it read, which is all). Signs in as manager.main and aperture.admin (tenant C).
// Args: 100|150 <out folder>. Writes PASS/FAIL lines to stdout and shots u89-*.png.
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
        _out = args.Length > 1 ? args[1] : Path.Combine(Path.GetTempPath(), "u89beh");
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

    static int _fails;
    static void Check(string name, bool ok, string detail = "")
    {
        Console.WriteLine($"{(ok ? "PASS" : "FAIL")}  {name}" + (detail.Length > 0 ? "  -- " + detail : ""));
        if (!ok) _fails++;
    }

    static T Field<T>(object o, string name) => (T)o.GetType().GetField(name, Any).GetValue(o);

    static async Task RunAsync()
    {
        // ---------- U9: Messages (manager) ----------
        await SignIn("manager.main");
        var shell = NewShell();
        await Task.Delay(8000);
        Check("B1 probe turns messaging on", Features.MessagingReady);
        Check("Messages is in the rail", Features.Has(Feature.Messages));
        var bell = shell.Controls.Find("btnBell", true).FirstOrDefault();
        Check("bell is shown", bell != null && bell.Visible);
        var notes = await new Aperture_CRM.Views.Shared.MessageStaff.MessageStaffClient().NotificationsAsync(size: 8);
        Check("notifications load", notes != null, $"total={notes?.Total} unread={notes?.Unread}");
        var view = shell.Open(Feature.Messages) as Aperture_CRM.Views.Shared.MessageStaff.MessagesView;
        Check("Messages opens", view != null);
        await Task.Delay(5000);
        Quiet(shell);
        var list = view == null ? null : All<Control>(view).FirstOrDefault(c => c.Name == "lstConversations");
        var items = list == null ? null : Field<System.Collections.IList>(list, "_items");
        Check("conversations listed", items != null && items.Count > 0, $"count={items?.Count}");
        var title = view == null ? null : All<Label>(view).FirstOrDefault(c => c.Name == "lblThreadTitle");
        Check("a conversation is open", title != null && !string.IsNullOrWhiteSpace(title.Text), title?.Text ?? "");
        var thread = view == null ? null : All<Control>(view).FirstOrDefault(c => c.Name == "pnlThread");
        var msgs = thread == null ? null : Field<System.Collections.IList>(thread, "_messages");
        Check("its messages load", msgs != null, $"count={msgs?.Count}");
        Snap(shell, "messages");
        // the pill composer: empty (muted plane, "Message..." hint), then with text (amber plane), never sent
        var pill = view == null ? null : All<Control>(view).FirstOrDefault(c => c.Name == "pnlComposer");
        var box = pill == null ? null : All<TextBox>(pill).FirstOrDefault(c => c.Name == "txtMessage");
        var hint = pill == null ? null : All<Label>(pill).FirstOrDefault(c => c.Name == "lblMessageHint");
        Check("the pill composer is one 36 px line with its hint", pill != null && box != null && hint != null && hint.Visible
            && pill.Height == pill.LogicalToDeviceUnits(36), $"pill={pill?.Height} hint={hint?.Visible}");
        if (box != null)
        {
            box.Text = "Draft only, not sent";
            await Task.Delay(300);
            Check("typing hides the hint", !hint.Visible);
            box.Text = "Line one\r\nLine two\r\nLine three\r\nLine four\r\nLine five";
            await Task.Delay(300);
            var four = pill.Height;
            Check("the pill grows to four lines at most", four > pill.LogicalToDeviceUnits(36) && four < pill.LogicalToDeviceUnits(36) * 4, $"height={four}");
            box.Text = "On my way with the 70-200 for the weekend shoot";
            await Task.Delay(300);
            Snap(shell, "messages-typing");
            // the emoji picker: opens above the pill; picking one adds it at the caret
            var emojiBtn = All<Control>(pill).FirstOrDefault(c => c.Name == "btnEmoji");
            try { typeof(Aperture_CRM.Views.Shared.MessageStaff.PillComposer).GetMethod("ShowEmoji", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).Invoke(pill, null); }
            catch (Exception ex) { Check("the smiley opens the emoji picker", false, (ex.InnerException ?? ex).ToString().Split('\n')[0] + " | " + (ex.InnerException ?? ex).StackTrace?.Split('\n').FirstOrDefault()); }
            await Task.Delay(400);
            var picker = Field<ToolStripDropDown>(pill, "_picker");
            Check("the smiley opens the emoji picker", emojiBtn != null && picker != null && picker.Visible);
            if (picker != null) SnapMenu(picker, "messages-emoji");
            box.Text = "";
            await Task.Delay(200);
        }
        var staff = await new Aperture_CRM.Views.Shared.MessageStaff.MessageStaffClient().StaffAsync();
        Check("staff list for New message", staff != null && staff.Count > 0, $"count={staff?.Count}");
        if (bell is Button b)
        {
            typeof(MainShellForm).GetMethod("btnBell_Click", Any).Invoke(shell, new object[] { b, EventArgs.Empty });
            var bm = (ContextMenuStrip)typeof(MainShellForm).GetField("_bellMenu", Any).GetValue(shell);
            for (var waited = 0; waited < 15000 && !(bm.Visible && bm.Items.Count > 0); waited += 250) await Task.Delay(250);   // it fetches first (cloud DB)
            await Task.Delay(400);
            Check("bell menu opens with lines", bm != null && bm.Visible && bm.Items.Count > 0, $"items={bm?.Items.Count}: " + string.Join(" | ", bm?.Items.Cast<ToolStripItem>().Take(6).Select(i => i.Text) ?? new string[0]));
            if (bm != null) SnapMenu(bm, "bell");
        }
        shell.Close();
        Session.End();
        Features.MessagingReady = false;

        // ---------- U8: email builder (admin) ----------
        await SignIn("aperture.admin");
        shell = NewShell();
        await Task.Delay(7000);
        var settings = shell.Open(Feature.StoreSettings) as Aperture_CRM.Views.AdminClient.StoreAdministration.ConfigureStoreSettings.ConfigureStoreSettingsView;
        await Task.Delay(3000);
        settings?.ShowTab("Email");
        await Task.Delay(5000);
        var build = shell.Controls.Find("btnBuildBlocks", true).FirstOrDefault();
        Check("B2 probe shows Build with blocks", build != null && build.Visible);
        Quiet(shell);
        Snap(shell, "settings-email");
        var templates = await new Aperture_CRM.Views.Manager.ReportsAndAnalytics.ManageRetentionActions.RetentionEmailClient().TemplatesAsync(false);
        Check("templates load", templates != null && templates.Count > 0, $"count={templates?.Count}");
        var t = templates?.FirstOrDefault();
        if (t != null)
        {
            var ec = new Aperture_CRM.Views.AdminClient.StoreAdministration.ConfigureStoreSettings.EmailBuilderClient();
            var set = await ec.BlocksAsync(t.TemplateId);
            Check("blocks load for " + t.Name, set != null, $"blocks={set?.Blocks?.Count} previewText={set?.PreviewText}");
            var form = new Aperture_CRM.Views.AdminClient.StoreAdministration.ConfigureStoreSettings.EmailBuilderForm(t) { StartPosition = FormStartPosition.Manual, Location = new Point(0, 0) };
            form.Show(shell);
            await Task.Delay(9000);
            var state = All<Label>(form).FirstOrDefault(c => c.Name == "lblPreviewState");
            var msg = All<Label>(form).FirstOrDefault(c => c.Name == "lblBuilderMessage");
            Check("builder opens with a draft preview", state != null && state.Text.StartsWith("Draft"), $"state='{state?.Text}' message='{msg?.Text}'");
            Snap(form, "builder");
            var risk = JObject.Parse((await ApiClient.GetAsync<JObject>("tenant/customers?page=1&size=5")).ToString());
            var cid = (int?)risk["items"]?.First?["customerId"];
            if (cid != null)
            {
                try
                {
                    var p = await ec.PreviewForAsync(t.TemplateId, cid.Value);
                    Check("real preview for a customer", p != null, $"html={(p?.Html == null ? "none (plain text)" : p.Html.Length + " chars")} to={(p?.To == null ? "none" : "set")}");
                }
                catch (ApiException ex) { Check("real preview answers (refusal is fine)", ex.Field != null || ex.Message.Length > 0, ex.Message); }
            }
            form.Close();
        }
        shell.Close();
        Session.End();
        Console.WriteLine(_fails == 0 ? "ALL PASSED" : $"{_fails} FAILED");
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

    static void SnapMenu(ToolStripDropDown menu, string name)
    {
        if (!menu.Visible) { Log.AppendLine($"{name}: not shown"); Flush(); return; }
        menu.Refresh();
        Application.DoEvents();
        using (var shot = Grab(menu.Handle)) shot.Save(Path.Combine(_out, $"u89-{name}-{_mode}.png"), ImageFormat.Png);
        Log.AppendLine($"u89-{name}-{_mode}.png");
        menu.Close();
        Flush();
    }

    static void Snap(Form f, string name)
    {
        f.Refresh();
        Application.DoEvents();
        using (var shot = Grab(f.Handle))
        {
            var file = $"u89-{name}-{_mode}.png";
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
