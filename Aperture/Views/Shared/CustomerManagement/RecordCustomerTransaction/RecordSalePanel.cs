using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using Aperture_CRM.Services.Offline;
using Aperture_CRM.Services;
using Aperture_CRM.Themes;
using Aperture_CRM.Views.Shared.Base;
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

namespace Aperture_CRM.Views.Shared.CustomerManagement.RecordCustomerTransaction
{
    /// <summary>
    /// Record sale (plan 5.5, UI Guide S3): one receipt with a line per item. Customer (picker with + Add contact,
    /// inline), the optional receipt number (blank gets the next S-number), the date (today, never later), payment
    /// chips (Cash), item lines (item picker with stock, quantity, amount, remove), + Add item and the total.
    /// "Only 2 on hand…" shows under the lines; a waitlist note shows when the customer is waiting for an item.
    /// </summary>
    public partial class RecordSalePanel : SidePanelBase
    {
        private readonly RecordCustomerTransactionClient _client = new RecordCustomerTransactionClient();

        private readonly PickItem _fixedCustomer;
        private readonly AvailabilityView _startItem;
        private readonly List<SaleLine> _lines = new List<SaleLine>();
        private List<InquiryView> _waiting = new List<InquiryView>();

        private readonly OfflineRow _fix;   // Revisions R1: a sale saved offline that the server refused, being fixed

        public RecordSalePanel() : this((PickItem)null) { }

        /// <summary>Sync issues → Fix: the sale as it was saved offline; saving sends it again under the same ClientRowId.</summary>
        public RecordSalePanel(OfflineRow fix) : this((PickItem)null)
        {
            _fix = fix;
            AllowRecordAnother = false;
        }

        /// <summary>customer: the person the panel was opened for (their panel, a waitlist entry); null from Sales or Home.</summary>
        public RecordSalePanel(PickItem customer, AvailabilityView item = null)
        {
            InitializeComponent();
            _fixedCustomer = customer;
            _startItem = item;   // Sold from Follow-ups or a waitlist: the item is already on the first line (plan 5.3)
            AllowRecordAnother = true;
        }

        protected override async Task OnLoadDataAsync()
        {
            SetHeader("Record sale", null, $"{_client.BranchName} · one receipt, one line per item");
            btnSave.Text = "Save sale";
            dtpDate.MaxDate = DateTime.Today;
            dtpDate.MinDate = RecordCustomerTransactionClient.EarliestSaleDate;   // the API takes a year back at most
            dtpDate.Value = DateTime.Today;
            newContact.ContactCreated += NewContactCreated;
            newContact.Cancelled += Relayout;
            SearchPicker.BindPicker(cboCustomer, _client.CustomerPicksAsync, "Add contact", () =>
            {
                ShowNewContact(true);
                return Task.FromResult<PickItem>(null);
            });
            cboCustomer.SelectionChangeCommitted += async (s, e) => { if (SearchPicker.Picked(cboCustomer) != null) { UiTheme.SetFieldError(cboCustomer, null); await LoadWaitingAsync(); } };
            if (_fixedCustomer != null) SearchPicker.SetPicked(cboCustomer, _fixedCustomer);
            var first = AddLine();
            if (_startItem != null) { SearchPicker.SetPicked(first.Item, _client.SalePick(_startItem)); LineChanged(first); }
            if (_fix != null) Prefill();
            Relayout();
            await Task.WhenAll(ShowNextReceiptAsync(), LoadWaitingAsync());
            if (IsDisposed || !IsHandleCreated) return;
            var focusTarget = _fixedCustomer == null ? (Control)cboCustomer : _startItem != null ? (Control)_lines[0].Amount : _lines[0].Item;
            if (!focusTarget.IsDisposed) focusTarget.Focus();
        }

