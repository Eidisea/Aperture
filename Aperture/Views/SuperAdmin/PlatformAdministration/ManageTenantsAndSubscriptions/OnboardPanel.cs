using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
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
using Aperture_CRM.Models.Shared.Rules;
using Aperture_CRM.Models.SuperAdmin.PlatformAdministration;
using Aperture_CRM.Views.SuperAdmin.PlatformAdministration.ViewMasterDashboard;

namespace Aperture_CRM.Views.SuperAdmin.PlatformAdministration.ManageTenantsAndSubscriptions
{
    /// <summary>
    /// Onboard tenant (UC-09, Mode B; Super Admin): the store, its first Admin Client, and the database and SQL login made in
    /// MonsterASP beforehand. On 201 the form gives way, in place, to the temporary password with one Copy button: it is shown
    /// once and cannot be read again. Every refusal shows under its field; a database the API can't reach or migrate shows
    /// under the database fields (errors.database).
    /// </summary>
    public partial class OnboardPanel : SidePanelBase
    {
        private readonly ManageTenantsClient _client = new ManageTenantsClient();
        private List<PlanView> _plans = new List<PlanView>();

        public OnboardPanel()
        {
            InitializeComponent();
        }

        protected override async Task OnLoadDataAsync()
        {
            SetHeader("Onboard tenant", null, "A new store with its own database");
            btnSave.Text = "Add store";
            dtpSubscriptionStart.Value = DateTime.Today;
            dtpSubscriptionEnd.Value = DateTime.Today.AddYears(1);
            _plans = await _client.PlansAsync();
            cboPlan.BindStrings(_plans.Select(PlanText), _plans.Select(PlanText).FirstOrDefault());
        }

        private static string PlanText(PlanView p) => $"{p.PlanName} · {ManageTenantsClient.Money(p.MonthlyFee)} / month";

        /// <summary>The control under which each request field's message goes.</summary>
        private Control ControlOf(string key)
        {
            switch (key)
            {
                case "companyCode": return txtCompanyCode;
                case "companyName": return txtCompanyName;
                case "planCode": return cboPlan;
                case "subscriptionStart": return dtpSubscriptionStart;
                case "subscriptionEnd": return dtpSubscriptionEnd;
                case "adminFullName": return txtAdminFullName;
                case "adminUsername": return txtAdminUsername;
                case "serverName": return txtServerName;
                case "databaseName": return txtDatabaseName;
                case "sqlUserId": return txtSqlUserId;
                case "sqlPassword": return txtSqlPassword;
                default: return null;
            }
        }

        protected override async Task<bool> SaveAsync()
        {
            var o = new ManageTenantsClient.Onboarding
            {
                CompanyCode = txtCompanyCode.Text, CompanyName = txtCompanyName.Text,
                PlanCode = _plans.FirstOrDefault(p => PlanText(p) == cboPlan.SelectedItem as string)?.PlanCode,
                SubscriptionStart = dtpSubscriptionStart.Value, SubscriptionEnd = dtpSubscriptionEnd.Value,
                AdminFullName = txtAdminFullName.Text, AdminUsername = txtAdminUsername.Text,
                ServerName = txtServerName.Text, DatabaseName = txtDatabaseName.Text, SqlUserId = txtSqlUserId.Text, SqlPassword = txtSqlPassword.Text
            };
            TenantOnboarded created;
            try { created = await _client.OnboardAsync(o); }
            catch (ManageTenantsClient.InputErrors ex) { return ShowAll(ex.Errors); }
            catch (ApiException ex) when (ex.Errors.ContainsKey("database"))
            {
                // the API reached no database with this login, or couldn't set it up: all four fields are suspect
                UiTheme.ShowFieldError(errDatabase, ex.Errors["database"], txtServerName, txtDatabaseName, txtSqlUserId, txtSqlPassword);
                txtServerName.Focus();
                return false;
            }
            catch (ApiException ex) when (ex.Errors.Count > 0) { return ShowAll(ex.Errors); }
            catch (ApiException ex) { return Fail(ex.Message); }   // 503 (no master key) and the like: the footer

            ShowCreated(created);
            return true;
        }

        /// <summary>Every message under its own field; any with no field goes to the footer. The first field takes the focus.</summary>
        private bool ShowAll(IEnumerable<KeyValuePair<string, string>> errors)
        {
            Control first = null;
            var rest = new List<string>();
            foreach (var e in errors)
            {
                var at = ControlOf(e.Key);
                if (at == null) { rest.Add(e.Value); continue; }
                UiTheme.SetFieldError(at, e.Value);
                if (first == null) first = at;
            }
            UiTheme.ShowMessage(lblMessage, string.Join(Environment.NewLine, rest), isError: true);
            first?.Focus();
            return false;
        }

        /// <summary>The form gives way to the one-time password.</summary>
        private void ShowCreated(TenantOnboarded created)
        {
            var t = created.Tenant?.Tenant;
            var first = FieldRules.FirstName(created.AdminFullName ?? "");
            pnlForm.Visible = false;
            lblPassword.Text = created.TemporaryPassword ?? "";
            lblPasswordHelp.Text = $"Shown once, and it can't be read again. Give it to {first} with the username {created.AdminUsername}; "
                + "they choose their own password at first sign-in.";
            pnlPassword.Top = UiTheme.Px(this, 16);
            pnlPassword.Visible = true;
            SetHeader(t?.CompanyName ?? "Store added", "Active", t == null ? null : $"{t.CompanyCode} · {t.PlanName} plan");
            SavedMessage = $"Store added. {created.AdminUsername} can sign in now.";
            AppEvents.Raise(AppEvents.Tenants);
        }

        private void btnCopy_Click(object sender, EventArgs e)
        {
            if (lblPassword.Text.Length == 0) return;
            try
            {
                Clipboard.SetText(lblPassword.Text);
                UiTheme.ShowMessage(lblMessage, "Password copied.", isError: false);
            }
            catch (System.Runtime.InteropServices.ExternalException) { UiTheme.ShowMessage(lblMessage, "Couldn't copy. Select it and copy it by hand.", isError: true); }
        }
    }
}
