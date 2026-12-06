using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using Aperture_CRM.Models;
using Aperture_CRM.Services;
using Aperture_CRM.Services.Offline;
using Aperture_CRM.Themes;
using Aperture_CRM.Views.Shared.Base;
using Aperture_CRM.Views.Shared.Components;

namespace Aperture_CRM.Views.Record_Customer_Transaction
{
    /// <summary>
    /// Record sale (plan 5.5, UI Guide S3): one receipt with a line per item. Customer (picker with + Add contact,
    /// inline), the optional receipt number (blank gets the next S-number), the date (today, never later), payment
    /// chips (Cash), item lines (item picker with stock, quantity, amount, remove), + Add item and the total.
    /// "Only 2 on hand…" shows under the lines; a waitlist note shows when the customer is waiting for an item.
    /// </summary>
    public partial class RecordSalePanel : SidePanelBase
    {
        private sealed class Line
        {
            public Panel Row;
            public ComboBox Item;
            public TextBox Qty;
            public TextBox Amount;
            public Button Remove;
            public AvailabilityView Picked => (SearchPicker.Picked(Item)?.Value) as AvailabilityView;
        }

        private readonly PickItem _fixedCustomer;
        private readonly AvailabilityView _startItem;
        private readonly List<Line> _lines = new List<Line>();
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
            SetHeader("Record sale", null, $"{(Session.BranchId == 1 ? "Main Branch" : "Branch " + Session.BranchId)} · one receipt, one line per item");
            btnSave.Text = "Save sale";
            dtpDate.MaxDate = DateTime.Today;
            dtpDate.Value = DateTime.Today;
            ChipGroup.SetChips(flpPayment, Lookups.Payments.Select(p => p.Label), "Cash");
            newContact.ContactCreated += NewContactCreated;
            newContact.Cancelled += Relayout;
            SearchPicker.BindPicker(cboCustomer, Lookups.CustomerPicksAsync, "Add contact", () =>
            {
                ShowNewContact(true);
                return Task.FromResult<PickItem>(null);
            });
            cboCustomer.SelectionChangeCommitted += async (s, e) => { if (SearchPicker.Picked(cboCustomer) != null) { UiTheme.SetFieldError(cboCustomer, null); await LoadWaitingAsync(); } };
            if (_fixedCustomer != null) SearchPicker.SetPicked(cboCustomer, _fixedCustomer);
            var first = AddLine();
            if (_startItem != null) { SearchPicker.SetPicked(first.Item, Lookups.ToSalePick(_startItem)); LineChanged(first); }
            if (_fix != null) Prefill();
            Relayout();
            await Task.WhenAll(ShowNextReceiptAsync(), LoadWaitingAsync());
            (_fixedCustomer == null ? (Control)cboCustomer : _startItem != null ? (Control)_lines[0].Amount : _lines[0].Item).Focus();
        }

        /// <summary>The placeholder names the number a blank receipt will get: "S-2026-0043 if left blank".</summary>
        private async Task ShowNextReceiptAsync()
        {
            try
            {
                var next = await ApiClient.GetAsync<Newtonsoft.Json.Linq.JObject>(Lookups.Url("tenant/sales/next-receipt", null, 1, 1, ("date", dtpDate.Value.Date)));
                txtReceipt.AccessibleDescription = $"{next["receiptNo"]} if left blank";
            }
            catch (ApiException ex) when (ex.IsUnreachable) { txtReceipt.AccessibleDescription = Offline.NumberOnUpload + " if left blank"; }   // R1
            catch (ApiException) { txtReceipt.AccessibleDescription = "Leave blank and Aperture numbers it"; }
            UiTheme.Apply(txtReceipt);
        }

