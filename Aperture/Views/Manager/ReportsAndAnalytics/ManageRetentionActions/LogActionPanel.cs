using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Aperture_CRM.Services;
using Aperture_CRM.Themes;
using Aperture_CRM.Views.Shared.Base;
using Aperture_CRM.Views.Shared.Components;
using Aperture_CRM.Views.Shared;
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
using Aperture_CRM.Views.Shared.CustomerManagement.ManageCustomers;

namespace Aperture_CRM.Views.Manager.ReportsAndAnalytics.ManageRetentionActions
{
    /// <summary>
    /// Log action (UC-07; Lab 2 plan, Phase 12 item 4; UI Guide S8). Header: the customer, segment pill, lifetime value.
    /// Why they're at risk (read-only, from the risk view) · Action (the store's types) · Based on (the 7 KPIs and 6 graphs)
    /// · Why this action (15+ characters) · Assigned to (Staff and Managers; default me) · Due (default today + 7).
    /// Saves "Action logged. It's in Retention under Actions." Manager only.
    /// Revisions R3: opened from a graph detail panel, it starts with Customer (the customers behind the graph's number) and
    /// Based on already set to that graph.
    /// </summary>
    public partial class LogActionPanel : SidePanelBase
    {
        private readonly ManageRetentionActionsClient _client = new ManageRetentionActionsClient();

        private RiskRow _risk;
        private readonly string _basedOn;
        private readonly List<CustomerChoice> _choices;
        private readonly string _pickFrom;

        public LogActionPanel() : this((RiskRow)null, null) { }

        /// <param name="risk">The customer's row from GET /risk.</param>
        /// <param name="basedOn">The KPI or graph it came from ("Graph 6" from the dashboard's value-at-risk graph); null: none picked.</param>
        public LogActionPanel(RiskRow risk, string basedOn)
        {
            InitializeComponent();
            _risk = risk;
            _basedOn = basedOn;
        }

        /// <summary>From a graph detail panel (Revisions R3): the customers behind the number to pick from, Based on = that graph.</summary>
        /// <param name="pickFrom">The graph's part and number, for the header ("₱150k and up · ₱1,877,690 at stake · 9 customers").</param>
        public LogActionPanel(List<CustomerChoice> customers, string basedOn, string pickFrom) : this((RiskRow)null, basedOn)
        {
            _choices = customers ?? new List<CustomerChoice>();
            _pickFrom = pickFrom;
        }

        /// <summary>Based on, as the chips show it now (for checks).</summary>
        public string BasedOnChip => ChipGroup.SelectedChip(flpSource);

        /// <summary>The customers offered (for checks).</summary>
        public IReadOnlyList<CustomerChoice> Choices => _choices;

        protected override async Task OnLoadDataAsync()
        {
            if (_risk == null && _choices == null) return;
            if (_choices != null)
            {
                // the customer comes first; everything else moves down under it
                pnlPick.Visible = true;
                var push = pnlPick.Height + UiTheme.Px(this, 10);
                foreach (System.Windows.Forms.Control c in pnlBody.Controls)
                    if (c != pnlPick) c.Top += push;
                cboCustomer.BindItems(_choices, nameof(CustomerChoice.Display), nameof(CustomerChoice.CustomerId), "Pick a customer");
                SetHeader("Log action", null, $"For a customer behind {_pickFrom}");
                lblReasons.Text = "Pick a customer to see why they're at risk.";
            }
            else ShowCustomer();
            if (_basedOn != null) ChipGroup.SelectChip(flpSource, InsightSources.ChipFor(_basedOn));
            // the 13 "Based on" chips wrap onto several rows: the box grows to fit them (as the customer panel's history chips)
            // and everything under it moves down by what it grew
            _sourceHeight = flpSource.Height;
            flpSource.SizeChanged += (s, e) => MoveBelowSource();
            flpSource.MaximumSize = flpSource.MinimumSize = new System.Drawing.Size(flpSource.Width, 0);
            flpSource.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
            flpSource.AutoSize = true;
            dtpDue.MinDate = DateTime.Today;
            dtpDue.Value = DateTime.Today.AddDays(ManageRetentionActionsClient.DefaultDueDays);
            btnSave.Text = "Log action";

            var (types, people, me) = await _client.LogActionChoicesAsync();
            types = types.Where(t => t.Code == null).ToList();   // phase 8: an Email offer is logged by sending it (At risk › Email offer)
            cboAction.BindItems(types, nameof(RetentionActionType.Name), nameof(RetentionActionType.ActionTypeId), "Pick an action");
            cboAssigned.BindItems(people, nameof(Assignee.Display), nameof(Assignee.UserId));
            cboAssigned.SelectedItem = me;
            Relayout();
        }

