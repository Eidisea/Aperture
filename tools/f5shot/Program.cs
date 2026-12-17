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
using Aperture_CRM.Views.Shared.Components;
using Aperture_CRM.Views.Shared;
using Aperture_CRM.Views.Shared.Base;
using Aperture_CRM.Models.AdminClient.StoreAdministration;
using Aperture_CRM.Models.Manager.ReportsAndAnalytics;
using Aperture_CRM.Models.Shared.Auth;
using Aperture_CRM.Models.Shared.Common;
using Aperture_CRM.Models.Shared.MessageStaff;
using Aperture_CRM.Models.Shared.ReportsAndAnalytics;
using Aperture_CRM.Models.SuperAdmin.PlatformAdministration;
using Aperture_CRM.Views.Shared.CustomerManagement.LogCustomerInteraction;
using Aperture_CRM.Views.Shared.CustomerManagement.RecordCustomerTransaction;

// Frontend pass F5: Record sale with a serial on a product line (and none on a service line) and a refused quantity; the sale f5beh
// voided (serial, reason and note); Void sale's reason chips (none picked, refused, picked with a note: never saved); an inquiry's
// Mark converted with the customer's receipts and a refused receipt (a made-up 400). Against 7199; nothing is written.
// Args: 100|150 <out folder>. "100" makes the thread DPI-unaware before anything loads, so the window renders at 96 DPI.
// Also writes white.txt: the share of pure #FFFFFF pixels in each shot (D3: no pure-white surface).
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
        _out = args.Length > 1 ? args[1] : Path.Combine(Path.GetTempPath(), "f5shot");
        if (_mode == "100") SetThreadDpiAwarenessContext((IntPtr)(-1));
        Directory.CreateDirectory(_out);
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
        Application.ThreadException += (o, e) => { Log.AppendLine("UI EXCEPTION " + e.Exception); Flush(); };
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Environment.CurrentDirectory = AppDomain.CurrentDomain.BaseDirectory;
        UiTheme.LoadFonts();
        var h = new HttpClient(new FakeHandler()) { BaseAddress = new Uri("https://localhost:7199/"), Timeout = TimeSpan.FromSeconds(180) };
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

    static T Find<T>(Control root, string name) where T : Control => root.Controls.Find(name, true).OfType<T>().FirstOrDefault();

    static Func<HttpRequestMessage, HttpResponseMessage> Fake;
    sealed class FakeHandler : DelegatingHandler
    {
        public FakeHandler() : base(new HttpClientHandler()) { }
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage r, System.Threading.CancellationToken ct) =>
            Fake?.Invoke(r) is HttpResponseMessage m ? Task.FromResult(m) : base.SendAsync(r, ct);
    }

    static object Line(RecordSalePanel p, int i) => ((System.Collections.IList)p.GetType().GetField("_lines", Any).GetValue(p))[i];
    static T L<T>(object line, string field) where T : Control => (T)line.GetType().GetField(field).GetValue(line);
    static void PickLine(RecordSalePanel p, object line, PickItem item)
    {
        SearchPicker.SetPicked(L<ComboBox>(line, "Item"), item);
        p.GetType().GetMethod("LineChanged", Any).Invoke(p, new[] { line });
    }

    static async Task RunAsync()
    {
        await SignIn("aperture.admin");
        var shell = NewShell();
        await Task.Delay(3000);
        var sales = new RecordCustomerTransactionClient();
        var opens = (await ApiClient.GetAsync<Paged<InquiryView>>("tenant/inquiries?status=Open&page=1&size=50")).Items.Where(q => string.IsNullOrEmpty(q.WaitlistStatus)).ToList();
        var open = opens.First();
        foreach (var q in opens)   // a customer with recorded receipts, so Mark converted has some to list
            if ((await sales.ReceiptsOfAsync(q.CustomerId)).Count > 0) { open = q; break; }
        var all = (await ApiClient.GetAsync<Paged<AvailabilityView>>("tenant/availability?includeServices=true&page=1&size=200")).Items;
        var product = all.First(a => a.Kind != "Service" && a.QuantityOnHand >= 2);
        var service = all.First(a => a.Kind == "Service");

        // Record sale: a product line (with its serial box) and a service line (none)
        var rec = new RecordSalePanel(new PickItem(open.CustomerId, open.CustomerName, null, "Contact") { ShowInitials = true });
        shell.OpenPanel(rec);
        await Task.Delay(3500);
        var first = Line(rec, 0);
        PickLine(rec, first, sales.SalePick(product));
        L<TextBox>(first, "Amount").Text = "8,500.00";
        L<TextBox>(first, "Serial").Text = "AM100D-2318-0457";
        rec.GetType().GetMethod("lnkAddItem_Click", Any).Invoke(rec, new object[] { null, EventArgs.Empty });
        var second = Line(rec, 1);
        PickLine(rec, second, sales.SalePick(service));
        L<TextBox>(second, "Amount").Text = "1,200.00";
        await Task.Delay(800);
        Snap(shell, "record-sale-serial");
        L<TextBox>(first, "Qty").Text = "1000";
        Find<Button>(rec, "btnSave").PerformClick();
        await Task.Delay(1200);
        Snap(shell, "record-sale-qty-error");
        rec.ClosePanel();
        await Task.Delay(800);

        // the sale f5beh recorded and voided: its serial on the line, the reason and note in the callout
        var harness = (await ApiClient.GetAsync<SalePage>("tenant/sales?q=F5-CHECK&page=1&size=5")).Items.FirstOrDefault();
        if (harness != null) await Panel(shell, new SalePanel(harness.ReceiptNo), "sale-voided-serial");
        else Log.AppendLine("no F5-CHECK sale: run f5beh first");

        // Void sale: the chips, a refused save, then a reason and a note (not saved)
        var recent = (await ApiClient.GetAsync<SalePage>("tenant/sales?status=Recorded&page=1&size=1")).Items.First();
        var dialog = new VoidSaleDialog(recent.ReceiptNo) { StartPosition = FormStartPosition.Manual, Location = new Point(40, 40) };
        dialog.Show(shell);
        await Task.Delay(1500);
        Snap(dialog, "void-dialog");
        Find<Button>(dialog, "btnSave").PerformClick();
        await Task.Delay(1000);
        Snap(dialog, "void-dialog-no-reason");
        ChipGroup.SelectChip(Find<FlowLayoutPanel>(dialog, "flpReason"), "Customer returned it");
        Find<TextBox>(dialog, "txtVoidNote").Text = "Lens hood was missing from the box";
        await Task.Delay(600);
        Snap(dialog, "void-dialog-picked");
        dialog.Close();
        await Task.Delay(800);

        // Mark converted: the customer's receipts, and a refused receipt (a made-up 400: the inquiry doesn't change)
        var ip = new InteractionPanel(InteractionPanel.Inquiry, open.InquiryId);
        shell.OpenPanel(ip);
        await Task.Delay(5000);
        Snap(shell, "inquiry-converted-picker");
        var pick = Find<ComboBox>(ip, "cboConvertedReceiptNo");
        if (pick.Items.Count > 1) pick.SelectedIndex = 1;
        Fake = r => r.Method == HttpMethod.Put && r.RequestUri.AbsolutePath.Contains("/tenant/inquiries/")
            ? new HttpResponseMessage((System.Net.HttpStatusCode)400) { Content = new StringContent(
                "{\"status\":400,\"errors\":{\"convertedReceiptNo\":[\"OR S-2026-0099 is not a recorded sale for this customer.\"]}}", Encoding.UTF8, "application/problem+json") } : null;
        Find<Button>(ip, "btnSave").PerformClick();
        await Task.Delay(1500);
        Fake = null;
        Snap(shell, "inquiry-converted-error");
        ip.ClosePanel();
        await Task.Delay(800);
        shell.Close();
        Session.End();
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

    static void Snap(Form f, string name)
    {
        f.Refresh();
        Application.DoEvents();
        using (var shot = Grab(f.Handle))
        {
            var file = $"f5-{name}-{_mode}.png";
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