        /// <summary>The placeholder names the number a blank receipt will get: "S-2026-0043 if left blank".</summary>
        private async Task ShowNextReceiptAsync()
        {
            var date = dtpDate.Value.Date;
            var hint = await _client.NextReceiptHintAsync(date);
            if (IsDisposed || !IsHandleCreated || txtReceipt.IsDisposed) return;
            txtReceipt.AccessibleDescription = hint;
            UiTheme.Apply(txtReceipt);
        }

        /// <summary>Sync issues → Fix: puts back the customer, receipt, date, payment and lines that were saved offline.</summary>
        private void Prefill()
        {
            var fix = _client.Fix(_fix);
            SearchPicker.SetPicked(cboCustomer, fix.Customer);
            txtReceipt.Text = fix.ReceiptNo;
            if (fix.Date is DateTime d) dtpDate.Value = d;
            ChipGroup.SelectChip(flpPayment, fix.PaymentLabel);
            for (var i = 0; i < fix.Lines.Count; i++)
            {
                var line = i == 0 ? _lines[0] : AddLine();
                if (fix.Lines[i].Item is AvailabilityView item) SearchPicker.SetPicked(line.Item, _client.SalePick(item));
                line.Qty.Text = fix.Lines[i].Quantity;
                line.Amount.Text = fix.Lines[i].Amount;
                LineChanged(line);
                line.Serial.Text = fix.Lines[i].SerialNo ?? "";
            }
            SetHeader("Fix sale", Offline.NotSynced, fix.LastError);
            btnSave.Text = "Send again";
        }

        // ---------------- item lines ----------------
        private void lnkAddItem_Click(object sender, EventArgs e)
        {
            var line = AddLine();
            Relayout();
            line.Item.Focus();
        }

        private SaleLine AddLine()
        {
            int px(float v) => UiTheme.Px(this, v);
            var row = new Panel { Width = pnlLines.ClientSize.Width, Height = px(40), Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right };
            var line = new SaleLine
            {
                Row = row,
                Item = new ComboBox { Tag = "picker", AccessibleDescription = "Search items", Location = new Point(px(1), px(8)), Width = px(226) },
                Qty = new TextBox { Text = "1", MaxLength = 3, TextAlign = HorizontalAlignment.Right, Location = new Point(px(246), px(10)), Width = px(30) },
                Amount = new TextBox { AccessibleDescription = "₱0.00", TextAlign = HorizontalAlignment.Right, Location = new Point(px(300), px(10)), Width = px(76) },
                Serial = new TextBox { AccessibleDescription = "Serial no. (optional)", MaxLength = RecordCustomerTransactionClient.MaxSerial,
                    Location = new Point(px(9), px(46)), Width = px(210), Visible = false },
                Remove = new Button { Tag = "close", Text = "Remove line", Location = new Point(px(384), px(10)), Size = new Size(px(20), px(22)), TabStop = false },
            };
            row.Controls.AddRange(new Control[] { line.Item, line.Qty, line.Amount, line.Remove, line.Serial });
            pnlLines.Controls.Add(row);
            UiTheme.Apply(row);
            line.Item.DropDownWidth = px(380);
            SearchPicker.BindPicker(line.Item, _client.SaleItemPicksAsync);
            line.Item.SelectionChangeCommitted += async (s, e) => { await Task.Yield(); LineChanged(line); };
            line.Qty.TextChanged += (s, e) => LineChanged(line);
            line.Amount.TextChanged += (s, e) => LineChanged(line);
            line.Serial.TextChanged += (s, e) => UiTheme.ShowFieldError(errLines, null, line.Serial);
            line.Remove.Click += (s, e) => RemoveLine(line);
            _lines.Add(line);
            return line;
        }

        private void RemoveLine(SaleLine line)
        {
            if (_lines.Count == 1) { SearchPicker.SetPicked(line.Item, null); line.Qty.Text = "1"; line.Amount.Text = ""; line.Serial.Text = ""; LineChanged(line); return; }
            _lines.Remove(line);
            pnlLines.Controls.Remove(line.Row);
            line.Row.Dispose();
            Relayout();
            UpdateTotal();
            UpdateWaitlistNote();
        }

