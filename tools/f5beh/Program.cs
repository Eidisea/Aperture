using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Net;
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
using Aperture_CRM.Views.Shared.Components;
using Aperture_CRM.Models.AdminClient.StoreAdministration;
using Aperture_CRM.Models.Manager.ReportsAndAnalytics;
using Aperture_CRM.Models.Shared.Auth;
using Aperture_CRM.Models.Shared.Common;
using Aperture_CRM.Models.Shared.MessageStaff;
using Aperture_CRM.Models.Shared.ReportsAndAnalytics;
using Aperture_CRM.Models.SuperAdmin.PlatformAdministration;
using Aperture_CRM.Views.Shared.CustomerManagement.LogCustomerInteraction;
using Aperture_CRM.Views.Shared.CustomerManagement.RecordCustomerTransaction;

// Frontend pass F5 checks, text only, against a test API on 7199. Every request is logged (method, path, status, body).
// Done when: Record sale shows a Serial no. box under a product line only (not a service line, not an empty line); refuses a
// quantity over 999, an amount over ₱1,000,000 and a serial over 40 characters under the lines without a request; the date picker
// stops a year back; a line error the server sends (errors.qty, errors.serialNo, with line) goes under that line's control; a real
// sale with a serial saves serialNo, the sales search finds it by serial, and its panel shows "· SN …". Void sale has five reason
// chips with none picked (also once shown), refuses no reason and a note over 200 characters under the field without a request,
// shows errors.reason from the server under the chips, and voids with reason + note, which the sale panel then shows.
// An Open inquiry's Mark converted shows the customer's recorded receipts after "No receipt"; errors.convertedReceiptNo goes under
// the picker; the PUT carries convertedReceiptNo (or null for No receipt). Inquiry PUTs get made-up replies: no inquiry changes.
// Live writes: one sale (1 × a product with stock, ₱100, serial F5-CHECK-…) for the inquiry's customer, then voided ("Duplicate
// entry", note "F5 check: harness sale"), which returns the stock. The voided receipt stays in the history, as every void does.
static class Program
{
    const BindingFlags Any = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;
    static int _fails, _passes;
    static MainShellForm _shell;
    static readonly List<(string Method, string Url, int Status, string Body)> Log = new List<(string, string, int, string)>();
    static Func<HttpRequestMessage, HttpResponseMessage> Fake;   // a made-up reply, when set and it returns one