        private void ShowCustomer()
        {
            SetHeader(_risk.CustomerName, _risk.Segment, $"Lifetime value {Formats.Peso(_risk.LifetimeValue, true)} · last sale {Formats.ShortDate(_risk.LastSaleAt)}",
                avatarName: _risk.CustomerName);
            lblReasons.Text = string.IsNullOrEmpty(_risk.Reasons) ? "Not flagged by the at-risk rules today." : _risk.Reasons;
        }

        /// <summary>A customer picked: their segment, value and why they're at risk, as when Log action opens from Retention.</summary>
        private async void cboCustomer_SelectionChangeCommitted(object sender, EventArgs e) => await PickAsync(cboCustomer.SelectedItem as CustomerChoice);

        /// <summary>Picks a customer (the list, and checks).</summary>
        public async Task PickAsync(CustomerChoice choice)
        {
            UiTheme.ClearFieldErrors(pnlPick);
            if (choice == null) return;
            if (cboCustomer.SelectedItem != choice) cboCustomer.SelectedItem = choice;
            try
            {
                var risk = await _client.RiskOfAsync(choice.CustomerId);
                if (IsDisposed || cboCustomer.SelectedItem != choice) return;
                _risk = risk;
                ShowCustomer();
                Relayout();
            }
            catch (ApiException ex) { Fail(ex.Message, cboCustomer); }
        }

        private int _sourceHeight;

        private void MoveBelowSource()
        {
            var grow = flpSource.Height - _sourceHeight;
            if (grow == 0) return;
            var below = flpSource.Top + _sourceHeight;
            _sourceHeight = flpSource.Height;
            foreach (System.Windows.Forms.Control c in pnlBody.Controls)
                if (c != flpSource && c.Top >= below - 1) c.Top += grow;
        }

        private void Relayout()
        {
            int px(float v) => UiTheme.Px(this, v);
            lblReasons.Height = System.Windows.Forms.TextRenderer.MeasureText(lblReasons.Text, lblReasons.Font,
                new System.Drawing.Size(lblReasons.Width, 0), System.Windows.Forms.TextFormatFlags.WordBreak).Height;
            pnlReasons.Height = lblReasons.Bottom + px(8);
            var shift = pnlReasons.Bottom + px(14) - lblAction.Top;
            if (shift != 0)
                foreach (System.Windows.Forms.Control c in pnlBody.Controls)
                    if (c != pnlReasons && c.Top >= lblAction.Top - 1) c.Top += shift;
            _sourceHeight = flpSource.Height;
        }

        protected override async Task<bool> SaveAsync()
        {
            UiTheme.ClearFieldErrors(pnlBody);
            var type = cboAction.SelectedItem as RetentionActionType;
            var chip = ChipGroup.SelectedChip(flpSource);
            var who = cboAssigned.SelectedItem as Assignee;
            var errors = _client.ActionErrors(_risk, type, chip, txtWhy.Text, who);
            foreach (var (field, message) in errors)
                UiTheme.SetFieldError(field == "customerId" ? cboCustomer : field == "actionTypeId" ? cboAction : field == "insightSource" ? flpSource
                    : field == "justification" ? txtWhy : (System.Windows.Forms.Control)cboAssigned, message);
            if (errors.Count > 0) return false;
            try
            {
                await _client.LogActionAsync(_risk, type, chip, txtWhy.Text, who, dtpDue.Value);
            }
            catch (ApiException ex) when (ex.Field == "justification") { return Fail(ex.Message, txtWhy); }
            catch (ApiException ex) when (ex.Field == "actionTypeId") { return Fail(ex.Message, cboAction); }
            catch (ApiException ex) when (ex.Field == "assignedToUserId") { return Fail(ex.Message, cboAssigned); }
            catch (ApiException ex) when (ex.Field == "dueDate") { return Fail(ex.Message, dtpDue); }
            catch (ApiException ex) when (ex.Field == "customerId" && _choices != null) { return Fail(ex.Message, cboCustomer); }   // already has a pending action
            SavedMessage = "Action logged. It's in Retention under Actions.";
            AppEvents.Raise(AppEvents.Retention);
            return true;
        }
    }
}
