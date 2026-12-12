using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using Aperture_CRM.Models;
using Aperture_CRM.Services;
using Aperture_CRM.Themes;
using Aperture_CRM.Views.Manage_Customers;
using Aperture_CRM.Views.Shared.Base;
using Aperture_CRM.Views.Shared.Components;

namespace Aperture_CRM.Views.Manage_Retention_Actions
{
    /// <summary>
    /// One retention action (Lab 2 plan, Phase 12 item 5): who, what, based on what, why, and its outcome. While Pending,
    /// Record outcome offers chips (Retained, No response, Lost) and Notes (required for Lost), for a Manager or the Staff
    /// it is assigned to. An Overdue tag shows once the due date has passed.
    /// </summary>
    public partial class ActionPanel : SidePanelBase
    {
        private readonly ManageRetentionActionsClient _client = new ManageRetentionActionsClient();
        private readonly RetentionEmailClient _email = new RetentionEmailClient();

        private static readonly CultureInfo En = CultureInfo.InvariantCulture;
        private readonly int _actionId;
        private RetentionActionView _a;

        public ActionPanel() : this(0) { }

        public ActionPanel(int actionId)
        {
            InitializeComponent();
            _actionId = actionId;
        }

        private readonly string _outcome;

        /// <summary>U6: from the Board, a card dropped on a column opens Record outcome with that outcome chosen.</summary>
        public ActionPanel(int actionId, string outcome) : this(actionId) { _outcome = outcome; }

        protected override async Task OnLoadDataAsync()
        {
            _a = await _client.ActionAsync(_actionId);
            var canRecord = _client.CanRecordOutcome(_a);
            SetHeader(_a.ActionType, _a.Status, $"{_a.CustomerName} · logged {Formats.ShortDate(_a.CreatedAt)} by {_a.CreatedByName}");
            SetSecondStatus(_a.Overdue ? "Overdue" : null);
            btnCustomer.Text = "Open " + _a.CustomerName;

            var rows = new List<KeyValuePair<string, string>>
            {
                Pair("Customer", _a.CustomerName),
                Pair("Based on", InsightSources.ChipFor(_a.InsightSource) + (_a.InsightSource.StartsWith("Graph") ? $" ({_a.InsightSource})" : "")),
                Pair("Assigned to", _a.AssignedToName),
                Pair("Due", _a.DueDate.ToString("MMM d, yyyy", En) + (_a.Overdue ? " · overdue" : "")),
            };
            if (_a.Status != "Pending")
            {
                rows.Add(Pair("Outcome", $"{_a.Status} · {_a.OutcomeAt?.ToString("MMM d, yyyy", En)} by {_a.OutcomeByName}"));
                if (!string.IsNullOrEmpty(_a.OutcomeNotes)) rows.Add(Pair("Notes", _a.OutcomeNotes));
            }
            if (_email.ShowsEmail && _email.IsOnline)   // phase 8: an Email offer action shows the email it sent
            {
                try
                {
                    foreach (var m in await _email.SendsForActionAsync(_actionId))
                    {
                        rows.Add(Pair("Email", $"{m.Status} · {m.SentAt.ToString("MMM d, yyyy h:mm tt", En)} · to {m.ToAddress}" + (m.TestMode ? $" (test; customer: {m.IntendedAddress})" : "")));
                        rows.Add(Pair("Subject", m.Subject));
                        if (m.Status == "Failed" && !string.IsNullOrEmpty(m.Error)) rows.Add(Pair("Email error", m.Error));
                    }
                }
                catch (ApiException) { }
            }
            UiTheme.SetKeyValues(pnlInfo, rows);
            lblRisk.Text = string.IsNullOrEmpty(_a.RiskReasons) ? "Not flagged by the at-risk rules when this was logged." : _a.RiskReasons;
            lblJustification.Text = _a.Justification;

            pnlOutcome.Visible = canRecord;
            if (canRecord)
            {
                foreach (var rb in flpOutcome.Controls.OfType<RadioButton>()) rb.Checked = rb.Text == _outcome;
                btnSave.Text = "Record outcome";
                if (_outcome == "Lost") txtNotes.Focus();   // Lost needs notes
            }
            else SetViewOnly();
            Relayout();
        }

        private void Relayout()
        {
            int px(float v) => UiTheme.Px(this, v);
            int fit(Label l) => TextRenderer.MeasureText(l.Text, l.Font, new System.Drawing.Size(l.Width, 0), TextFormatFlags.WordBreak).Height;
            lblSecRisk.Top = pnlInfo.Bottom + px(18);
            lblRisk.Top = lblSecRisk.Bottom + px(6);
            lblRisk.Height = fit(lblRisk);
            lblSecWhy.Top = lblRisk.Bottom + px(16);
            lblJustification.Top = lblSecWhy.Bottom + px(6);
            lblJustification.Height = fit(lblJustification);
            pnlOutcome.Top = lblJustification.Bottom + px(20);
        }

        protected override async Task<bool> SaveAsync()
        {
            UiTheme.ClearFieldErrors(pnlOutcome);
            var outcome = ChipGroup.SelectedChip(flpOutcome);
            try
            {
                _a = await _client.RecordOutcomeAsync(_actionId, outcome, txtNotes.Text);
            }
            catch (InputException ex) { return Fail(ex.Message, ex.Field == "notes" ? (Control)txtNotes : flpOutcome); }
            catch (ApiException ex) when (ex.Field == "notes") { return Fail(ex.Message, txtNotes); }
            catch (ApiException ex) when (ex.Field == "outcome") { return Fail(ex.Message, flpOutcome); }
            SavedMessage = $"Outcome recorded: {outcome}.";
            AppEvents.Raise(AppEvents.Retention);
            BeginInvoke(new Action(async () => { if (!IsDisposed) { try { await OnLoadDataAsync(); } catch (ApiException) { } } }));
            return true;
        }

        private void btnCustomer_Click(object sender, EventArgs e)
        {
            if (_a != null) SwitchTo(new CustomerPanel(_a.CustomerId));
        }

        private static KeyValuePair<string, string> Pair(string k, string v) => new KeyValuePair<string, string>(k, v);
    }
}
