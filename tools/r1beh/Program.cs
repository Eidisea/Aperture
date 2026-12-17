using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Reflection;
using System.Threading.Tasks;
using System.Windows.Forms;
using Newtonsoft.Json.Linq;
using Aperture_CRM.Services;
using Aperture_CRM.Services.Offline;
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
using Aperture_CRM.Views.Shared.CustomerManagement.LogCustomerInteraction;
using Aperture_CRM.Views.Shared.CustomerManagement.ManageCustomers;
using Aperture_CRM.Views.Shared.CustomerManagement.RecordCustomerTransaction;

// Revisions R1 behavior checks, text only: the shell sits off-screen at -6000,-6000 and nothing is captured or looked at.
// "Offline" = the client pointed at a URL where nothing listens; "back online" = pointed at the test API again.
static class Program
{
    const BindingFlags Any = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;
    const string Good = "https://localhost:7199/", Bad = "https://localhost:7998/";
    static int _fails, _passes;
    static string _token;
    static readonly JObject Ids = new JObject();

    static void Check(string name, bool ok, string info = "")
    {
        if (ok) _passes++; else _fails++;
        Console.WriteLine((ok ? "PASS " : "FAIL ") + name + (ok ? "" : "  -> " + info));
    }

    static async Task<bool> WaitFor(Func<bool> done, int seconds = 60)
    {
        var until = DateTime.Now.AddSeconds(seconds);
        while (DateTime.Now < until) { if (done()) { await Task.Delay(400); return true; } await Task.Delay(250); }
        return false;
    }

    static T Find<T>(Control root, string name) where T : Control => root.Controls.Find(name, true).OfType<T>().FirstOrDefault();

    static IEnumerable<T> All<T>(Control root) where T : Control
    {
        foreach (Control c in root.Controls)
        {
            if (c is T t) yield return t;
            foreach (var d in All<T>(c)) yield return d;
        }
    }

    static void SetApi(string url)
    {
        var h = new HttpClient { BaseAddress = new Uri(url), Timeout = TimeSpan.FromSeconds(180) };
        h.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        if (_token != null) h.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", _token);
        typeof(ApiClient).GetField("Http", Any).SetValue(null, h);
    }

    static void Dump(string title)
    {
        Console.WriteLine($"  offline.db ({OfflineStore.FilePath}) {title}:");
        foreach (var r in OfflineStore.AllRows())
            Console.WriteLine($"    {r.Table,-19} {r.Kind,-8} IsSynced={(r.IsSynced ? 1 : 0)} Status={r.Status,-9} ClientRowId={r.ClientRowId}" +
                              (r.CustomerClientRowId != null ? $" customer={r.CustomerClientRowId}" : "") +
                              (r.ServerId != null ? $" ServerId={r.ServerId}" : "") + (r.ReceiptNo != null ? $" OR={r.ReceiptNo}" : "") +
                              (r.SyncedAt != null ? $" SyncedAt={r.SyncedAt:HH:mm:ss}" : "") + (r.LastError != null ? $" LastError=\"{r.LastError}\"" : ""));
    }

    static List<(string Name, string Status, string Extra)> GridRows(Control view, string nameCol, string extraCol)
    {
        var g = Find<DataGridView>(view, "dgvMain");
        return g.Rows.Cast<DataGridViewRow>().Select(r => (Convert.ToString(r.Cells[nameCol].Value), Convert.ToString(r.Cells["colStatus"].Value),
            extraCol == null ? "" : Convert.ToString(r.Cells[extraCol].Value))).ToList();
    }

