using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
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

namespace Aperture_CRM.Views.Manager.ReportsAndAnalytics.ManageRetentionActions
{
    /// <summary>
    /// Retention › At risk › Email offer (phase 8, D7; UC-07). The customers ticked on At risk, a template, an optional voucher
    /// code and end date, Based on (the 7 KPIs and 6 graphs), why (15+ characters), who follows up and by when. The preview
    /// shows each customer's email as it will be sent (in test mode, to whom it really goes). Send logs one "Email offer"
    /// action per customer and sends one email each; a failed email can be sent again from the results.
    /// </summary>
    public partial class EmailOfferPanel : SidePanelBase
    {
        private readonly RetentionEmailClient _email = new RetentionEmailClient();
        private readonly ManageRetentionActionsClient _retention = new ManageRetentionActionsClient();
        private readonly List<RiskRow> _customers;
        private List<int> _sendable = new List<int>();
        private List<EmailPreview> _previews = new List<EmailPreview>();

        public EmailOfferPanel() : this(new List<RiskRow>()) { }

        /// <param name="customers">The rows ticked on At risk (up to 20).</param>
        public EmailOfferPanel(List<RiskRow> customers)
        {
            InitializeComponent();
            _customers = customers ?? new List<RiskRow>();
        }

        protected override async Task OnLoadDataAsync()
        {
            SetHeader("Email offer", null, _customers.Count == 1 ? "To " + _customers[0].CustomerName : $"To {_customers.Count} customers");
            btnSave.Text = "Send offers";
            dtpDue.MinDate = DateTime.Today;
            dtpDue.Value = DateTime.Today.AddDays(14);
            dtpValid.MinDate = DateTime.Today;
            dtpValid.Value = DateTime.Today.AddDays(30);
            dtpValid.Checked = false;
            cboSource.Items.AddRange(InsightSources.Kpis.Concat(InsightSources.Graphs.Select(g => g.Chip)).Cast<object>().ToArray());

            var status = _email.StatusAsync();
            var templates = _email.TemplatesAsync(includeInactive: false);
            var recipients = _email.RecipientsAsync(_customers.Select(c => c.CustomerId), default);
            var choices = _retention.LogActionChoicesAsync();
            await Task.WhenAll(status, templates, recipients, choices);

            var s = status.Result;
            lblTestMode.Text = s.TestMode ? "Test mode: each email goes to you or a test recipient, not to the customer. The customer's address shows in the preview." : "";
            lblTestMode.Visible = s.TestMode;
            lblLimits.Text = RetentionEmailClient.DescribeLimits(s);

            var byId = recipients.Result;
            _sendable = _customers.Where(c => byId.TryGetValue(c.CustomerId, out var r) && r.CanEmail).Select(c => c.CustomerId).ToList();
            var refused = _customers.Where(c => !_sendable.Contains(c.CustomerId))
                .Select(c => $"{c.CustomerName} ({(byId.TryGetValue(c.CustomerId, out var r) ? r.Reason : "unknown")})").ToList();
            lblRecipients.Text = $"{_sendable.Count} of {_customers.Count} can be emailed." + (refused.Count > 0 ? " Not emailed: " + string.Join(", ", refused) + "." : "");

            cboTemplate.BindItems(templates.Result, nameof(EmailTemplate.Name), nameof(EmailTemplate.TemplateId), "Pick a template");
            if (templates.Result.Count == 1) cboTemplate.SelectedIndex = cboTemplate.Items.Count - 1;
            var (_, people, me) = choices.Result;
            cboAssigned.BindItems(people, nameof(Assignee.Display), nameof(Assignee.UserId));
            cboAssigned.SelectedItem = me;

            if (!s.CanSend) Fail(s.SetUp ? (s.Connection == "Expired" ? "Gmail needs reconnecting in Store settings › Email." : "Connect Gmail in Store settings › Email first.") : "Email isn't set up on the server yet.");
            btnSave.Enabled = s.CanSend && _sendable.Count > 0;
            await PreviewAsync();
        }