    sealed class LogHandler : DelegatingHandler
    {
        public LogHandler() : base(new HttpClientHandler()) { }
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            var body = request.Content == null ? null : await request.Content.ReadAsStringAsync();
            var response = Fake?.Invoke(request) ?? await base.SendAsync(request, ct);
            lock (Log) Log.Add((request.Method.Method, request.RequestUri.PathAndQuery.TrimStart('/'), (int)response.StatusCode, body));
            return response;
        }
    }

    static HttpResponseMessage Reply(int status, object json) => new HttpResponseMessage((HttpStatusCode)status)
    {
        Content = new StringContent(JObject.FromObject(json).ToString(), Encoding.UTF8, status >= 400 ? "application/problem+json" : "application/json")
    };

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
    static List<(string Method, string Url, int Status, string Body)> Since(int mark) { lock (Log) return Log.Skip(mark).ToList(); }
    static bool Wrote(int mark) => Since(mark).Any(l => l.Method != "GET");

    static T Find<T>(Control root, string name) where T : Control => root.Controls.Find(name, true).OfType<T>().FirstOrDefault();
    static SidePanelBase SidePanel() => _shell.Controls.Find("pnlContent", true).First().Controls.OfType<SidePanelBase>().FirstOrDefault(p => !p.IsDisposed && p.Visible);
    static object Call(object target, string method, params object[] args) => target.GetType().GetMethod(method, Any).Invoke(target, args);
    static object Get(object target, string field) => target.GetType().GetField(field, Any).GetValue(target);
    static string Err(Control root, string name) => Find<Label>(root, name)?.Text ?? "";
    static string Footer(Control p) => Find<Label>(p, "lblMessage")?.Text ?? "";

    static async Task<SidePanelBase> OpenPanel(SidePanelBase panel)
    {
        SidePanel()?.GetType().GetMethod("ClosePanel", Any)?.Invoke(SidePanel(), null);
        await Task.Delay(300);
        _shell.OpenPanel(panel);
        await WaitFor(() => SidePanel() == panel && !panel.UseWaitCursor, 30);
        await Task.Delay(800);
        return panel;
    }

    static async Task Save(Control panel)
    {
        var save = Find<Button>(panel, "btnSave");
        save.PerformClick();
        await Task.Delay(300);
        await WaitFor(() => (save.IsDisposed || save.Enabled) && !panel.UseWaitCursor, 60);
        await Task.Delay(400);
    }

    [STAThread]
    static void Main(string[] args)
    {
        Console.OutputEncoding = Encoding.UTF8;
        UiTheme.LoadFonts();
        var h = new HttpClient(new LogHandler()) { BaseAddress = new Uri("https://localhost:7199/"), Timeout = TimeSpan.FromSeconds(300) };
        h.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        typeof(ApiClient).GetField("Http", Any).SetValue(null, h);
        RunAs("aperture.admin", Part);
        Console.WriteLine($"\n{_passes}/{_passes + _fails} passed");
    }

    static void RunAs(string user, Func<Task> part)
    {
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
            Fake = null;
            if (!shell.IsDisposed) shell.Close();
            done.TrySetResult(true);
        };
        Application.Run(shell);
        while (!done.Task.IsCompleted) { Application.DoEvents(); Thread.Sleep(20); }
        Session.End();
    }

    // ---------------- a Record sale line, by reflection (SaleLine is internal) ----------------
    static object Line(RecordSalePanel p, int i) => ((System.Collections.IList)Get(p, "_lines"))[i];
    static T L<T>(object line, string field) where T : Control => (T)line.GetType().GetField(field).GetValue(line);
    static void PickItem(RecordSalePanel p, object line, PickItem item)
    {
        SearchPicker.SetPicked(L<ComboBox>(line, "Item"), item);
        Call(p, "LineChanged", line);
    }

    static async Task Part()
    {
        var sales = new RecordCustomerTransactionClient();

        // an Open inquiry (not a waitlist entry): its customer gets the test sale
        var open = (await ApiClient.GetAsync<Paged<InquiryView>>("tenant/inquiries?status=Open&page=1&size=50")).Items
            .FirstOrDefault(q => string.IsNullOrEmpty(q.WaitlistStatus));
        Check("an Open inquiry exists for the converted checks", open != null);
        if (open == null) return;
        var customer = new PickItem(open.CustomerId, open.CustomerName, null, "Contact");
        var items = await sales.SaleItemPicksAsync("", default);
        var product = items.Select(i => i.Value as AvailabilityView).FirstOrDefault(a => a != null && a.Kind != "Service" && a.QuantityOnHand >= 2);
        var service = (await ApiClient.GetAsync<Paged<AvailabilityView>>("tenant/availability?includeServices=true&page=1&size=200")).Items.FirstOrDefault(a => a.Kind == "Service");
        Check("a product with stock and a service exist", product != null && service != null, $"product {product?.ProductName} service {service?.ProductName}");
        if (product == null) return;
        Console.WriteLine($"customer {open.CustomerName} · inquiry {open.InquiryId} · product {product.ProductName} ({product.QuantityOnHand} on hand) · service {service?.ProductName}");

        // ---------------- Record sale: the serial box and the limits ----------------
        var rec = (RecordSalePanel)await OpenPanel(new RecordSalePanel(customer));
        var dtp = Find<DateTimePicker>(rec, "dtpDate");
        Check("the date stops a year back", dtp.MinDate.Date == DateTime.Today.AddYears(-1) && dtp.MaxDate.Date == DateTime.Today, $"{dtp.MinDate:d} .. {dtp.MaxDate:d}");
        var line = Line(rec, 0);
        var serial = L<TextBox>(line, "Serial");
        var row = L<Panel>(line, "Row");
        Check("an empty line has no serial box", !serial.Visible);
        var shortHeight = row.Height;
        if (service != null)
        {
            PickItem(rec, line, sales.SalePick(service));
            Check("a service line has no serial box", !serial.Visible && row.Height == shortHeight);
        }
        PickItem(rec, line, sales.SalePick(product));
        Check("a product line shows Serial no. under the item", serial.Visible && row.Height > shortHeight && serial.Top > L<ComboBox>(line, "Item").Bottom,
            $"visible {serial.Visible} row {row.Height} vs {shortHeight}");
        Check("the serial box says it's optional and takes 40", serial.AccessibleDescription == "Serial no. (optional)" && serial.MaxLength == 40);
        var lines = Find<Panel>(rec, "pnlLines");
        Check("the lines panel grows with the taller line", lines.Height >= row.Height, $"{lines.Height} < {row.Height}");

        var qty = L<TextBox>(line, "Qty");
        var amount = L<TextBox>(line, "Amount");
        var mark = Mark();
        qty.Text = "1000"; amount.Text = "100";
        await Save(rec);
        Check("quantity over 999: under the lines, no request", Err(rec, "errLines") == "Quantity can't be more than 999." && !Wrote(mark), Err(rec, "errLines"));
        qty.Text = "1"; amount.Text = "1000000.01";
        mark = Mark();
        await Save(rec);
        Check("amount over ₱1,000,000: under the lines, no request", Err(rec, "errLines") == "One line can't be more than ₱1,000,000." && !Wrote(mark), Err(rec, "errLines"));
        amount.Text = "100";
        serial.Text = new string('X', 41);   // Text skips MaxLength: a pasted or prefilled value
        mark = Mark();
        await Save(rec);
        Check("serial over 40: under the lines, no request", Err(rec, "errLines") == "Serial number: 40 characters or fewer." && !Wrote(mark), Err(rec, "errLines"));
        Check("typing in the serial clears its error", (serial.Text = "abc") != null && Err(rec, "errLines") == "", Err(rec, "errLines"));

        // the server's line errors go under that line's control (made-up 400s: nothing is saved)
        Fake = r => r.Method == HttpMethod.Post && r.RequestUri.AbsolutePath.EndsWith("/tenant/sales")
            ? Reply(400, new { title = "One or more validation errors occurred.", status = 400, line = 0, errors = new { serialNo = new[] { "Serial number: 40 characters or fewer." } } }) : null;
        await Save(rec);
        Check("server errors.serialNo (line 0) shows under the lines", Err(rec, "errLines") == "Serial number: 40 characters or fewer." && Footer(rec) == "", $"err '{Err(rec, "errLines")}' footer '{Footer(rec)}'");
        Fake = r => r.Method == HttpMethod.Post && r.RequestUri.AbsolutePath.EndsWith("/tenant/sales")
            ? Reply(400, new { title = "One or more validation errors occurred.", status = 400, line = 0, errors = new { qty = new[] { "Quantity must be between 1 and 999." } } }) : null;
        await Save(rec);
        Check("server errors.qty (line 0) shows under the lines", Err(rec, "errLines") == "Quantity must be between 1 and 999." && Footer(rec) == "", $"err '{Err(rec, "errLines")}' footer '{Footer(rec)}'");
        Fake = null;

        // ---------------- a real sale with a serial ----------------
        var sn = "F5-CHECK-" + DateTime.Now.ToString("MMddHHmmss");
        serial.Text = sn;
        qty.Text = "1"; amount.Text = "100";
        mark = Mark();
        await Save(rec);
        var post = Since(mark).LastOrDefault(l => l.Method == "POST" && l.Url == "tenant/sales");
        Check("the sale saves (201) with serialNo in the line", post.Status == 201 && post.Body != null && (string)JObject.Parse(post.Body)["lines"][0]["serialNo"] == sn,
            $"{post.Status} {post.Body}");
        Console.WriteLine("footer: " + Footer(rec));
        var found = await ApiClient.GetAsync<SalePage>("tenant/sales?q=" + Uri.EscapeDataString(sn) + "&page=1&size=5");
        Check("the sales search finds it by serial", found.Items.Count == 1, $"{found.Items.Count} rows");
        var receipt = found.Items.FirstOrDefault()?.ReceiptNo;
        if (receipt == null) return;
        Console.WriteLine("receipt " + receipt);

        var detail = await sales.SaleAsync(receipt);
        Check("SaleDetail carries lines[].serialNo", detail.Lines.Count == 1 && detail.Lines[0].SerialNo == sn, detail.Lines.FirstOrDefault()?.SerialNo);
        var sp = (SalePanel)await OpenPanel(new SalePanel(receipt));
        var grid = Find<DataGridView>(sp, "dgvLines");
        var first = grid.Rows.Count > 0 ? grid.Rows[0].Cells[0].FormattedValue?.ToString() : "";
        Check("the sale panel shows the item with · SN", first == $"{product.ProductName} · SN {sn}", first);
        var cell = grid.Rows[0].Cells[0];
        var need = TextRenderer.MeasureText(first, cell.InheritedStyle.Font, new System.Drawing.Size(grid.Columns[0].Width - cell.InheritedStyle.Padding.Horizontal - 6, int.MaxValue),
            TextFormatFlags.WordBreak).Height;
        Check("a long item + serial wraps instead of cutting", grid.Rows[0].Height >= need && grid.Height >= grid.Rows.Cast<DataGridViewRow>().Sum(r => r.Height),
            $"row {grid.Rows[0].Height} needs {need}, grid {grid.Height}");

        // ---------------- Mark converted (made-up replies: the inquiry doesn't change) ----------------
        var ip = (InteractionPanel)await OpenPanel(new InteractionPanel(InteractionPanel.Inquiry, open.InquiryId));
        var next = Find<ComboBox>(ip, "cboNext");
        var pick = Find<ComboBox>(ip, "cboConvertedReceiptNo");
        var converted = next.Items.Cast<Aperture_CRM.Models.Shared.CustomerManagement.NextStatus>().FirstOrDefault(n => n.Value == "Converted");
        var closed = next.Items.Cast<Aperture_CRM.Models.Shared.CustomerManagement.NextStatus>().FirstOrDefault(n => n.Value == "Closed");
        next.SelectedItem = closed; Call(ip, "cboNext_SelectionChangeCommitted", next, EventArgs.Empty);
        await Task.Delay(500);
        Check("Close inquiry: no receipt picker", !pick.Visible);
        mark = Mark();
        next.SelectedItem = converted; Call(ip, "cboNext_SelectionChangeCommitted", next, EventArgs.Empty);
        await WaitFor(() => pick.Items.Count > 0, 30);
        var mine = await sales.ReceiptsOfAsync(open.CustomerId);
        var shown = pick.Items.Cast<string>().ToList();
        Check("Mark converted: the picker lists No receipt, then their recorded receipts", pick.Visible && shown.Count == mine.Count + 1 && shown[0] == "No receipt"
            && shown.Skip(1).SequenceEqual(mine.Select(RecordCustomerTransactionClient.ReceiptText)), string.Join(" | ", shown));
        Check("the receipt list is asked with customerId and Recorded", Since(mark).Any(l => l.Url.StartsWith("tenant/sales?") && l.Url.Contains("customerId=" + open.CustomerId) && l.Url.Contains("status=Recorded")));
        Check("the new receipt is in the list", shown.Any(s => s.StartsWith(Aperture_CRM.Models.Shared.Rules.FieldRules.ReceiptTitle(receipt) + " ·")), receipt);
        Check("No receipt starts picked", (string)pick.SelectedItem == "No receipt");
        var save = Find<Button>(ip, "btnSave");
        Check("Mark converted fits on its button", save.Text == "Mark converted" && save.Width >= TextRenderer.MeasureText(save.Text, save.Font).Width + 16
            && Find<Button>(ip, "btnCancel").Right <= save.Left, $"{save.Width} for '{save.Text}'");
        Check("the help line under the picker", Find<Label>(ip, "lblReceiptHelp").Visible && Find<Label>(ip, "lblReceiptHelp").Text.Length > 0);

        string putBody = null;
        Fake = r =>
        {
            if (r.Method != HttpMethod.Put || !r.RequestUri.AbsolutePath.Contains("/tenant/inquiries/")) return null;
            putBody = r.Content.ReadAsStringAsync().Result;
            return Reply(400, new { title = "One or more validation errors occurred.", status = 400, errors = new { convertedReceiptNo = new[] { "OR X is not a recorded sale for this customer." } } });
        };
        var idx = shown.FindIndex(s => s.StartsWith(Aperture_CRM.Models.Shared.Rules.FieldRules.ReceiptTitle(receipt) + " ·"));
        pick.SelectedIndex = idx;
        await Save(ip);
        Check("the PUT carries the picked convertedReceiptNo", putBody != null && (string)JObject.Parse(putBody)["convertedReceiptNo"] == receipt && (string)JObject.Parse(putBody)["status"] == "Converted", putBody);
        Check("errors.convertedReceiptNo shows under the picker, not the footer", Err(ip, "errConvertedReceiptNo") == "OR X is not a recorded sale for this customer." && Footer(ip) == "",
            $"err '{Err(ip, "errConvertedReceiptNo")}' footer '{Footer(ip)}'");
        Check("the error sits under the picker", Find<Label>(ip, "errConvertedReceiptNo").Top >= pick.Bottom && Find<Label>(ip, "lblReceiptHelp").Top >= Find<Label>(ip, "errConvertedReceiptNo").Bottom);
        Call(ip, "cboConvertedReceiptNo_SelectionChangeCommitted", pick, EventArgs.Empty);
        Check("picking again clears the error", Err(ip, "errConvertedReceiptNo") == "");
        pick.SelectedIndex = 0;
        putBody = null;
        await Save(ip);
        Check("No receipt sends convertedReceiptNo null", putBody != null && JObject.Parse(putBody)["convertedReceiptNo"].Type == JTokenType.Null, putBody);
        Fake = null;
        var still = await new LogCustomerInteractionClient().InquiryAsync(open.InquiryId);
        Check("the inquiry is unchanged (still Open)", still.Status == "Open", still.Status);

        // an inquiry that already became a sale names it
        var conv = (await ApiClient.GetAsync<Paged<InquiryView>>("tenant/inquiries?status=Converted&page=1&size=50")).Items.FirstOrDefault(q => !string.IsNullOrEmpty(q.ConvertedReceiptNo));
        if (conv != null)
        {
            var cp = await OpenPanel(new InteractionPanel(InteractionPanel.Inquiry, conv.InquiryId));
            var info = string.Join(" | ", Find<Control>(cp, "pnlInfo").Controls.Cast<Control>().Select(c => c.Text));
            Check("a converted inquiry shows The sale it became", info.Contains("The sale it became") && info.Contains(conv.ConvertedReceiptNo), info);
        }
        else Console.WriteLine("SKIP no converted inquiry with a receipt in this store");

        // ---------------- Void sale: reason chips and the note ----------------
        sp = (SalePanel)await OpenPanel(new SalePanel(receipt));
        using (var dialog = new VoidSaleDialog(receipt) { StartPosition = FormStartPosition.Manual, Location = new Point(-5000, -5000), ShowInTaskbar = false })
        {
            dialog.Show(_shell);
            await Task.Delay(1500);
            var chips = Find<FlowLayoutPanel>(dialog, "flpReason");
            var labels = chips.Controls.OfType<RadioButton>().Select(r => r.Text).ToList();
            Check("five reason chips in the API's order", labels.SequenceEqual(RecordCustomerTransactionClient.VoidReasons), string.Join(", ", labels));
            Check("no reason is picked when the dialog opens", ChipGroup.SelectedChip(chips) == null, ChipGroup.SelectedChip(chips));
            Check("the title names the receipt", Find<Label>(dialog, "lblTitle").Text == $"Void {Aperture_CRM.Models.Shared.Rules.FieldRules.ReceiptTitle(receipt)}?");
            mark = Mark();
            await Save(dialog);
            Check("no reason: under the chips, no request", Err(dialog, "errReason") == "Choose why this sale is voided." && !Wrote(mark) && !dialog.IsDisposed, Err(dialog, "errReason"));
            ChipGroup.SelectChip(chips, "Duplicate entry");
            Check("picking a reason clears its error", Err(dialog, "errReason") == "");
            var note = Find<TextBox>(dialog, "txtVoidNote");
            note.Text = new string('n', 201);
            mark = Mark();
            await Save(dialog);
            Check("note over 200: under the note, no request", Err(dialog, "errVoidNote") == "Note: 200 characters or fewer." && !Wrote(mark), Err(dialog, "errVoidNote"));
            Fake = r => r.Method == HttpMethod.Post && r.RequestUri.AbsolutePath.EndsWith("/void")
                ? Reply(400, new { title = "Bad request", status = 400, errors = new { reason = new[] { "Choose a void reason: Wrong item, Wrong amount, Customer returned it, Duplicate entry, Other." } } }) : null;
            note.Text = "F5 check: harness sale";
            await Save(dialog);
            Check("server errors.reason shows under the chips", Err(dialog, "errReason").StartsWith("Choose a void reason") && Footer(dialog) == "", $"err '{Err(dialog, "errReason")}' footer '{Footer(dialog)}'");
            Fake = null;
            mark = Mark();
            await Save(dialog);
            var v = Since(mark).LastOrDefault(l => l.Method == "POST" && l.Url.EndsWith("/void"));
            Check("Void sale posts reason and voidNote (200)", v.Status == 200 && (string)JObject.Parse(v.Body)["reason"] == "Duplicate entry" && (string)JObject.Parse(v.Body)["voidNote"] == "F5 check: harness sale",
                $"{v.Status} {v.Body}");
            Check("the dialog closes OK", dialog.DialogResult == DialogResult.OK);
        }
        Call(sp, "LoadSaleAsync");
        await WaitFor(() => Find<Panel>(sp, "pnlVoided").Visible, 30);
        var voided = Find<Label>(sp, "lblVoided").Text;
        Check("the sale panel shows the reason and the note", voided.Contains("· Duplicate entry · F5 check: harness sale"), voided);
        var after = await sales.AvailabilityAsync(product.ProductId);
        Check("the stock is back", after?.QuantityOnHand == product.QuantityOnHand, $"{after?.QuantityOnHand} vs {product.QuantityOnHand}");
        SidePanel()?.GetType().GetMethod("ClosePanel", Any)?.Invoke(SidePanel(), null);
    }
}