        /// <summary>Sync issues → Fix: puts back the customer, receipt, date, payment and lines that were saved offline.</summary>
        private void Prefill()
        {
            var p = Newtonsoft.Json.Linq.JObject.Parse(_fix.Payload);
            var summary = Offline.SummaryOf(_fix);
            var id = (int?)p["customerId"] ?? 0;
            if (id <= 0 && _fix.CustomerClientRowId is Guid local)
                id = -(int)(OfflineStore.Rows(OfflineStore.Contacts).FirstOrDefault(r => r.ClientRowId == local)?.Id ?? 0);
            SearchPicker.SetPicked(cboCustomer, new PickItem(id, (string)summary["customerName"], null) { ShowInitials = true });
            txtReceipt.Text = (string)p["receiptNo"] ?? "";
            if ((DateTime?)p["saleDate"] is DateTime d && d <= DateTime.Today) dtpDate.Value = d;
            ChipGroup.SelectChip(flpPayment, Lookups.PaymentLabel((string)p["paymentMethod"] ?? "Cash"));
            var lines = (Newtonsoft.Json.Linq.JArray)p["lines"];
            for (var i = 0; i < lines.Count; i++)
            {
                var line = i == 0 ? _lines[0] : AddLine();
                if (Offline.Item((int)lines[i]["productId"]) is AvailabilityView item) SearchPicker.SetPicked(line.Item, Lookups.ToSalePick(item));
                line.Qty.Text = ((int)lines[i]["quantity"]).ToString(CultureInfo.InvariantCulture);
                line.Amount.Text = ((decimal)lines[i]["amount"]).ToString("0.00", CultureInfo.InvariantCulture);
                LineChanged(line);
            }
            SetHeader("Fix sale", Offline.NotSynced, _fix.LastError);
            btnSave.Text = "Send again";
        }

        // ---------------- item lines ----------------
        private void lnkAddItem_Click(object sender, EventArgs e)
        {
            var line = AddLine();
            Relayout();
            line.Item.Focus();
        }

        private Line AddLine()
        {
            int px(float v) => UiTheme.Px(this, v);
            var row = new Panel { Width = pnlLines.ClientSize.Width, Height = px(40), Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right };
            var line = new Line
            {
                Row = row,
                Item = new ComboBox { Tag = "picker", AccessibleDescription = "Search items", Location = new Point(px(1), px(8)), Width = px(226) },
                Qty = new TextBox { Text = "1", TextAlign = HorizontalAlignment.Right, Location = new Point(px(246), px(10)), Width = px(30) },
                Amount = new TextBox { AccessibleDescription = "₱0.00", TextAlign = HorizontalAlignment.Right, Location = new Point(px(300), px(10)), Width = px(76) },
                Remove = new Button { Tag = "close", Text = "Remove line", Location = new Point(px(384), px(10)), Size = new Size(px(20), px(22)), TabStop = false },
            };
            row.Controls.AddRange(new Control[] { line.Item, line.Qty, line.Amount, line.Remove });
            pnlLines.Controls.Add(row);
            UiTheme.Apply(row);
            line.Item.DropDownWidth = px(380);
            SearchPicker.BindPicker(line.Item, Lookups.SaleItemPicksAsync);
            line.Item.SelectionChangeCommitted += async (s, e) => { await Task.Yield(); LineChanged(line); };
            line.Qty.TextChanged += (s, e) => LineChanged(line);
            line.Amount.TextChanged += (s, e) => LineChanged(line);
            line.Remove.Click += (s, e) => RemoveLine(line);
            _lines.Add(line);
            return line;
        }

        private void RemoveLine(Line line)
        {
            if (_lines.Count == 1) { SearchPicker.SetPicked(line.Item, null); line.Qty.Text = "1"; line.Amount.Text = ""; LineChanged(line); return; }
            _lines.Remove(line);
            pnlLines.Controls.Remove(line.Row);
            line.Row.Dispose();
            Relayout();
            UpdateTotal();
            UpdateWaitlistNote();
        }

        private void LineChanged(Line line)
        {
            UiTheme.ShowFieldError(errLines, null, line.Qty, line.Amount, line.Item);
            CheckStock(line, showError: true);
            UpdateTotal();
            UpdateWaitlistNote();
            Relayout();
        }