        private EmailOfferRequest Request() => new EmailOfferRequest
        {
            TemplateId = (cboTemplate.SelectedItem as EmailTemplate)?.TemplateId,
            CustomerIds = _sendable.ToList(),
            VoucherCode = string.IsNullOrWhiteSpace(txtVoucher.Text) ? null : txtVoucher.Text.Trim(),
            ValidUntil = dtpValid.Checked ? dtpValid.Value.Date : (DateTime?)null,
            InsightSource = cboSource.SelectedItem is string chip ? InsightSources.ValueFor(chip) : null,
            Justification = txtWhy.Text.Trim(),
            AssignedToUserId = (cboAssigned.SelectedItem as Assignee)?.UserId,
            DueDate = dtpDue.Value.Date
        };

        // ---------------- preview ----------------
        // Until the voucher and its end date are filled in, the preview shows "[voucher code]" and "[end date]" where they go,
        // instead of "show voucher  at the counter until ." (sending still needs both when the template uses them).
        private const string VoucherHint = "[voucher code]", EndDateHint = "[end date]";
        private static readonly DateTime PreviewNoDate = new DateTime(2099, 12, 31);   // stands in for the end date, then swapped for EndDateHint
        private const string PreviewNoDateText = "31 Dec 2099";                        // how the server writes it (d MMM yyyy)

        private async void cboTemplate_SelectionChangeCommitted(object sender, EventArgs e) => await PreviewAsync();
        private async void Offer_Leave(object sender, EventArgs e) => await PreviewAsync();

        private async Task PreviewAsync()
        {
            var r = Request();
            if (r.TemplateId == null || r.CustomerIds.Count == 0)
            {
                cboPreview.Items.Clear();
                txtPreview.Text = r.CustomerIds.Count == 0 ? "No one picked can be emailed." : "Pick a template to see the email.";
                return;
            }
            try
            {
                var keep = (cboPreview.SelectedItem as EmailPreview)?.CustomerId;
                if (r.VoucherCode == null) r.VoucherCode = VoucherHint;
                if (r.ValidUntil == null) r.ValidUntil = PreviewNoDate;
                _previews = await _email.PreviewAsync(r);
                if (IsDisposed) return;
                cboPreview.Items.Clear();
                cboPreview.Items.AddRange(_previews.Cast<object>().ToArray());
                if (_previews.Count > 0) cboPreview.SelectedItem = _previews.FirstOrDefault(p => p.CustomerId == keep) ?? _previews[0];
                ShowPreview();
            }
            catch (ApiException ex) { txtPreview.Text = ex.Message; }
        }

        private void cboPreview_SelectionChangeCommitted(object sender, EventArgs e) => ShowPreview();

        private void ShowPreview()
        {
            if (!(cboPreview.SelectedItem is EmailPreview p)) return;
            var header = "";
            if (p.Dossier != null)
            {
                var rule = p.Dossier.TriggerGrounds?.RuleName ?? "Store default scoring";
                var offer = p.Dossier.OfferGrounds?.OfferRationaleSummary ?? "";
                var gates = p.Dossier.ComplianceGrounds?.AllGatesPassed == true ? "RA 10173 gates: PASS" : "RA 10173 gates: CHECK";
                header = $"[4-Pillar Grounds · Rule: {rule} · {gates}]\r\n" + (string.IsNullOrWhiteSpace(offer) ? "" : $"{offer}\r\n") + "────────────────────────────────────────\r\n";
            }
            else if (p.Evidence != null)
            {
                header = $"[Grounds · {p.Evidence.Segment ?? "Customer"} · Rule: {p.Evidence.RuleName ?? "Default"} · Template: {p.Evidence.TemplateReason}]\r\n────────────────────────────────────────\r\n";
            }
            txtPreview.Text = (header + $"To: {p.To}\r\nSubject: {p.Subject}\r\n\r\n" + (p.Body ?? "").Replace("\r\n", "\n").Replace("\n", "\r\n"))
                .Replace(PreviewNoDateText, EndDateHint);
        }