        /// <summary>Clears the line's error, then shows "Only 2 on hand…" at once when the quantity is more than the stock (plan 5.5).</summary>
        private void LineChanged(SaleLine line)
        {
            ShowSerial(line);
            UiTheme.ShowFieldError(errLines, null, line.Qty, line.Amount, line.Item, line.Serial);
            if (_client.OnHandError(line.Input) is string stock) UiTheme.ShowFieldError(errLines, stock, line.Qty);
            UpdateTotal();
            UpdateWaitlistNote();
            Relayout();
        }

        /// <summary>A product line gets a Serial no. box under its item; a service line, or no item yet, doesn't (Phase 7).</summary>
        private void ShowSerial(SaleLine line)
        {
            var show = RecordCustomerTransactionClient.TakesSerial(line.Picked);
            if (line.SerialShown == show) return;
            line.SerialShown = line.Serial.Visible = show;
            if (!show) line.Serial.Text = "";
            line.Row.Height = UiTheme.Px(this, show ? 78 : 40);
        }

        private void UpdateTotal()
        {
            var (count, total) = _client.Totals(_lines.Select(l => l.Input));
            lblTotalCaption.Text = count == 1 ? "Total · 1 line" : $"Total · {count} lines";
            lblTotal.Text = "₱" + total.ToString("#,##0.00", CultureInfo.InvariantCulture);
        }

        // ---------------- the waitlist note ----------------
        private async Task LoadWaitingAsync()
        {
            _waiting = new List<InquiryView>();
            _waiting = await _client.WaitingAsync(SearchPicker.Picked(cboCustomer));
            if (!IsDisposed) UpdateWaitlistNote();
        }

        /// <summary>"Bea is on the waitlist for the XF 23mm. Saving marks that entry Sold." (UI Guide S3)</summary>
        private void UpdateWaitlistNote()
        {
            var note = _client.WaitlistNote(SearchPicker.Picked(cboCustomer)?.Text, _waiting, _lines.Select(l => l.Input));
            pnlWaitlist.Visible = note.Length > 0;
            lblWaitlist.Text = note;
            Relayout();
        }

        // ---------------- + Add contact, inline (NewContactBox) ----------------
        private void ShowNewContact(bool show)
        {
            if (show) newContact.Start(cboCustomer.Text);
            else newContact.Visible = false;
            Relayout();
        }

        private async void NewContactCreated(PickItem contact)
        {
            if (IsDisposed || cboCustomer.IsDisposed) return;
            SearchPicker.SetPicked(cboCustomer, contact);
            UiTheme.SetFieldError(cboCustomer, null);
            Relayout();
            await LoadWaitingAsync();
            if (IsDisposed || !IsHandleCreated || _lines.Count == 0 || _lines[0].Item.IsDisposed) return;
            _lines[0].Item.Focus();
        }

        // ---------------- save ----------------
        protected override async Task<bool> SaveAsync()
        {
            SaleOutcome outcome;
            try
            {
                outcome = await _client.SaveSaleAsync(SearchPicker.Picked(cboCustomer), txtReceipt.Text, dtpDate.Value,
                    ChipGroup.SelectedChip(flpPayment), _lines.Select(l => l.Input).ToList(), _fix);
            }
            catch (LineInputException ex)
            {
                // a line rule, or the server's own stock check (someone else sold the last one)
                var line = _lines[ex.Line];
                var at = ex.Field == "quantity" ? line.Qty : ex.Field == "amount" ? line.Amount : ex.Field == "serialNo" ? line.Serial : (Control)line.Item;
                UiTheme.ShowFieldError(errLines, ex.Message, at);
                Relayout();
                at.Focus();
                return false;
            }
            catch (InputException ex) when (ex.Field == "customerId")
            {
                UiTheme.SetFieldError(cboCustomer, ex.Message);
                Relayout();
                cboCustomer.Focus();
                return false;
            }
            catch (InputException ex) { return Fail(ex.Message); }   // the date: in the footer
            catch (ApiException ex) when (ex.Field == "receiptNo")
            {
                UiTheme.SetFieldError(txtReceipt, ex.Message);
                Relayout();
                txtReceipt.Focus();
                return false;
            }
            SavedMessage = outcome.Message;   // "Sale saved. OR S-2026-0007 · ₱2,400.00", or saved on this computer (Revisions R1)
            if (outcome.Resent) return true;
            AppEvents.Raise(AppEvents.Sales);
            if (!outcome.Queued) AppEvents.Raise(AppEvents.Customers);
            return true;
        }

