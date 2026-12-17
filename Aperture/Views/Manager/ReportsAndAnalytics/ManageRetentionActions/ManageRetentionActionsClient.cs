using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Aperture_CRM.Services;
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

namespace Aperture_CRM.Views.Manager.ReportsAndAnalytics.ManageRetentionActions
{
    /// <summary>
    /// UC Manage retention actions (Lab 2): the At risk and Actions lists, Log action (its rules) and an action's panel,
    /// where the outcome is recorded (RiskListView, ActionsListView, LogActionPanel, ActionPanel).
    /// </summary>
    public sealed class ManageRetentionActionsClient
    {
        public ManageRetentionActionsClient() { }

        // ---------------- At risk ----------------
        public static readonly string[] Shows = { "Both", "At risk", "Lost" };

        /// <summary>One page of At risk and Lost customers from vw_CustomerRisk, sorted by lifetime value.</summary>
        public async Task<(List<RiskListRow> Rows, int Total)> RiskPageAsync(string query, int page, int size, CancellationToken ct, string show, ListSort sort = null)
        {
            var r = await ApiClient.GetAsync<RiskPage>(Lookups.Url("tenant/risk", query, page, size, ("segment", show ?? "Both"), ("sortBy", sort?.By), ("sortDir", sort?.Dir)), ct);
            return (r.Items.Select(x => new RiskListRow
            {
                CustomerId = x.CustomerId, CustomerName = x.CustomerName, Segment = x.Segment, LifetimeValue = x.LifetimeValue,
                LastSale = Formats.ShortDate(x.LastSaleAt),
                Why = string.IsNullOrWhiteSpace(x.MatchedRule) ? x.Reasons : $"[{x.MatchedRule}] {x.Reasons}",
                PendingStatus = x.PendingActionId != null ? "Pending" : null,
                LogAction = x.PendingActionId != null ? "Open action" : "Log action", Risk = x
            }).ToList(), r.Total);
        }

        // ---------------- Actions ----------------
        public static readonly string[] Statuses = { "All", "Pending", "Retained", "No response", "Lost" };

        /// <summary>Staff open on My actions; a Manager on Everyone.</summary>
        public bool StartsOnMine => Session.IsInRole(Roles.Staff);

        public async Task<(List<ActionListRow> Rows, int Total)> ActionsPageAsync(string query, int page, int size, CancellationToken ct,
            object status, bool mine, ListSort sort = null, Tuple<DateTime, DateTime> outcome = null)
        {
            var r = await ApiClient.GetAsync<Paged<RetentionActionView>>(Lookups.Url("tenant/retention/actions", query, page, size,
                ("status", status), ("assigned", mine ? "mine" : "everyone"), ("outcomeFrom", outcome?.Item1), ("outcomeTo", outcome?.Item2),
                ("sortBy", sort?.By), ("sortDir", sort?.Dir)), ct);
            var en = CultureInfo.InvariantCulture;
            return (r.Items.Select(a => new ActionListRow
            {
                ActionId = a.ActionId, Date = Formats.ShortDate(a.CreatedAt), CustomerName = a.CustomerName, Action = a.ActionType,
                BasedOn = InsightSources.ChipFor(a.InsightSource), AssignedTo = a.AssignedToName,
                Due = a.DueDate.ToString(a.DueDate.Year == DateTime.Today.Year ? "MMM d" : "MMM d, yyyy", en) + (a.Overdue ? " · overdue" : ""),
                Status = a.Status
            }).ToList(), r.Total);
        }

        // ---------------- an action's panel ----------------
        public Task<RetentionActionView> ActionAsync(int actionId) => ApiClient.GetAsync<RetentionActionView>($"tenant/retention/actions/{actionId}");

        /// <summary>While Pending, a Manager or the Staff it is assigned to records the outcome; the Admin Client only reads.</summary>
        public bool CanRecordOutcome(RetentionActionView a) =>
            a.Status == "Pending" && !Session.IsInRole(Roles.AdminClient) && (Session.IsInRole(Roles.Manager) || a.AssignedToUserId == Session.UserId);

        /// <summary>POST the outcome: one of the three chips, and notes when it is Lost.</summary>
        public async Task<RetentionActionView> RecordOutcomeAsync(int actionId, string outcome, string notes)
        {
            notes = (notes ?? "").Trim();
            if (outcome == null) throw new InputException("outcome", "Pick Retained, No response or Lost.");
            if (outcome == "Lost" && notes.Length == 0) throw new InputException("notes", "Write what happened before marking this Lost.");
            return await ApiClient.PostAsync<RetentionActionView>($"tenant/retention/actions/{actionId}/outcome", new { outcome, notes });
        }

        // ---------------- Log action ----------------
        public const int DefaultDueDays = 7;
        public const int MinJustification = 15;

        /// <summary>The store's action types, and who can do them (Staff and Managers) with the signed-in user first picked.</summary>
        public async Task<(List<RetentionActionType> Types, List<Assignee> People, Assignee Me)> LogActionChoicesAsync()
        {
            var types = ApiClient.GetAsync<Paged<RetentionActionType>>("tenant/retention/action-types?page=1&size=100");
            var people = ApiClient.GetAsync<List<Assignee>>("tenant/retention/assignees");
            await Task.WhenAll(types, people);
            return (types.Result.Items, people.Result, people.Result.FirstOrDefault(p => p.UserId == Session.UserId) ?? people.Result.FirstOrDefault());
        }

        /// <summary>A customer picked from a graph's list: their segment, value and why they're at risk.</summary>
        public async Task<RiskRow> RiskOfAsync(int customerId) => (await Lookups.CustomerAsync(customerId)).ToRisk();

        /// <summary>
        /// Every rule Log action breaks, as (request field, message): the customer, the action, Based on, why (15 or more
        /// characters) and who will do it. Empty when it can be saved.
        /// </summary>
        public List<(string Field, string Message)> ActionErrors(RiskRow risk, RetentionActionType type, string basedOnChip, string why, Assignee who)
        {
            var errors = new List<(string, string)>();
            if (risk == null) errors.Add(("customerId", "Pick a customer."));
            if (type == null) errors.Add(("actionTypeId", "Pick an action."));
            if (basedOnChip == null) errors.Add(("insightSource", "Pick the KPI or graph this is based on."));
            if ((why ?? "").Trim().Length < MinJustification) errors.Add(("justification", "Write why this action fits this customer."));
            if (who == null) errors.Add(("assignedToUserId", "Pick who will do it."));
            return errors;
        }

        /// <summary>POST /tenant/retention/actions, after ActionErrors is empty.</summary>
        public Task LogActionAsync(RiskRow risk, RetentionActionType type, string basedOnChip, string why, Assignee who, DateTime due) =>
            ApiClient.PostAsync<RetentionActionView>("tenant/retention/actions", new
            {
                customerId = risk.CustomerId, actionTypeId = type.ActionTypeId, insightSource = InsightSources.ValueFor(basedOnChip),
                justification = why.Trim(), assignedToUserId = who.UserId, dueDate = due.Date
            });
    }
}