        // ---------------- send ----------------
        protected override async Task<bool> SaveAsync()
        {
            UiTheme.ClearFieldErrors(pnlBody);
            var r = Request();
            var ok = true;
            if (r.TemplateId == null) ok = Fail("Pick a template.", cboTemplate);
            if (r.InsightSource == null) ok = Fail("Pick the KPI or graph this is based on.", cboSource);
            if (r.Justification.Length < ManageRetentionActionsClient.MinJustification) ok = Fail("Write why this offer fits these customers.", txtWhy);
            if (r.AssignedToUserId == null) ok = Fail("Pick who will follow up.", cboAssigned);
            // a template that names the voucher or its end date needs them, or the email reads "show voucher  at the counter until ."
            var text = (cboTemplate.SelectedItem as EmailTemplate) is EmailTemplate t ? t.Subject + " " + t.Body : "";
            if (text.Contains("{VoucherCode}") && r.VoucherCode == null) ok = Fail("This template shows a voucher code. Enter it.", txtVoucher);
            if (text.Contains("{ValidUntil}") && r.ValidUntil == null) ok = Fail("This template shows when the voucher ends. Tick and pick the date.", dtpValid);
            if (!ok) return false;
            List<EmailSendResult> results;
            try { results = await _email.SendAsync(r); }
            catch (ApiException ex) { return ShowError(ex, ("templateId", cboTemplate), ("insightSource", cboSource), ("assignedToUserId", cboAssigned), ("dueDate", dtpDue), ("voucherCode", txtVoucher), ("validUntil", dtpValid)); }
            ShowResults(results);
            var sent = results.Count(x => x.Status == "Sent");
            SavedMessage = $"{sent} of {results.Count} sent. Each customer has an Email offer action in Retention under Actions.";
            AppEvents.Raise(AppEvents.Retention);
            return true;
        }

        private sealed class ResultItem
        {
            public EmailSendResult R;
            public override string ToString() => R.Status == "Sent" ? $"{R.CustomerName} · sent to {R.To}" : $"{R.CustomerName} · {R.Status}: {R.Error}";
        }

        private void ShowResults(List<EmailSendResult> results)
        {
            lstResults.Items.Clear();
            foreach (var x in results) lstResults.Items.Add(new ResultItem { R = x });
            lblSecResults.Visible = lstResults.Visible = btnRetry.Visible = lblResultsMessage.Visible = true;
            btnRetry.Enabled = false;
            pnlBody.ScrollControlIntoView(btnRetry);
        }

        private void lstResults_SelectedIndexChanged(object sender, EventArgs e) =>
            btnRetry.Enabled = lstResults.SelectedItem is ResultItem i && i.R.Status == "Failed";

        private async void btnRetry_Click(object sender, EventArgs e)
        {
            if (!(lstResults.SelectedItem is ResultItem item)) return;
            btnRetry.Enabled = false;
            try
            {
                var v = await _email.RetryAsync(item.R.SendId);
                item.R.Status = v.Status;
                item.R.Error = v.Error;
                item.R.To = v.ToAddress;
                lstResults.Items[lstResults.SelectedIndex] = item;   // redraws the line
                UiTheme.ShowMessage(lblResultsMessage, v.Status == "Sent" ? "Sent." : v.Error, isError: v.Status != "Sent");
                AppEvents.Raise(AppEvents.Retention);
            }
            catch (ApiException ex) { UiTheme.ShowMessage(lblResultsMessage, ex.Message, isError: true); }
            finally { if (!IsDisposed) lstResults_SelectedIndexChanged(lstResults, EventArgs.Empty); }
        }
    }
}
