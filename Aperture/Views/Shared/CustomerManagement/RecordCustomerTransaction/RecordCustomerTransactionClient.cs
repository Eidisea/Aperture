using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Aperture_CRM.Services;
using Aperture_CRM.Services.Offline;
using Newtonsoft.Json.Linq;
using Aperture_CRM.Models.AdminClient.StoreAdministration;
using Aperture_CRM.Models.Manager.ReportsAndAnalytics;
using Aperture_CRM.Models.Shared.Auth;
using Aperture_CRM.Models.Shared.Common;
using Aperture_CRM.Models.Shared.CustomerManagement;
using Aperture_CRM.Models.Shared.FollowUps;
using Aperture_CRM.Models.Shared.Home;
using Aperture_CRM.Models.Shared.MessageStaff;
using Aperture_CRM.Models.Shared.ReportsAndAnalytics;
using Aperture_CRM.Models.Shared.Rules;
using Aperture_CRM.Models.Shared.Sync;
using Aperture_CRM.Models.SuperAdmin.PlatformAdministration;
using Aperture_CRM.Views.Shared.CustomerManagement.LogCustomerInteraction;

namespace Aperture_CRM.Views.Shared.CustomerManagement.RecordCustomerTransaction
{
    /// <summary>
    /// UC Record customer transaction: the sales list, Record sale (its line rules, the waitlist note and the offline
    /// queue), a sale's panel and voiding (RecordCustomerTransactionView, RecordSalePanel, SalePanel, VoidSaleDialog).
    /// </summary>
    public sealed class RecordCustomerTransactionClient
    {
        public RecordCustomerTransactionClient() { }

        // ---------------- the list ----------------
        /// <summary>
        /// One page of receipts, newest first. On page 1, sales saved offline join the top with a Not synced pill when
        /// the period, payment and search include them (Revisions R1); offline, only those rows show.
        /// </summary>
        public async Task<(List<SaleListRow> Rows, int Total)> PageAsync(string query, int page, int size, CancellationToken ct,
            Tuple<DateTime?, DateTime?> period, string payment, ListSort sort = null)
        {
            SalePage result;
            try
            {
                result = await ApiClient.GetAsync<SalePage>(Lookups.Url("tenant/sales", query, page, size,
                    ("from", period?.Item1), ("to", period?.Item2), ("payment", payment), ("sortBy", sort?.By), ("sortDir", sort?.Dir)), ct);
            }
            catch (ApiException ex) when (ex.IsUnreachable) { result = new SalePage(); }   // offline: only this computer's rows
            // offline sales are from today or earlier: they show when the period includes their date (the list opens on This month)
            var local = page != 1
                ? new List<SaleListRow>()
                : Offline.Unsynced(OfflineStore.Sales).Select(o => (o, s: Offline.SummaryOf(o)))
                    .Where(x => (period?.Item1 == null || ((DateTime?)x.s["date"] ?? DateTime.Today) >= period.Item1.Value.Date)
                                && (period?.Item2 == null || ((DateTime?)x.s["date"] ?? DateTime.Today) <= period.Item2.Value.Date)
                                && (payment == null || (string)x.s["payment"] == payment)
                                && (string.IsNullOrEmpty(query) || ((string)x.s["customerName"] ?? "").IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0
                                    || ((string)x.s["items"] ?? "").IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0))
                    .Select(x => new SaleListRow
                    {
                        ReceiptNo = null, Date = Formats.ShortDate((DateTime?)x.s["date"]), OrNumber = (string)x.s["receiptNo"],
                        CustomerName = (string)x.s["customerName"], Items = (string)x.s["items"], Payment = Lookups.PaymentLabel((string)x.s["payment"]),
                        Total = (decimal?)x.s["total"] ?? 0m, Status = Offline.NotSynced
                    }).ToList();
            var rows = local.Concat(result.Items.Select(s => new SaleListRow
            {
                ReceiptNo = s.ReceiptNo, Date = Formats.ShortDate(s.SaleDate), OrNumber = s.ReceiptNo, CustomerName = s.CustomerName,
                Items = s.Items, Payment = Lookups.PaymentLabel(s.PaymentMethod), Total = s.Total, Status = s.Status
            })).ToList();
            return (rows, result.Total + local.Count);
        }

        // ---------------- Record sale: pickers and the form ----------------
        /// <summary>The branch the sale is recorded at, from the signed-in user (Lab 3, BranchId): "Main Branch", "Branch 2".</summary>
        public string BranchName => Formats.BranchName(Session.BranchId);