        protected override void ResetForAnother()
        {
            foreach (var l in _lines.Skip(1).ToList()) { pnlLines.Controls.Remove(l.Row); l.Row.Dispose(); }
            _lines.RemoveRange(1, _lines.Count - 1);
            SearchPicker.SetPicked(_lines[0].Item, null);
            _lines[0].Qty.Text = "1";
            _lines[0].Amount.Text = "";
            _lines[0].Serial.Text = "";
            ShowSerial(_lines[0]);
            txtReceipt.Clear();
            if (_fixedCustomer == null) { SearchPicker.SetPicked(cboCustomer, null); _waiting.Clear(); }
            UiTheme.ShowFieldError(errLines, null);
            UpdateTotal();
            UpdateWaitlistNote();
            _ = ShowNextReceiptAsync();
        }

        // ---------------- layout ----------------
        /// <summary>Fields stack top to bottom; error lines, the inline contact form and the waitlist note push the rest down.</summary>
        private void Relayout()
        {
            int px(float v) => UiTheme.Px(this, v);
            var y = cboCustomer.Bottom + px(6);
            if (!string.IsNullOrEmpty(errCustomer.Text)) { errCustomer.Top = y; y = errCustomer.Bottom + px(4); }
            if (newContact.Visible) { newContact.Top = y + px(4); y = newContact.Bottom + px(8); }
            lblReceipt.Top = lblDate.Top = y + px(10);
            txtReceipt.Top = lblReceipt.Bottom + px(12);
            dtpDate.Top = lblReceipt.Bottom + px(8);
            lblReceiptHelp.Top = Math.Max(txtReceipt.Bottom, dtpDate.Bottom) + px(10);
            y = lblReceiptHelp.Bottom + px(2);
            if (!string.IsNullOrEmpty(errReceipt.Text)) { errReceipt.Top = y + px(2); y = errReceipt.Bottom; }
            lblPayment.Top = y + px(14);
            flpPayment.Top = lblPayment.Bottom + px(6);
            lblSecItems.Top = flpPayment.Bottom + px(14);
            pnlLineHead.Top = lblSecItems.Bottom + px(8);
            lblHeadQty.Left = px(226); lblHeadQty.Width = px(58);
            lblHeadAmount.Left = px(290); lblHeadAmount.Width = px(94);
            pnlLines.Top = pnlLineHead.Bottom;
            var top = 0;
            foreach (var l in _lines) { l.Row.Top = top; top += l.Row.Height; }   // a product line is taller: its serial box
            pnlLines.Height = Math.Max(px(40), top);
            y = pnlLines.Bottom + px(4);
            if (!string.IsNullOrEmpty(errLines.Text)) { errLines.Top = y; y = errLines.Bottom + px(6); }
            lnkAddItem.Top = y + px(2);
            y = lnkAddItem.Bottom + px(14);
            if (pnlWaitlist.Visible) { pnlWaitlist.Top = y; y = pnlWaitlist.Bottom + px(14); }
            pnlTotal.Top = y;
            pnlBody.Invalidate(true);
        }
    }
}
