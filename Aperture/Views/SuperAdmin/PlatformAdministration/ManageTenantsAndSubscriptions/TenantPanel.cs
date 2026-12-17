using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using Aperture_CRM.Services;
using Aperture_CRM.Themes;
using Aperture_CRM.Views.Shared;
using Aperture_CRM.Views.Shared.Base;
using Aperture_CRM.Views.Shared.Dialogs;
using Aperture_CRM.Models.AdminClient.StoreAdministration;
using Aperture_CRM.Models.Manager.ReportsAndAnalytics;
using Aperture_CRM.Models.Shared.Auth;
using Aperture_CRM.Models.Shared.Common;
using Aperture_CRM.Models.Shared.MessageStaff;
using Aperture_CRM.Models.Shared.ReportsAndAnalytics;
using Aperture_CRM.Models.SuperAdmin.PlatformAdministration;
using Aperture_CRM.Views.SuperAdmin.PlatformAdministration.ViewMasterDashboard;

namespace Aperture_CRM.Views.SuperAdmin.PlatformAdministration.ManageTenantsAndSubscriptions
{
    /// <summary>
    /// A store's panel (UC-09; Super Admin): what it pays and until when, its users and database, and the three things the
    /// Super Admin changes in one place: the plan, the subscription dates (Save changes), and Suspend or Reactivate in the
    /// header. Every refusal from the API shows under its field (errors.planCode, errors.subscriptionStart/End).
    /// </summary>
    public partial class TenantPanel : SidePanelBase
    {
        private static readonly CultureInfo En = CultureInfo.GetCultureInfo("en-US");
        private readonly ManageTenantsClient _client = new ManageTenantsClient();
        private readonly int _companyId;
        private TenantDetail _detail;
        private List<PlanView> _plans = new List<PlanView>();

        public TenantPanel() : this(0) { }

        public TenantPanel(int companyId)
        {
            InitializeComponent();
            _companyId = companyId;
        }

        protected override async Task OnLoadDataAsync()
        {
            btnSave.Text = "Save changes";
            _plans = await _client.PlansAsync();
            cboPlan.BindStrings(_plans.Select(PlanText));
            Show(await _client.DetailAsync(_companyId));
        }

        private static string PlanText(PlanView p) => $"{p.PlanName} · {ManageTenantsClient.Money(p.MonthlyFee)} / month";

        private void Show(TenantDetail d)
        {
            _detail = d;
            var t = d.Tenant;
            var status = ManageTenantsClient.StatusOf(t);
            var suspended = status == "Suspended";
            btnSuspend.Visible = !suspended;   // before SetHeader: it lays out the header's actions from what is visible
            btnReactivate.Visible = suspended;
            SetHeader(t.CompanyName, status, $"{t.CompanyCode} · {t.PlanName} plan");
            var rows = new List<KeyValuePair<string, string>>
            {
                Pair("Code", t.CompanyCode),
                Pair("Plan", $"{t.PlanName} · {ManageTenantsClient.Money(t.MonthlyFee)} / month"),
                Pair("Subscription", $"{t.SubscriptionStart.ToString("MMM d, yyyy", En)} – {t.SubscriptionEnd.ToString("MMM d, yyyy", En)}"),
                Pair("Days left", ManageTenantsClient.DaysLeft(t)),
                Pair("Users", $"{d.ActiveUsers:N0} active · {d.DisabledUsers:N0} disabled"),
            };
            if (d.Database != null) rows.Add(Pair("Database", $"{d.Database.DatabaseName} on {d.Database.ServerName}"));
            rows.Add(Pair("Added", t.CreatedAt.ToString("MMM d, yyyy", En)));
            UiTheme.SetKeyValues(pnlInfo, rows.ToArray());
            pnlEdit.Top = pnlInfo.Bottom + UiTheme.Px(this, 16);

            var plan = _plans.FirstOrDefault(p => p.PlanCode == t.PlanCode);
            cboPlan.SelectedItem = plan == null ? null : PlanText(plan);
            dtpSubscriptionStart.Value = t.SubscriptionStart.Date;
            dtpSubscriptionEnd.Value = t.SubscriptionEnd.Date;

            lblStateNote.Text = suspended ? "Suspended: nobody at this store can sign in. Reactivate it to let them back in."
                : status == "Expired" ? "The subscription has ended, so nobody at this store can sign in. Move the end date forward to renew it."
                : "";
        }

        private static KeyValuePair<string, string> Pair(string k, string v) => new KeyValuePair<string, string>(k, v);

        private string PickedPlanCode() => _plans.FirstOrDefault(p => PlanText(p) == cboPlan.SelectedItem as string)?.PlanCode;

        /// <summary>Saves what changed: the plan, the dates, or both. The panel stays open for the next change.</summary>
        protected override async Task<bool> SaveAsync()
        {
            var t = _detail.Tenant;
            var planCode = PickedPlanCode();
            var planChanged = planCode != t.PlanCode;
            var datesChanged = dtpSubscriptionStart.Value.Date != t.SubscriptionStart.Date || dtpSubscriptionEnd.Value.Date != t.SubscriptionEnd.Date;
            if (!planChanged && !datesChanged) return Fail("Nothing to save. Change the plan or a date first.");

            var done = new List<string>();
            try
            {
                // dates first: a refused date leaves the plan as it was, so one Save never half-applies
                if (datesChanged)
                {
                    _detail = await _client.ChangeSubscriptionAsync(_companyId, dtpSubscriptionStart.Value, dtpSubscriptionEnd.Value);
                    done.Add($"Subscription now ends {_detail.Tenant.SubscriptionEnd.ToString("MMM d, yyyy", En)}.");
                }
                if (planChanged)
                {
                    _detail = await _client.ChangePlanAsync(_companyId, planCode);
                    done.Add($"Plan changed to {_detail.Tenant.PlanName}.");
                }
            }
            catch (InputException ex) { return ShowError(ex, ("planCode", cboPlan)); }
            catch (ApiException ex)
            {
                if (done.Count > 0) { Show(_detail); AppEvents.Raise(AppEvents.Tenants); }
                return ShowError(ex, ("planCode", cboPlan));
            }

            Show(_detail);
            AppEvents.Raise(AppEvents.Tenants);
            var message = string.Join(" ", done);
            SavedMessage = message;
            BeginInvoke(new Action(() => { if (!IsDisposed) ResumeEditing(message); }));
            return true;
        }

        private async void btnSuspend_Click(object sender, EventArgs e)
        {
            var name = _detail.Tenant.CompanyName;
            using (var confirm = new ConfirmDialog($"Suspend {name}?",
                $"Nobody at {name} can sign in until you reactivate it. Their records stay.", "Suspend store"))
                if (confirm.ShowDialog(FindForm()) != System.Windows.Forms.DialogResult.OK) return;
            await SetActiveAsync(false);
        }

        private async void btnReactivate_Click(object sender, EventArgs e) => await SetActiveAsync(true);

        private async Task SetActiveAsync(bool active)
        {
            UiTheme.ShowMessage(lblMessage, "", isError: false);
            btnSuspend.Enabled = btnReactivate.Enabled = false;
            try
            {
                Show(await _client.SetActiveAsync(_companyId, active));
                UiTheme.ShowMessage(lblMessage, active ? $"{_detail.Tenant.CompanyName} can sign in again." : $"{_detail.Tenant.CompanyName} is suspended.", isError: false);
                AppEvents.Raise(AppEvents.Tenants);
            }
            catch (ApiException ex) { Fail(ex.Message); }
            finally { if (!IsDisposed) btnSuspend.Enabled = btnReactivate.Enabled = true; }
        }
    }
}