        public Task<IList<PickItem>> CustomerPicksAsync(string q, CancellationToken ct) => Lookups.CustomerPicksAsync(q, ct);
        public Task<IList<PickItem>> SaleItemPicksAsync(string q, CancellationToken ct) => Lookups.SaleItemPicksAsync(q, ct);
        public PickItem SalePick(AvailabilityView item) => Lookups.ToSalePick(item);

        /// <summary>One item as Record sale's picker shows it (Follow-ups' Sold opens Record sale with it filled in).</summary>
        public async Task<AvailabilityView> AvailabilityAsync(int productId) =>
            (await ApiClient.GetAsync<Paged<AvailabilityView>>($"tenant/availability?productId={productId}&page=1&size=1")).Items.FirstOrDefault();

        /// <summary>The receipt box's placeholder names the number a blank receipt will get: "S-2026-0043 if left blank".</summary>
        public async Task<string> NextReceiptHintAsync(DateTime date)
        {
            try
            {
                var next = await ApiClient.GetAsync<JObject>(Lookups.Url("tenant/sales/next-receipt", null, 1, 1, ("date", date.Date)));
                return $"{next["receiptNo"]} if left blank";
            }
            catch (ApiException ex) when (ex.IsUnreachable) { return Offline.NumberOnUpload + " if left blank"; }   // R1
            catch (ApiException) { return "Leave blank and Aperture numbers it"; }
        }

        /// <summary>Sync issues → Fix: the customer, receipt, date, payment and lines that were saved offline.</summary>
        public SaleFix Fix(OfflineRow fix)
        {
            var p = JObject.Parse(fix.Payload);
            var result = new SaleFix
            {
                Customer = Offline.CustomerOf(fix),
                ReceiptNo = (string)p["receiptNo"] ?? "",
                Date = (DateTime?)p["saleDate"] is DateTime d && d <= DateTime.Today ? d : (DateTime?)null,
                PaymentLabel = Lookups.PaymentLabel((string)p["paymentMethod"] ?? "Cash"),
                LastError = fix.LastError
            };
            foreach (var line in (JArray)p["lines"])
                result.Lines.Add(new SaleLineInput
                {
                    Item = Offline.Item((int)line["productId"]),
                    Quantity = ((int)line["quantity"]).ToString(CultureInfo.InvariantCulture),
                    Amount = ((decimal)line["amount"]).ToString("0.00", CultureInfo.InvariantCulture),
                    SerialNo = (string)line["serialNo"]
                });
            return result;
        }

        // ---------------- Record sale: the line rules ----------------
        /// <summary>"₱1,250.00", "1250" or "1,250.5" as a number; null when it isn't one.</summary>
        public static decimal? Money(string text)
        {
            var t = (text ?? "").Replace("₱", "").Replace(",", "").Trim();
            return decimal.TryParse(t, NumberStyles.Number, CultureInfo.InvariantCulture, out var v) ? v : (decimal?)null;
        }

        /// <summary>
        /// A product line can't sell more than is on hand (plan 5.5): "Only 2 on hand. Lower the quantity or count the
        /// stock again." Null when the line is fine, has no item yet, is a service, or its quantity isn't a number.
        /// </summary>
        public string OnHandError(SaleLineInput line)
        {
            var item = line.Item;
            if (item == null || item.Kind == "Service" || !int.TryParse((line.Quantity ?? "").Trim(), out var qty)) return null;
            return qty <= item.QuantityOnHand ? null : OnHandMessage(item.QuantityOnHand);
        }

        private static string OnHandMessage(int onHand) =>
            onHand <= 0 ? "None on hand. Lower the quantity or count the stock again." : $"Only {onHand} on hand. Lower the quantity or count the stock again.";

        // the API's limits (Phase 7), checked here first so the message shows before a request
        public const int MaxQuantity = 999, MaxSerial = 40, MaxVoidNote = 200;
        public const decimal MaxAmount = 1000000m;
        public static DateTime EarliestSaleDate => DateTime.Today.AddYears(-1);

        /// <summary>A serial number goes with a product line only; blank is none.</summary>
        public static bool TakesSerial(AvailabilityView item) => item != null && item.Kind != "Service";

        private static string SerialOf(SaleLineInput l) =>
            TakesSerial(l.Item) && !string.IsNullOrWhiteSpace(l.SerialNo) ? l.SerialNo.Trim() : null;

        /// <summary>The total row: the lines with an item, and the sum of their amounts.</summary>
        public (int Lines, decimal Total) Totals(IEnumerable<SaleLineInput> lines)
        {
            var filled = lines.Where(l => l.Item != null).ToList();
            return (filled.Count, filled.Sum(l => Money(l.Amount) ?? 0m));
        }

