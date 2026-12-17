using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Reflection;
using System.Runtime.InteropServices;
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
using Aperture_CRM.Views.AdminClient.StoreAdministration.ConfigureStoreSettings;
using Aperture_CRM.Views.Manager.ReportsAndAnalytics.ManageRetentionActions;

// Phase 8 behavior checks, text only (tools\checks\Check-EmailUi.ps1 runs it against a test API with the stand-in Gmail). The shell
// sits off-screen; clicks are posted as WM_LBUTTONDOWN/UP. Signs in as lenslight.admin (tenant B, Admin Client: Store settings), then manager2 (Manager: Retention).
// Args: idA idB nameA nameB (two at-risk customers with consent and an email, no pending action).
// Done when: Store settings shows the Email tab, Connected and the templates; At risk has the tick and "Can't email" columns; ticking
// the two rows (one per search) enables "Email offer (2)"; the panel says 2 of 2, shows the test banner and a preview routed to the
// test address; Send gives two Sent results; the action panel shows the email; Log action doesn't offer "Email offer".
static class Program
{
    const BindingFlags Any = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;
    [DllImport("user32.dll")] static extern bool PostMessage(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam);
    const int WM_LBUTTONDOWN = 0x0201, WM_LBUTTONUP = 0x0202, MK_LBUTTON = 0x0001;
    static int _fails, _passes;
    static MainShellForm _shell;
    static string[] _args;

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
    static void Invoke(object target, string method, params object[] args) => target.GetType().GetMethod(method, Any).Invoke(target, args);
    static void PostClick(Control c) => PostClick(c, new Point(c.Width / 2, c.Height / 2));

    [STAThread]
    static void Main(string[] args)
    {
        _args = args;
        Console.OutputEncoding = System.Text.Encoding.UTF8;
        UiTheme.LoadFonts();
        var h = new HttpClient { BaseAddress = new Uri("https://localhost:7199/"), Timeout = TimeSpan.FromSeconds(300) };
        h.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        typeof(ApiClient).GetField("Http", Any).SetValue(null, h);
        RunAs("lenslight.admin", AdminPart);   // Store settings is the Admin Client's
        RunAs("manager2", ManagerPart);         // Retention is the Manager's
        Console.WriteLine($"\n{_passes}/{_passes + _fails} passed");
    }

    static void RunAs(string user, Func<Task> part)
    {
        var seed = JObject.Parse(File.ReadAllText(@"C:\Users\User\Desktop\IT13 Visual Programming\03 Source Code\Aperture CRM\Aperture.api\appsettings.Development.json"))
            ["SeedUsers"].First(u => (string)u["Username"] == user);
        Session.Start(ApiClient.PostAsync<LoginResponse>("auth/login", new LoginRequest { Username = user, Password = (string)seed["Password"] }).GetAwaiter().GetResult());
        Console.WriteLine($"\nsigned in as {user} · {Session.CompanyName} · plan {Session.PlanCode} · role {Session.Role}");
        _shell = new MainShellForm
        {
            StartPosition = FormStartPosition.Manual, Location = new Point(-6000, -6000),
            Size = new Size(1600, 950), ShowInTaskbar = false, WindowState = FormWindowState.Normal
        };
        _shell.Shown += async (o, e) =>
        {
            try { await Task.Delay(2000); await part(); }
            catch (Exception ex) { _fails++; Console.WriteLine("CRASH " + ex); }
            _shell.Close();
        };
        Application.Run(_shell);
    }

    static async Task AdminPart()
    {

        // ---------- connect the stand-in Gmail the way the client does, minus the browser ----------
        var signIn = new GmailSignIn();
        signIn.Listen();
        await ApiClient.PostAsync<JObject>("tenant/email/connect/start", new { redirectUri = signIn.RedirectUri, codeChallenge = signIn.CodeChallenge, state = signIn.State });
        var connected = await ApiClient.PostAsync<EmailStatus>("tenant/email/connect/finish", new { code = "fake-code", codeVerifier = signIn.CodeVerifier, redirectUri = signIn.RedirectUri });
        Check("connect (stand-in Gmail): Connected", connected.Connection == "Connected", connected.Connection);

        // ---------- Store settings › Email ----------
        Console.WriteLine("\n== Store settings › Email");
        var settings = _shell.Open(Feature.StoreSettings) as ConfigureStoreSettingsView;
        await Task.Delay(1500);
        var tabs = Find<TabControl>(settings, "tabSettings");
        Check("the Email tab is there for the Admin Client", tabs != null && tabs.TabPages.Cast<TabPage>().Any(t => t.Text == "Email"), string.Join(",", tabs?.TabPages.Cast<TabPage>().Select(t => t.Text) ?? new string[0]));
        settings.ShowTab("Email");
        var status = Find<Label>(settings, "lblGmailStatus");
        var templates = Find<ListBox>(settings, "lstTemplates");
        await WaitFor(() => status != null && status.Text.Length > 0 && templates.Items.Count > 0);
        Console.WriteLine($"  status: '{status?.Text}' · templates: {string.Join(", ", templates?.Items.Cast<object>() ?? new object[0])}");
        Check("the status line says Connected … by Rhea Domingo", status != null && status.Text.StartsWith("Connected") && status.Text.Contains("by "), status?.Text);
        Check("the templates list shows the starter template", templates != null && templates.Items.Count >= 1);
        Check("Disconnect shows while connected", Find<Button>(settings, "btnDisconnect")?.Visible == true);

    }