        /// <summary>A product line can't sell more than is on hand (plan 5.5): "Only 2 on hand. Lower the quantity or count the stock again."</summary>
        private bool CheckStock(Line line, bool showError)
        {
            var item = line.Picked;
            if (item == null || item.Kind == "Service" || !int.TryParse(line.Qty.Text.Trim(), out var qty)) return true;
            if (qty <= item.QuantityOnHand) return true;
            if (showError) UiTheme.ShowFieldError(errLines, OnHandMessage(item.QuantityOnHand), line.Qty);
            return false;
        }

        private static string OnHandMessage(int onHand) =>
            onHand <= 0 ? "None on hand. Lower the quantity or count the stock again." : $"Only {onHand} on hand. Lower the quantity or count the stock again.";

        private static decimal? Money(string text)
        {
            var t = (text ?? "").Replace("₱", "").Replace(",", "").Trim();
            return decimal.TryParse(t, NumberStyles.Number, CultureInfo.InvariantCulture, out var v) ? v : (decimal?)null;
        }

        private void UpdateTotal()
        {
            var filled = _lines.Where(l => l.Picked != null).ToList();
            var total = filled.Sum(l => Money(l.Amount.Text) ?? 0m);
            lblTotalCaption.Text = filled.Count == 1 ? "Total · 1 line" : $"Total · {filled.Count} lines";
            lblTotal.Text = "₱" + total.ToString("#,##0.00", CultureInfo.InvariantCulture);
        }

        // ---------------- the waitlist note ----------------
        private async Task LoadWaitingAsync()
        {
            _waiting = new List<InquiryView>();
            var c = SearchPicker.Picked(cboCustomer);
            if (c?.Value is int id)
            {
                try
                {
                    _waiting = (await Lookups.PageAsync<InquiryView>("tenant/inquiries", null, 1, 50, default,
                        ("customerId", id), ("status", "Waiting for Stock"))).Items;
                }
                catch (ApiException) { /* the note is a help, not a rule: the sale still closes the entry */ }
            }
            if (!IsDisposed) UpdateWaitlistNote();
        }

        /// <summary>"Bea is on the waitlist for the XF 23mm. Saving marks that entry Sold." (UI Guide S3)</summary>
        private void UpdateWaitlistNote()
        {
            var ids = _lines.Select(l => l.Picked?.ProductId).Where(id => id != null).ToList();
            var items = _waiting.Where(w => w.ProductId != null && ids.Contains(w.ProductId)).Select(w => w.ProductName).Distinct().ToList();
            var first = (SearchPicker.Picked(cboCustomer)?.Text ?? "").Split(' ').FirstOrDefault();
            pnlWaitlist.Visible = items.Count > 0;
            lblWaitlist.Text = items.Count == 0 ? "" : items.Count == 1
                ? $"{first} is on the waitlist for the {items[0]}. Saving marks that entry Sold."
                : $"{first} is on the waitlist for {string.Join(" and ", items)}. Saving marks those entries Sold.";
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
            SearchPicker.SetPicked(cboCustomer, contact);
            UiTheme.SetFieldError(cboCustomer, null);
            Relayout();
            await LoadWaitingAsync();
            _lines[0].Item.Focus();
        }