        // ---------------- Record sale: the waitlist note ----------------
        /// <summary>The customer's waitlist entries; the note is a help, not a rule, so an error leaves it empty.</summary>
        public async Task<List<InquiryView>> WaitingAsync(PickItem customer)
        {
            if (!(customer?.Value is int id)) return new List<InquiryView>();
            try
            {
                return (await Lookups.PageAsync<InquiryView>("tenant/inquiries", null, 1, 50, default,
                    ("customerId", id), ("status", LogCustomerInteractionClient.WaitingForStock))).Items;
            }
            catch (ApiException) { return new List<InquiryView>(); }   // the sale still closes the entry
        }

        /// <summary>"Bea is on the waitlist for the XF 23mm. Saving marks that entry Sold." (UI Guide S3); empty when none match.</summary>
        public string WaitlistNote(string customerName, IList<InquiryView> waiting, IEnumerable<SaleLineInput> lines)
        {
            var ids = lines.Select(l => l.Item?.ProductId).Where(id => id != null).ToList();
            var items = waiting.Where(w => w.ProductId != null && ids.Contains(w.ProductId)).Select(w => w.ProductName).Distinct().ToList();
            var first = FieldRules.FirstName(customerName ?? "");
            return items.Count == 0 ? "" : items.Count == 1
                ? $"{first} is on the waitlist for the {items[0]}. Saving marks that entry Sold."
                : $"{first} is on the waitlist for {string.Join(" and ", items)}. Saving marks those entries Sold.";
        }