    static async Task ManagerPart()
    {
        int idA = int.Parse(_args[0]), idB = int.Parse(_args[1]);
        string nameA = _args[2], nameB = _args[3];
        // ---------- Retention › At risk ----------
        Console.WriteLine("\n== Retention › At risk");
        var retention = _shell.Open(Feature.Retention) as ManageRetentionActionsView;
        retention.ShowTab("At risk");
        var risk = retention.AtRisk;
        var grid = Find<DataGridView>(risk, "dgvMain");
        var btnOffer = Find<Button>(risk, "btnEmailOffer");
        await WaitFor(() => grid.Rows.Count > 0);
        await Task.Delay(1500);
        var pick = grid.Columns["colPick"]; var why = grid.Columns["colEmail"];
        Check("the tick and \"Email consent\" columns show (Standard, Admin Client)", pick.Visible && why.Visible && why.HeaderText == "Email consent");
        Check("Email offer shows and is off with nothing ticked", btnOffer.Visible && !btnOffer.Enabled, $"visible {btnOffer.Visible} enabled {btnOffer.Enabled}");
        var reasons = grid.Rows.Cast<DataGridViewRow>().Select(r => r.Cells[why.Index].Value as string).Where(s => !string.IsNullOrEmpty(s)).GroupBy(s => s).Select(g => $"{g.Key}×{g.Count()}").ToList();
        Console.WriteLine("  reasons on page 1: " + string.Join(", ", reasons));
        Check("Email consent says Opted in / No consent (and the dimmed tick says why)", reasons.Count > 0
            && reasons.All(s => new[] { "Opted in", "No consent", "Unsubscribed", "No email", "Inactive" }.Any(k => s.StartsWith(k + "×")))
            && grid.Rows.Cast<DataGridViewRow>().Where(r => (r.Cells[why.Index].Value as string) == "No consent").All(r => r.Cells[pick.Index].ToolTipText == "No email consent"));

        async Task Tick(int id, string name)
        {
            ((IListHost)risk).OnSearch(name);
            await WaitFor(() => grid.Rows.Cast<DataGridViewRow>().Any(r => (r.DataBoundItem as Aperture_CRM.Models.Manager.ReportsAndAnalytics.RiskListRow)?.CustomerId == id));
            await Task.Delay(1200);   // the recipients call fills the cells after the rows
            var row = grid.Rows.Cast<DataGridViewRow>().First(r => (r.DataBoundItem as Aperture_CRM.Models.Manager.ReportsAndAnalytics.RiskListRow)?.CustomerId == id);
            grid.FirstDisplayedScrollingRowIndex = row.Index;
            var rect = grid.GetCellDisplayRectangle(pick.Index, row.Index, false);
            PostClick(grid, new Point(rect.X + rect.Width / 2, rect.Y + rect.Height / 2));
            await WaitFor(() => Equals(row.Cells[pick.Index].Value, true), 5);
            Check($"ticking {name} ticks the row", Equals(row.Cells[pick.Index].Value, true), $"cell {row.Cells[pick.Index].Value} · reason '{row.Cells[why.Index].Value}'");
        }
        await Tick(idA, nameA);
        await Tick(idB, nameB);
        Check("the button reads Email offer (2) and is on", btnOffer.Text == "Email offer (2)" && btnOffer.Enabled, $"'{btnOffer.Text}' enabled {btnOffer.Enabled}");

        // ---------- the Email offer panel ----------
        Console.WriteLine("\n== Email offer panel");
        PostClick(btnOffer);
        await WaitFor(() => SidePanel() is EmailOfferPanel);
        var panel = SidePanel() as EmailOfferPanel;
        Check("Email offer opens the panel", panel != null);
        if (panel == null) return;
        var recipients = Find<Label>(panel, "lblRecipients");
        var preview = Find<TextBox>(panel, "txtPreview");
        await WaitFor(() => recipients.Text.Length > 0 && preview.Text.StartsWith("To:"));
        Console.WriteLine($"  '{recipients.Text}'\n  banner: '{Find<Label>(panel, "lblTestMode").Text}'\n  limits: '{Find<Label>(panel, "lblLimits").Text}'\n  preview:\n    " + preview.Text.Replace("\r\n", "\n    "));
        Check("it says 2 of 2 can be emailed", recipients.Text.StartsWith("2 of 2"), recipients.Text);
        Check("the test-mode banner shows", Find<Label>(panel, "lblTestMode").Visible);
        Check("the preview has To, a Subject and the unsubscribe line", preview.Text.StartsWith("To:") && preview.Text.Contains("Subject:") && preview.Text.ToLowerInvariant().Contains("unsubscribe"));
        Check("with no voucher yet, the preview shows [voucher code] and [end date]", preview.Text.Contains("[voucher code]") && preview.Text.Contains("[end date]"), preview.Text);
        var cboPreview = Find<ComboBox>(panel, "cboPreview");
        Find<TextBox>(panel, "txtVoucher").Text = "COMEBACK10";
        Find<DateTimePicker>(panel, "dtpValid").Checked = true;
        Invoke(panel, "Offer_Leave", panel, EventArgs.Empty);   // as when the voucher box loses focus
        await WaitFor(() => preview.Text.Contains("COMEBACK10"), 15);
        Check("the preview fills in the voucher code", preview.Text.Contains("COMEBACK10"), preview.Text);
        cboPreview.SelectedIndex = 1; Invoke(panel, "cboPreview_SelectionChangeCommitted", panel, EventArgs.Empty);
        var head = preview.Text.Split('\n');
        Console.WriteLine("  second preview: " + head[0].Trim() + " / " + head[1].Trim());
        Check("the second customer's preview goes to the test address with [TEST for …]", preview.Text.Contains("[TEST for"), head[1]);
        Check("one preview per customer", cboPreview.Items.Count == 2, cboPreview.Items.Count.ToString());

        Find<ComboBox>(panel, "cboSource").SelectedIndex = 5;   // At-risk customers
        Find<TextBox>(panel, "txtWhy").Text = "Two high-value customers past their usual cycle; a voucher brings them back.";
        var btnSave = Find<Button>(panel, "btnSave");
        Check("Send offers is on", btnSave.Visible && btnSave.Enabled && btnSave.Text == "Send offers", $"'{btnSave.Text}' {btnSave.Enabled}");
        PostClick(btnSave);
        await WaitFor(() => panel.IsSaved, 60);
        var results = Find<ListBox>(panel, "lstResults");
        Console.WriteLine("  results: " + string.Join(" | ", results.Items.Cast<object>()));
        Console.WriteLine("  footer: " + Find<Label>(panel, "lblMessage")?.Text);
        Check("Send gives two results, both sent", panel.IsSaved && results.Items.Count == 2 && results.Items.Cast<object>().All(i => i.ToString().Contains("sent to")));

        // ---------- the action shows its email; Log action doesn't offer Email offer ----------
        Console.WriteLine("\n== Action panel and Log action");
        var actions = await ApiClient.GetAsync<Paged<RetentionActionView>>($"tenant/retention/actions?customerId={idA}&status=Pending&page=1&size=1");
        var actionId = actions.Items.FirstOrDefault()?.ActionId ?? 0;
        Check("the send logged a Pending Email offer action", actionId > 0 && actions.Items[0].ActionType == "Email offer", actions.Items.FirstOrDefault()?.ActionType);
        _shell.OpenPanel(new ActionPanel(actionId));
        // the key-value rows are painted, not labels: read the list SetKeyValues keeps for the panel
        var info = (Func<string>)(() => { var kv = (SidePanel() as ActionPanel)?.Controls.Find("pnlInfo", true).FirstOrDefault(); return kv == null ? "" : string.Join(" | ", ((List<KeyValuePair<string, string>>)typeof(UiTheme).GetMethod("PairsOf", Any).Invoke(null, new object[] { kv })).Select(x => x.Key + ": " + x.Value)); });
        await WaitFor(() => info().Contains("Sent ·"));
        Console.WriteLine("  " + info());
        Check("the action panel shows the email (Sent · … · to …, Subject)", info().Contains("Sent ·") && info().Contains("Subject"));

        var other = (await ApiClient.GetAsync<RiskPage>("tenant/risk?page=1&size=20&segment=Both")).Items.First(r => r.CustomerId != idA && r.CustomerId != idB);
        _shell.OpenPanel(new LogActionPanel(other, null));
        var cboAction = (Func<ComboBox>)(() => (SidePanel() as LogActionPanel) == null ? null : Find<ComboBox>(SidePanel(), "cboAction"));
        await WaitFor(() => cboAction()?.Items.Count > 1);
        var names = cboAction()?.Items.Cast<object>().Select(i => (i as RetentionActionType)?.Name ?? i.ToString()).ToList() ?? new List<string>();
        Console.WriteLine("  Log action types: " + string.Join(", ", names));
        Check("Log action doesn't offer Email offer", names.Count > 1 && !names.Contains("Email offer"));
    }
}