        // ---------------- save ----------------
        protected override async Task<bool> SaveAsync()
        {
            var customer = SearchPicker.Picked(cboCustomer);
            if (customer == null) { UiTheme.SetFieldError(cboCustomer, "Choose the customer. Type their name or mobile number."); Relayout(); cboCustomer.Focus(); return false; }
            if (dtpDate.Value.Date > DateTime.Today) { Fail("The date can't be in the future."); return false; }
            var lines = _lines.Where(l => l.Picked != null || l.Amount.Text.Trim().Length > 0).ToList();
            if (lines.Count == 0) { UiTheme.ShowFieldError(errLines, "Add at least one item.", _lines[0].Item); Relayout(); _lines[0].Item.Focus(); return false; }
            foreach (var l in lines)
            {
                if (l.Picked == null) { UiTheme.ShowFieldError(errLines, "Choose the item for each line.", l.Item); Relayout(); l.Item.Focus(); return false; }
                if (!int.TryParse(l.Qty.Text.Trim(), out var q) || q < 1) { UiTheme.ShowFieldError(errLines, "Quantity must be at least 1.", l.Qty); Relayout(); l.Qty.Focus(); return false; }
                if (!CheckStock(l, showError: true)) { Relayout(); l.Qty.Focus(); return false; }
                if (!(Money(l.Amount.Text) is decimal a) || a <= 0) { UiTheme.ShowFieldError(errLines, "Enter the amount for each line.", l.Amount); Relayout(); l.Amount.Focus(); return false; }
            }

            var body = new
            {
                customerId = (int)customer.Value,
                receiptNo = string.IsNullOrWhiteSpace(txtReceipt.Text) ? null : txtReceipt.Text.Trim(),
                saleDate = dtpDate.Value.Date,
                paymentMethod = Lookups.PaymentValue(ChipGroup.SelectedChip(flpPayment) ?? "Cash"),
                lines = lines.Select(l => new { productId = l.Picked.ProductId, quantity = short.Parse(l.Qty.Text.Trim()), amount = Money(l.Amount.Text).Value }).ToList()
            };
            SaleSaved saved;
            // Revisions R1: offline, the sale is kept on this computer ("Number on upload" when the receipt is blank);
            // the server checks the stock again when it uploads
            var json = ApiClient.ToJObject(body);
            var total = lines.Sum(l => Money(l.Amount.Text) ?? 0m);
            var summary = new Newtonsoft.Json.Linq.JObject
            {
                ["customerName"] = customer.Text, ["date"] = dtpDate.Value.Date, ["receiptNo"] = body.receiptNo ?? Offline.NumberOnUpload,
                ["items"] = lines.Count == 1 ? lines[0].Picked.ProductName : $"{lines[0].Picked.ProductName} + {lines.Count - 1} more",
                ["payment"] = body.paymentMethod, ["total"] = total
            };
            if (_fix != null)
            {
                await Offline.ResendAsync(_fix, json, summary);
                SavedMessage = "Sent again. If the server still refuses it, it stays in Sync issues.";
                return true;
            }
            try
            {
                saved = await Offline.PostOrQueueAsync<SaleSaved>("tenant/sales", "sale", json, customer, summary);
                if (saved == null)
                {
                    SavedMessage = $"{Offline.SavedOfflineMessage} · ₱{total.ToString("#,##0.00", CultureInfo.InvariantCulture)}";
                    AppEvents.Raise(AppEvents.Sales);
                    return true;
                }
            }
            catch (ApiException ex) when (ex.Field == "receiptNo")
            {
                UiTheme.SetFieldError(txtReceipt, ex.Message);
                Relayout();
                txtReceipt.Focus();
                return false;
            }
            catch (ApiException ex) when (ex.Extra("line") is int index && index < lines.Count)
            {
                // the server's own stock check (someone else sold the last one) or a line rule
                var line = lines[index];
                var onHand = ex.Extra("onHand");
                UiTheme.ShowFieldError(errLines, onHand != null ? OnHandMessage(onHand.Value) : ex.Message, onHand != null ? line.Qty : line.Item);
                Relayout();
                return false;
            }
            SavedMessage = saved.Message;   // "Sale saved. OR S-2026-0007 · ₱2,400.00"
            AppEvents.Raise(AppEvents.Sales);
            AppEvents.Raise(AppEvents.Customers);
            return true;
        }

        protected override void ResetForAnother()
        {
            foreach (var l in _lines.Skip(1).ToList()) { pnlLines.Controls.Remove(l.Row); l.Row.Dispose(); }
            _lines.RemoveRange(1, _lines.Count - 1);
            SearchPicker.SetPicked(_lines[0].Item, null);
            _lines[0].Qty.Text = "1";
            _lines[0].Amount.Text = "";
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
            for (var i = 0; i < _lines.Count; i++) _lines[i].Row.Top = i * px(40);
            pnlLines.Height = Math.Max(1, _lines.Count) * px(40);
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
