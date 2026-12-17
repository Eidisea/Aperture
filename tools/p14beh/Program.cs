using System;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Reflection;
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
using Aperture_CRM.Models.Shared.MessageStaff;
using Aperture_CRM.Models.Shared.ReportsAndAnalytics;
using Aperture_CRM.Models.SuperAdmin.PlatformAdministration;
using Aperture_CRM.Views.Shared.ReportsAndAnalytics.GeneratePdfReport;
using Aperture_CRM.Views.Shared.ReportsAndAnalytics.ViewBiDashboard;

// Phase 14 behavior checks, text only: the shell sits off-screen at -6000,-6000 and nothing is captured or looked at.
// arg 0: the user (manager2 = tenant B, Standard; manager = tenant A, Basic).
static class Program
{
    const BindingFlags Any = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;
    static int _fails, _passes;

    static void Check(string name, bool ok, string info = "")
    {
        if (ok) _passes++; else _fails++;
        Console.WriteLine((ok ? "PASS " : "FAIL ") + name + (ok ? "" : "  -> " + info));
    }

    static async Task<bool> WaitFor(Func<bool> done, int seconds = 90)
    {
        var until = DateTime.Now.AddSeconds(seconds);
        while (DateTime.Now < until) { if (done()) { await Task.Delay(300); return true; } await Task.Delay(200); }
        return false;
    }

    static T Find<T>(Control root, string name) where T : Control => root.Controls.Find(name, true).OfType<T>().FirstOrDefault();
    static string Chips(Control v, string flp) => string.Join(", ", Find<FlowLayoutPanel>(v, flp).Controls.OfType<RadioButton>().Where(r => r.Visible).Select(r => r.Text));   // since phase 3 the chips are in the designer; a chip not in the plan is hidden

    [STAThread]
    static void Main(string[] args)
    {
        Console.OutputEncoding = System.Text.Encoding.UTF8;
        var user = args.Length > 0 ? args[0] : "manager2";
        UiTheme.LoadFonts();
        var h = new HttpClient { BaseAddress = new Uri("https://localhost:7199/"), Timeout = TimeSpan.FromSeconds(300) };
        h.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        typeof(ApiClient).GetField("Http", Any).SetValue(null, h);
        var seed = JObject.Parse(File.ReadAllText(@"C:\Users\User\Desktop\IT13 Visual Programming\03 Source Code\Aperture CRM\Aperture.api\appsettings.Development.json"))
            ["SeedUsers"].First(u => (string)u["Username"] == user);
        Session.Start(ApiClient.PostAsync<LoginResponse>("auth/login", new LoginRequest { Username = user, Password = (string)seed["Password"] }).GetAwaiter().GetResult());
        Console.WriteLine($"signed in as {user} · {Session.CompanyName} · plan {Session.PlanCode}");

        var shell = new MainShellForm
        {
            StartPosition = FormStartPosition.Manual, Location = new System.Drawing.Point(-6000, -6000),
            Size = new System.Drawing.Size(1600, 950), ShowInTaskbar = false, WindowState = FormWindowState.Normal
        };
        shell.Shown += async (o, e) =>
        {
            try { await Run(shell); }
            catch (Exception ex) { _fails++; Console.WriteLine("CRASH " + ex); }
            shell.Close();
        };
        Application.Run(shell);
        Console.WriteLine($"{_passes}/{_passes + _fails} passed");
    }

    static async Task Run(MainShellForm shell)
    {
        await Task.Delay(3000);
        var rep = shell.Open(Feature.Reports) as GeneratePdfReportView;
        Check("Reports opens", rep != null);
        if (rep == null) return;
        var preview = Find<Label>(rep, "lblPreview");
        await WaitFor(() => preview.Text.Length > 0 && preview.Text != "Counting…");
        var chips = Chips(rep, "flpReport");
        Console.WriteLine($"  report chips: {chips} · period chips: {Chips(rep, "flpPeriod")}");

        if (Session.PlanCode == "BASIC")
        {
            Check("Basic store: no BI chip on Reports", !chips.Contains("BI report"), chips);
            return;
        }
        Check("Standard store: the BI chip is there", chips.Contains("BI report"), chips);

        // BI with This year: the preview line, then Export PDF
        ChipGroup.SelectChip(Find<FlowLayoutPanel>(rep, "flpReport"), "BI report");
        ChipGroup.SelectChip(Find<FlowLayoutPanel>(rep, "flpPeriod"), "This year");
        await WaitFor(() => preview.Text.Contains("KPIs"));
        Console.WriteLine($"  BI, This year: '{preview.Text}' · '{Find<Label>(rep, "lblPreviewHelp").Text}' · help '{Find<Label>(rep, "lblReportHelp").Text}'");
        Check("BI preview line: 7 KPIs · 6 graphs · … at risk · … actions", preview.Text.StartsWith("7 KPIs · 6 graphs · ") && preview.Text.Contains(" at risk") && preview.Text.Contains("action"), preview.Text);
        var btn = Find<Button>(rep, "btnExport");
        Check("Export PDF is enabled for BI", btn.Enabled);
        var ok = await rep.ExportAsync();
        var path = rep.SavedPath;
        var saved = Find<Control>(rep, "pnlSaved");
        Check($"Export PDF saves the BI report: {Path.GetFileName(path)} ({(path != null && File.Exists(path) ? new FileInfo(path).Length : 0):N0} bytes)",
            ok && path != null && File.Exists(path) && path.StartsWith(GeneratePdfReportView.Folder) && Path.GetFileName(path).Contains("BI report"), path);
        var savedText = string.Join(" ", saved.Controls.OfType<Control>().Select(c => c.Text).Where(t => !string.IsNullOrEmpty(t)));
        Check($"the saved message with Open: '{savedText}'", saved.Visible && savedText.Contains("Editing is locked") && savedText.Contains("Open"), savedText);
        var head = path != null ? File.ReadAllBytes(path).Take(5).ToArray() : new byte[0];
        Check("the file is a PDF", System.Text.Encoding.ASCII.GetString(head) == "%PDF-");

        // the operational report still exports
        ChipGroup.SelectChip(Find<FlowLayoutPanel>(rep, "flpReport"), "Operational report");
        await WaitFor(() => preview.Text.Contains("interaction"));
        Console.WriteLine($"  Operational, This year: '{preview.Text}'");
        Check("Operational preview still shows interactions and sales", preview.Text.Contains("interaction") && preview.Text.Contains("sale"));

        // the dashboard's Export BI report opens Reports with BI already picked and the dashboard's period
        var dash = shell.Open(Feature.BusinessIntelligence) as ViewBiDashboardView;
        await WaitFor(() => dash.Data != null);
        typeof(ViewBiDashboardView).GetMethod("btnExport_Click", Any).Invoke(dash, new object[] { null, EventArgs.Empty });
        var rep2 = shell.Controls.Find("pnlContent", true).First().Controls.OfType<GeneratePdfReportView>().FirstOrDefault(v => v.Visible);
        await WaitFor(() => rep2 != null && Find<Label>(rep2, "lblPreview").Text.Contains("KPIs"));
        var r = rep2?.Range();
        Console.WriteLine($"  from the dashboard: report '{rep2?.Report}', period '{rep2?.Period}' {r?.From:yyyy-MM-dd} to {r?.To:yyyy-MM-dd} · '{Find<Label>(rep2, "lblPreview").Text}'");
        Check("Export BI report opens Reports with BI picked and the dashboard's period",
            rep2 != null && rep2.Report == "BI report" && rep2.Period == "Custom" && r?.From == dash.Data.From.Date && r?.To == dash.Data.To.Date);
    }
}