    [STAThread]
    static void Main(string[] args)
    {
        Console.OutputEncoding = System.Text.Encoding.UTF8;
        Application.EnableVisualStyles();
        UiTheme.LoadFonts();
        SetApi(Good);
        var seed = JObject.Parse(File.ReadAllText(@"C:\Users\User\Desktop\IT13 Visual Programming\03 Source Code\Aperture CRM\Aperture.api\appsettings.Development.json"))
            ["SeedUsers"].First(u => (string)u["Username"] == "manager2");
        var login = ApiClient.PostAsync<LoginResponse>("auth/login", new LoginRequest { Username = "manager2", Password = (string)seed["Password"] }).GetAwaiter().GetResult();
        Session.Start(login);
        _token = Session.Token;
        SetApi(Good);
        Console.WriteLine($"signed in as manager2 · {Session.CompanyName} · company {Session.CompanyId} · user {Session.UserId}");

        var shell = new MainShellForm
        {
            StartPosition = FormStartPosition.Manual, Location = new System.Drawing.Point(-6000, -6000),
            Size = new System.Drawing.Size(1600, 950), ShowInTaskbar = false, WindowState = FormWindowState.Normal
        };
        var fld01 = args.Length > 0 && args[0] == "fld01";   // only the FLD-01 checks: no sale, inquiry or oversell is made
        shell.Shown += async (o, e) =>
        {
            try { if (fld01) await RunFld01(shell); else await Run(shell); }
            catch (Exception ex) { _fails++; Console.WriteLine("CRASH " + ex); }
            File.WriteAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "r1-ids.json"), Ids.ToString());
            shell.Close();
        };
        Application.Run(shell);
        Console.WriteLine($"{_passes}/{_passes + _fails} passed");
    }

    // ---------- FLD-01 (revision task 2.3): + Add contact inside Record sale, where Camera system is Required ----------
    // The contacts are named "Revision test <time> sale online|offline"; database\cleanup\Cleanup_TenantB_RevisionTests.sql removes them.
    // The sale itself is never saved.
    static async Task RunFld01(MainShellForm shell)
    {
        await WaitFor(() => Offline.CacheRefreshedAt > DateTime.MinValue, 150);
        var stamp = DateTime.Now.ToString("HHmmss");
        var rnd = new Random();
        string Mobile() => "0999" + rnd.Next(1000000, 9999999);

        // 1. online: the box sends no field values, so the store's Required field doesn't block it
        var name1 = $"Revision test {stamp} sale online";
        var (pick1, error1) = await AddContactInSale(shell, name1, Mobile());
        Check($"+ Add contact in Record sale saves online: {(pick1 != null ? $"customer #{pick1.Value} picked" : $"\"{error1}\"")}",
            pick1 != null && (int)pick1.Value > 0, error1);

        // 2. offline: it waits on this computer, and the upload accepts it when the connection returns
        SetApi(Bad);
        try { await ApiClient.GetAsync<JObject>("ping"); } catch (ApiException) { }
        await WaitFor(() => Offline.IsOffline, 10);
        var name2 = $"Revision test {stamp} sale offline";
        var (pick2, error2) = await AddContactInSale(shell, name2, Mobile());
        var queued = OfflineStore.Rows(OfflineStore.Contacts).LastOrDefault(r => (string)Offline.SummaryOf(r)["name"] == name2);
        SetApi(Good);
        await WaitFor(() => !Offline.IsOffline && Offline.WaitingCount == 0, 80);
        await Task.Delay(1500);
        var row = queued == null ? null : OfflineStore.AllRows().FirstOrDefault(r => r.ClientRowId == queued.ClientRowId);
        Check($"offline, + Add contact waits on this computer and the upload accepts it: " +
              (row == null ? $"nothing queued ({pick2?.Text ?? error2})" : $"Status={row.Status} IsSynced={(row.IsSynced ? 1 : 0)} ServerId={row.ServerId}"),
            row != null && row.IsSynced && row.ServerId != null, row?.LastError ?? error2);
        if (row != null && row.Status == "Issue") Offline.Discard(row);   // tidy this computer's file: a refused contact

        // 3. the new contact is marked as missing Camera system, in its panel and in the Details missing filter
        if (pick1 == null || (int)pick1.Value <= 0) { Check("the new contact shows \"Missing: Camera system\" and is in Details missing", false, "no contact was created online"); return; }
        var id = (int)pick1.Value;
        var cp = new CustomerPanel(id);
        shell.OpenPanel(cp);
        await WaitFor(() => (Find<Label>(cp, "lblMissing")?.Text ?? "").StartsWith("Missing"), 30);
        var missing = Find<Label>(cp, "lblMissing")?.Text;
        cp.ClosePanel();
        var listed = await ApiClient.GetAsync<JObject>($"tenant/customers?page=1&size=25&detailsMissing=true&search={Uri.EscapeDataString(name1)}");
        var inFilter = ((JArray)listed["items"]).Any(x => (int)x["customerId"] == id);
        Check($"the new contact shows \"{missing}\" and the Details missing filter lists it: {inFilter}", missing == "Missing: Camera system" && inFilter, missing);
    }

    /// <summary>Opens Record sale, opens + Add contact (what the picker's "Add contact" row calls), fills it and saves; the sale is closed unsaved.</summary>
    static async Task<(PickItem Pick, string Error)> AddContactInSale(MainShellForm shell, string name, string mobile)
    {
        var sp = new RecordSalePanel((PickItem)null);
        shell.OpenPanel(sp);
        await Task.Delay(2000);
        sp.GetType().GetMethod("ShowNewContact", Any).Invoke(sp, new object[] { true });
        var box = Find<NewContactBox>(sp, "newContact");
        Find<TextBox>(box, "txtNewName").Text = name;
        Find<TextBox>(box, "txtNewMobile").Text = mobile;
        var cbo = Find<ComboBox>(sp, "cboCustomer");
        var err = Find<Label>(box, "errNewContact");
        Find<Button>(box, "btnNewSave").PerformClick();
        await WaitFor(() => SearchPicker.Picked(cbo) != null || (err.Visible && err.Text.Length > 0), 30);
        var pick = SearchPicker.Picked(cbo);
        var error = pick == null ? (err.Visible ? err.Text : "nothing happened") : null;
        Console.WriteLine($"  {name} · {mobile}: {(pick != null ? $"picked {pick.Text} (#{pick.Value})" : $"\"{error}\"")}");
        sp.ClosePanel();
        await Task.Delay(500);
        return (pick, error);
    }

    static async Task Run(MainShellForm shell)
    {
        // ---------- while online: the computer keeps a copy for working offline ----------
        await WaitFor(() => Offline.CacheRefreshedAt > DateTime.MinValue, 150);
        Check($"online: this computer's copy is filled ({OfflineStore.Customers().Count} customers, {OfflineStore.Items().Count} items)",
            OfflineStore.Customers().Count > 0 && OfflineStore.Items().Count > 0);
        var startRows = OfflineStore.AllRows().Count;

        // ---------- 1. the API is unreachable ----------
        SetApi(Bad);
        try { await ApiClient.GetAsync<JObject>("ping"); } catch (ApiException ex) { Console.WriteLine($"  a call while unreachable: \"{ex.Message}\""); }
        await WaitFor(() => Offline.IsOffline, 10);
        Check("API unreachable: the app is offline", Offline.IsOffline);

        // Add contact (the full form; Camera system is Required in this store)
        var stamp = DateTime.Now.ToString("HHmmss");
        var name = "R1 Offline Test " + stamp;
        var mobile = "0917" + new Random().Next(1000000, 9999999);
        var cp = new ContactPanel((int?)null);
        shell.OpenPanel(cp);
        await WaitFor(() => All<RadioButton>(Find<Panel>(cp, "pnlCustomFields")).Any(), 30);
        Find<TextBox>(cp, "txtName").Text = name;
        Find<TextBox>(cp, "txtMobile").Text = mobile;
        var canon = All<RadioButton>(Find<Panel>(cp, "pnlCustomFields")).FirstOrDefault(r => r.Text == "Canon");
        Check("offline Add contact shows the store's custom fields from this computer's copy (Camera system, Required)", canon != null);
        if (canon != null) canon.Checked = true;
        await Task.Delay(900);   // the duplicate-mobile check (this computer's copy only)
        var c0 = OfflineStore.Rows(OfflineStore.Contacts).Count;
        Find<Button>(cp, "btnSave").PerformClick();
        await WaitFor(() => OfflineStore.Rows(OfflineStore.Contacts).Count > c0, 15);
        Console.WriteLine($"  Add contact saved: \"{Find<Label>(cp, "lblMessage")?.Text}\"");
        var contact = OfflineStore.Rows(OfflineStore.Contacts).LastOrDefault();
        Check($"offline Add contact is in offline.db with IsSynced = 0: {name} · {mobile}", contact != null && !contact.IsSynced && contact.Status == "Waiting");
        cp.ClosePanel();
        await Task.Delay(500);

        // Log interaction: an inquiry for that new contact (picked from the offline picker)
        var lp = new LogInteractionPanel((PickItem)null);
        shell.OpenPanel(lp);
        await WaitFor(() => Find<ComboBox>(lp, "cboComplaintType").Items.Count > 0, 30);
        var localPick = Offline.CustomerPicks(mobile).First(p => (int)p.Value < 0);
        SearchPicker.SetPicked(Find<ComboBox>(lp, "cboCustomer"), localPick);
        Find<TextBox>(lp, "txtSubject").Text = "R1 offline test: does the 50mm come with a hood?";
        var i0 = OfflineStore.Rows(OfflineStore.Interactions).Count;
        Find<Button>(lp, "btnSave").PerformClick();
        await WaitFor(() => OfflineStore.Rows(OfflineStore.Interactions).Count > i0, 15);
        Console.WriteLine($"  Log inquiry saved: \"{Find<Label>(lp, "lblMessage")?.Text}\" (customer picked: {localPick.Text} · {localPick.Pill})");
        var inquiry = OfflineStore.Rows(OfflineStore.Interactions).LastOrDefault();
        Check("offline inquiry is in offline.db with IsSynced = 0, pointing at the offline contact",
            inquiry != null && !inquiry.IsSynced && inquiry.CustomerClientRowId == contact?.ClientRowId);
        lp.ClosePanel();
        await Task.Delay(500);

        // Record sale: a service for the new contact, receipt left blank
        var sp = new RecordSalePanel((PickItem)null);
        shell.OpenPanel(sp);
        await WaitFor(() => (Find<TextBox>(sp, "txtReceipt").AccessibleDescription ?? "").Contains(Offline.NumberOnUpload), 30);
        Console.WriteLine($"  receipt placeholder offline: \"{Find<TextBox>(sp, "txtReceipt").AccessibleDescription}\"");
        SearchPicker.SetPicked(Find<ComboBox>(sp, "cboCustomer"), localPick);
        var service = Offline.ItemPicks("", includeServices: true).Concat(OfflineStore.Items().Where(i => i.Kind == "Service").Select(i => Offline.Item(i.ProductId)))
            .First(i => i.Kind == "Service");
        var line = Find<Panel>(sp, "pnlLines").Controls.OfType<Panel>().First();
        SearchPicker.SetPicked(line.Controls.OfType<ComboBox>().First(), Lookups.ToSalePick(service));
        var boxes = line.Controls.OfType<TextBox>().ToList();
        boxes[0].Text = "1";
        boxes[1].Text = "1500.00";
        var s0 = OfflineStore.Rows(OfflineStore.Sales).Count;
        Find<Button>(sp, "btnSave").PerformClick();
        await WaitFor(() => OfflineStore.Rows(OfflineStore.Sales).Count > s0, 15);
        Console.WriteLine($"  Record sale saved: \"{Find<Label>(sp, "lblMessage")?.Text}\" ({service.ProductName}, a service: no stock)");
        var sale = OfflineStore.Rows(OfflineStore.Sales).LastOrDefault();
        Check("offline sale is in offline.db with IsSynced = 0, receipt \"Number on upload\"",
            sale != null && !sale.IsSynced && (string)Offline.SummaryOf(sale)["receiptNo"] == Offline.NumberOnUpload);
        sp.ClosePanel();
        await Task.Delay(500);

        // A sale that will oversell: this computer's copy of the stock is out of date (it shows 5 more than the cloud has)
        var items = OfflineStore.Items();
        var target = items.Where(i => i.Kind == "Product" && i.OnHand >= 1).OrderBy(i => i.OnHand).First();
        var realOnHand = target.OnHand;
        target.OnHand = realOnHand + 5;
        OfflineStore.ReplaceItems(items);
        var buyer = Offline.CustomerPicks("").First(p => (int)p.Value > 0);
        var op = new RecordSalePanel((PickItem)null);
        shell.OpenPanel(op);
        await WaitFor(() => (Find<TextBox>(op, "txtReceipt").AccessibleDescription ?? "").Contains(Offline.NumberOnUpload), 30);
        SearchPicker.SetPicked(Find<ComboBox>(op, "cboCustomer"), buyer);
        var oline = Find<Panel>(op, "pnlLines").Controls.OfType<Panel>().First();
        SearchPicker.SetPicked(oline.Controls.OfType<ComboBox>().First(), Lookups.ToSalePick(Offline.Item(target.ProductId)));
        var obox = oline.Controls.OfType<TextBox>().ToList();
        obox[0].Text = (realOnHand + 2).ToString();
        obox[1].Text = "1000.00";
        var o0 = OfflineStore.Rows(OfflineStore.Sales).Count;
        Find<Button>(op, "btnSave").PerformClick();
        await WaitFor(() => OfflineStore.Rows(OfflineStore.Sales).Count > o0, 15);
        var oversell = OfflineStore.Rows(OfflineStore.Sales).LastOrDefault();
        Console.WriteLine($"  oversell sale saved offline: {buyer.Text} · {target.Name} × {realOnHand + 2} (the cloud has {realOnHand}; this computer thought {realOnHand + 5})");
        Check("the oversell sale is queued too (the server checks stock on upload)", oversell != null && oversell.Id != sale?.Id && !oversell.IsSynced);
        op.ClosePanel();
        await Task.Delay(500);

        Dump("before sync");
        Check($"4 records waiting with IsSynced = 0 (rows in the file before this run: {startRows}): {Offline.WaitingCount}", Offline.WaitingCount == 4);

        // ---------- the screens while offline ----------
        var pill = Find<Label>(shell, "lblSyncPill");
        Check($"top bar while offline: \"{pill.Text}\" (amber pill), \"Updated\" hidden", pill.Visible && pill.Text == "Offline · 4 waiting to sync" && !Find<Label>(shell, "lblUpdated").Visible, pill.Text);
        var cv = shell.Open(Feature.Customers);
        await WaitFor(() => Find<DataGridView>(cv, "dgvMain").Rows.Count > 0, 30);
        var crow = GridRows(cv, "colCustomerName", "colContactNumber").FirstOrDefault(r => r.Name == name);
        Check($"Customers list offline: \"{crow.Name}\" · {crow.Extra} · pill \"{crow.Status}\"", crow.Status == Offline.NotSynced);
        var iv = shell.Open(Feature.Interactions);
        await WaitFor(() => Find<DataGridView>(iv, "dgvMain").Rows.Count > 0, 30);
        var irow = GridRows(iv, "colCustomerName", "colSummary").FirstOrDefault(r => r.Name == name);
        Check($"Interactions list offline: \"{irow.Name}\" · {irow.Extra} · pill \"{irow.Status}\"", irow.Status == Offline.NotSynced);
        var sv = shell.Open(Feature.Transactions);
        await WaitFor(() => Find<DataGridView>(sv, "dgvMain").Rows.Count > 0, 30);
        var srows = GridRows(sv, "colCustomerName", "colOrNumber");
        var srow = srows.FirstOrDefault(r => r.Name == name);
        Check($"Sales list offline: \"{srow.Name}\" · OR \"{srow.Extra}\" · pill \"{srow.Status}\"", srow.Status == Offline.NotSynced && srow.Extra == Offline.NumberOnUpload);

        Ids["contact"] = contact.ClientRowId.ToString();
        Ids["inquiry"] = inquiry.ClientRowId.ToString();
        Ids["sale"] = sale.ClientRowId.ToString();
        Ids["oversell"] = oversell.ClientRowId.ToString();
        Ids["productId"] = target.ProductId;
        Ids["productName"] = target.Name;
        Ids["realOnHand"] = realOnHand;
        Ids["name"] = name;
        Ids["mobile"] = mobile;
        File.WriteAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "r1-ids.json"), Ids.ToString());
        Console.WriteLine("  (ids written for the SQL check before the upload)");
        await Task.Delay(1000);

        // ---------- 2. the connection returns: nothing is pressed, the 30-second check finds the API ----------
        var t0 = DateTime.Now;
        SetApi(Good);
        await WaitFor(() => !Offline.IsOffline && Offline.WaitingCount == 0, 80);
        await Task.Delay(2500);
        Console.WriteLine($"  back online: the upload ran by itself after {(DateTime.Now - t0).TotalSeconds:0} s");
        Dump("after sync");
        var after = OfflineStore.AllRows().ToDictionary(r => r.ClientRowId);
        Check("contact, inquiry and sale uploaded: IsSynced = 1 locally, with their server IDs",
            new[] { contact, inquiry, sale }.All(r => after[r.ClientRowId].IsSynced && after[r.ClientRowId].ServerId != null));
        Check($"the sale got its receipt number on upload: {after[sale.ClientRowId].ReceiptNo}", (after[sale.ClientRowId].ReceiptNo ?? "").StartsWith("S-"));
        var issue = after[oversell.ClientRowId];
        Check($"the oversell went to Sync issues: \"{issue.LastError}\"", issue.Status == "Issue" && !issue.IsSynced);
        Check($"top bar after the upload: \"{Find<Label>(shell, "lblUpdated").Text}\" and \"{Find<Label>(shell, "lnkSyncIssues").Text}\" (red link)",
            Find<Label>(shell, "lblUpdated").Text == "✓ Synced 3 records." && Find<Label>(shell, "lnkSyncIssues").Text == "1 sync issue" && Find<Label>(shell, "lnkSyncIssues").Visible);
        var issuesPanel = new SyncIssuesPanel();
        shell.OpenPanel(issuesPanel);
        await WaitFor(() => Find<DataGridView>(issuesPanel, "dgvIssues").Rows.Count > 0, 10);
        var ig = Find<DataGridView>(issuesPanel, "dgvIssues");
        Console.WriteLine($"  Sync issues panel: \"{Find<Label>(issuesPanel, "lblSummary").Text}\"");
        foreach (DataGridViewRow r in ig.Rows)
            Console.WriteLine($"    {r.Cells["colWhat"].Value} | {r.Cells["colProblem"].Value} | [{r.Cells["colFix"].Value}] [{r.Cells["colDiscard"].Value}]");
        Check("Sync issues lists the oversell with Fix and Discard", ig.Rows.Count == 1 && Convert.ToString(ig.Rows[0].Cells["colFix"].Value) == "Fix");
        issuesPanel.ClosePanel();
        await Task.Delay(500);
        // the lists show the uploaded rows as normal rows now
        var cv2 = shell.Open(Feature.Customers);
        await Task.Delay(4000);
        Check("Customers list after the upload: the contact is a normal row (no Not synced pill)",
            !GridRows(cv2, "colCustomerName", null).Any(r => r.Status == Offline.NotSynced && r.Name == name));

        // ---------- 3. the same batch uploaded twice ----------
        var batch = new JObject
        {
            ["items"] = new JArray(new[] { contact, inquiry, sale }.Select(r => new JObject
            {
                ["clientRowId"] = r.ClientRowId.ToString(), ["kind"] = r.Kind, ["createdAt"] = r.CreatedAt.ToString("yyyy-MM-ddTHH:mm:ss"),
                ["customerClientRowId"] = r.CustomerClientRowId?.ToString(), ["payload"] = JObject.Parse(r.Payload)
            }))
        };
        var again = await ApiClient.PostAsync<JObject>("tenant/sync", batch);
        Console.WriteLine("  the same 3 items sent again: " + again.ToString(Newtonsoft.Json.Formatting.None));
        Check("uploading the same batch again: 3 Duplicate, 0 Accepted, the same server IDs",
            (int)again["duplicates"] == 3 && (int)again["accepted"] == 0 &&
            ((JArray)again["results"]).All(x => (int?)x["serverId"] == after[Guid.Parse((string)x["clientRowId"])].ServerId));
        Ids["serverIds"] = new JObject { ["contact"] = after[contact.ClientRowId].ServerId, ["inquiry"] = after[inquiry.ClientRowId].ServerId, ["saleLine"] = after[sale.ClientRowId].ServerId, ["receiptNo"] = after[sale.ClientRowId].ReceiptNo };

        // ---------- tidy this computer's file: the test's refused sale is discarded (it stays in the file, marked Discarded) ----------
        Offline.Discard(issue);
        await Task.Delay(500);
        Check($"Discard: the oversell is marked Discarded and the issue count is {Offline.IssueCount}", Offline.IssueCount == 0 &&
            OfflineStore.Rows(OfflineStore.Sales).First(r => r.ClientRowId == oversell.ClientRowId).Status == "Discarded");
    }
}