        // ---------------- Record sale: save ----------------
        /// <summary>
        /// Checks and saves one receipt. A rule the form breaks throws InputException (customerId, saleDate) or
        /// LineInputException (the index into lines, and productId, quantity or amount); the server's own stock check
        /// comes back the same way. Offline the sale is kept on this computer ("Number on upload" when the receipt is
        /// blank) and the server checks the stock again when it uploads (Revisions R1); a fixed sale is sent again.
        /// </summary>
        public async Task<SaleOutcome> SaveSaleAsync(PickItem customer, string receiptNo, DateTime date, string paymentLabel,
            IList<SaleLineInput> lines, OfflineRow fix)
        {
            if (customer == null) throw new InputException("customerId", "Choose the customer. Type their name or mobile number.");
            if (date.Date > DateTime.Today) throw new InputException("saleDate", "The date can't be in the future.");
            if (date.Date < EarliestSaleDate) throw new InputException("saleDate", "The date can't be more than a year ago.");
            var filled = Enumerable.Range(0, lines.Count).Where(i => lines[i].Item != null || (lines[i].Amount ?? "").Trim().Length > 0).ToList();
            if (filled.Count == 0) throw new LineInputException(0, "productId", "Add at least one item.");
            foreach (var i in filled)
            {
                var l = lines[i];
                if (l.Item == null) throw new LineInputException(i, "productId", "Choose the item for each line.");
                if (!int.TryParse((l.Quantity ?? "").Trim(), out var q) || q < 1) throw new LineInputException(i, "quantity", "Quantity must be at least 1.");
                if (q > MaxQuantity) throw new LineInputException(i, "quantity", "Quantity can't be more than 999.");
                if (OnHandError(l) is string onHand) throw new LineInputException(i, "quantity", onHand);
                if (!(Money(l.Amount) is decimal a) || a <= 0) throw new LineInputException(i, "amount", "Enter the amount for each line.");
                if (a > MaxAmount) throw new LineInputException(i, "amount", "One line can't be more than ₱1,000,000.");
                if (SerialOf(l) is string serial && serial.Length > MaxSerial) throw new LineInputException(i, "serialNo", "Serial number: 40 characters or fewer.");
            }

            var chosen = filled.Select(i => lines[i]).ToList();
            var body = new
            {
                customerId = (int)customer.Value,
                receiptNo = string.IsNullOrWhiteSpace(receiptNo) ? null : receiptNo.Trim(),
                saleDate = date.Date,
                paymentMethod = Lookups.PaymentValue(paymentLabel ?? "Cash"),
                lines = chosen.Select(l => new { productId = l.Item.ProductId, quantity = short.Parse(l.Quantity.Trim()), amount = Money(l.Amount).Value, serialNo = SerialOf(l) }).ToList()
            };
            var json = ApiClient.ToJObject(body);
            var total = chosen.Sum(l => Money(l.Amount) ?? 0m);
            var summary = new JObject
            {
                ["customerName"] = customer.Text, ["date"] = date.Date, ["receiptNo"] = body.receiptNo ?? Offline.NumberOnUpload,
                ["items"] = chosen.Count == 1 ? chosen[0].Item.ProductName : $"{chosen[0].Item.ProductName} + {chosen.Count - 1} more",
                ["payment"] = body.paymentMethod, ["total"] = total
            };
            if (fix != null)
            {
                await Offline.ResendAsync(fix, json, summary);
                return new SaleOutcome { Message = "Sent again. If the server still refuses it, it stays in Sync issues.", Resent = true };
            }
            SaleSaved saved;
            try
            {
                saved = await Offline.PostOrQueueAsync<SaleSaved>("tenant/sales", "sale", json, customer, summary);
            }
            catch (ApiException ex) when (ex.Field != "receiptNo" && ex.Extra("line") is int index && index < filled.Count)
            {
                // the server's own stock check (someone else sold the last one) or a line rule (errors.qty, amount, serialNo)
                var onHand = ex.Extra("onHand");
                if (onHand != null) throw new LineInputException(filled[index], "quantity", OnHandMessage(onHand.Value));
                var field = ex.Field == "qty" ? "quantity" : ex.Field == "amount" || ex.Field == "serialNo" ? ex.Field : "productId";
                throw new LineInputException(filled[index], field, ex.Message);
            }
            return saved == null
                ? new SaleOutcome { Message = $"{Offline.SavedOfflineMessage} · ₱{total.ToString("#,##0.00", CultureInfo.InvariantCulture)}", Queued = true }
                : new SaleOutcome { Message = saved.Message };   // "Sale saved. OR S-2026-0007 · ₱2,400.00"
        }

        // ---------------- a sale's panel and Void sale ----------------
        public Task<SaleDetail> SaleAsync(string receiptNo) => ApiClient.GetAsync<SaleDetail>("tenant/sales/" + Uri.EscapeDataString(receiptNo));

        /// <summary>The sale panel's item lines: "XF 23mm · service", "Sony A6700 body · SN 4821…", "× 2", the amount.</summary>
        public List<SaleLineRow> LineRows(SaleDetail sale) => sale.Lines.Select(l => new SaleLineRow
        {
            ItemName = l.Kind == "Service" ? $"{l.ItemName} · service" : string.IsNullOrEmpty(l.SerialNo) ? l.ItemName : $"{l.ItemName} · SN {l.SerialNo}",
            Quantity = "× " + l.Quantity,
            Amount = l.Amount
        }).ToList();

        /// <summary>The API's VoidReasons.All, in its order: one is picked, the note is optional.</summary>
        public static readonly string[] VoidReasons = { "Wrong item", "Wrong amount", "Customer returned it", "Duplicate entry", "Other" };

        /// <summary>POST /tenant/sales/{receiptNo}/void with a reason from the list and an optional note; the stock comes back.</summary>
        public async Task VoidSaleAsync(string receiptNo, string reason, string note = null)
        {
            if (string.IsNullOrEmpty(reason) || !VoidReasons.Contains(reason)) throw new InputException("reason", "Choose why this sale is voided.");
            note = (note ?? "").Trim();
            if (note.Length > MaxVoidNote) throw new InputException("voidNote", "Note: 200 characters or fewer.");
            await ApiClient.PostAsync<SaleDetail>($"tenant/sales/{Uri.EscapeDataString(receiptNo)}/void",
                new { reason, voidNote = note.Length == 0 ? null : note });
        }

        /// <summary>"Voided Dec 11, 2026 · Wrong item · scratched on arrival".</summary>
        public static string VoidLine(SaleDetail sale) =>
            $"Voided {sale.VoidedAt?.ToString("MMM d, yyyy", CultureInfo.InvariantCulture)} · {sale.VoidReason}"
            + (string.IsNullOrEmpty(sale.VoidNote) ? "" : " · " + sale.VoidNote);

        // ---------------- an inquiry's sale (Mark converted) ----------------
        /// <summary>The customer's recorded (not voided) receipts, newest first: what an inquiry may be linked to.</summary>
        public async Task<List<SaleSummary>> ReceiptsOfAsync(int customerId)
        {
            var page = await ApiClient.GetAsync<SalePage>(Lookups.Url("tenant/sales", null, 1, 20, ("customerId", customerId), ("status", "Recorded")));
            return page.Items.Where(x => x.Status != "Voided").ToList();
        }

        /// <summary>"OR S-2026-0043 · Dec 11 · ₱84,990".</summary>
        public static string ReceiptText(SaleSummary s) =>
            $"{FieldRules.ReceiptTitle(s.ReceiptNo)} · {s.SaleDate.ToString("MMM d", CultureInfo.InvariantCulture)} · ₱{s.Total.ToString("#,##0", CultureInfo.InvariantCulture)}";
    }
}
