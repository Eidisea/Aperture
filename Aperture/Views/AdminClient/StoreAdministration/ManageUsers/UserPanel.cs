using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using Aperture_CRM.Services;
using Aperture_CRM.Themes;
using Aperture_CRM.Views.Shared;
using Aperture_CRM.Views.Shared.Base;
using Aperture_CRM.Views.Shared.Components;
using Aperture_CRM.Views.Shared.Dialogs;
using Aperture_CRM.Models.AdminClient.StoreAdministration;
using Aperture_CRM.Models.Manager.ReportsAndAnalytics;
using Aperture_CRM.Models.Shared.Auth;
using Aperture_CRM.Models.Shared.Common;
using Aperture_CRM.Models.Shared.MessageStaff;
using Aperture_CRM.Models.Shared.ReportsAndAnalytics;
using Aperture_CRM.Models.Shared.Rules;
using Aperture_CRM.Models.SuperAdmin.PlatformAdministration;
using Aperture_CRM.Views.AdminClient.StoreAdministration.ManageBranches;

namespace Aperture_CRM.Views.AdminClient.StoreAdministration.ManageUsers
{
    /// <summary>
    /// Add user (plan 5.11): Full name · Username (suggested from the name; unique across all stores, a number is added
    /// when taken) · Role (chips: Staff, Manager). Saving shows the temporary password once, with Copy; the user picks
    /// their own at first sign-in. For an existing user: their details, and Disable user (with its dialog) or Enable user.
    /// On Premium (FRONTEND-HANDOFF §6.1) a new user gets a Branch, and an existing user's Branch picker moves them at once.
    /// </summary>
    public partial class UserPanel : SidePanelBase
    {
        private readonly ManageUsersClient _client = new ManageUsersClient();

        private readonly UserView _user;
        private readonly Timer _suggestTimer = new Timer { Interval = 300 };
        private bool _usernameTyped, _settingUsername;
        private int _suggestTicket;

        public UserPanel() : this(null) { }

        public UserPanel(UserView user)
        {
            InitializeComponent();
            _user = user;
            _suggestTimer.Tick += async (s, e) => { _suggestTimer.Stop(); await SuggestAsync(); };
            Disposed += (s, e) => _suggestTimer.Dispose();
        }

        private bool IsAdd => _user == null;

        protected override Task OnLoadDataAsync()
        {
            pnlAdd.Visible = IsAdd;
            pnlInfo.Visible = lblInfoNote.Visible = !IsAdd;
            btnDisable.Visible = !IsAdd && _client.CanDisable(_user);
            btnEnable.Visible = !IsAdd && !_user.IsActive;
            var branches = ManageUsersClient.ShowsBranches;
            if (IsAdd)
            {
                SetHeader("Add user", null, "They sign in with a temporary password and choose their own.");
                btnSave.Text = "Add user";
                lblBranch.Visible = cboBranch.Visible = branches;
                if (branches)
                {
                    // the branch the top bar shows, else Main Branch
                    var start = Session.ActiveBranchId is int id ? Session.NameOfBranch(id) : Session.Branches.FirstOrDefault()?.BranchName;
                    cboBranch.BindStrings(Session.Branches.Select(b => b.BranchName), start);
                }
                else pnlAdd.Height = lblRoleHelp.Bottom;
                return Task.CompletedTask;
            }
            ShowUser(_user);
            return Task.CompletedTask;
        }

        private void ShowUser(UserView u)
        {
            SetViewOnly();
            SetHeader(u.FullName, u.Status, $"{u.Username} · {u.RoleName}", avatarName: u.FullName);
            var branches = ManageUsersClient.ShowsBranches;
            var rows = new List<KeyValuePair<string, string>> { Pair("Username", u.Username), Pair("Role", u.RoleName) };
            if (branches) rows.Add(Pair("Branch", ManageUsersClient.BranchOf(u)));
            rows.Add(Pair("Last sign-in", Formats.SignedIn(u.LastSignInAt)));
            rows.Add(Pair("Status", u.Status));
            UiTheme.SetKeyValues(pnlInfo, rows.ToArray());
            lblInfoNote.Top = pnlInfo.Bottom + UiTheme.Px(this, 12);
            lblMoveBranch.Visible = cboMoveBranch.Visible = branches;
            if (branches)
            {
                lblMoveBranch.Top = lblInfoNote.Bottom + UiTheme.Px(this, 16);
                cboMoveBranch.Top = lblMoveBranch.Bottom + UiTheme.Px(this, 8);
                errMoveBranch.Top = cboMoveBranch.Bottom + UiTheme.Px(this, 4);
                var current = ManageUsersClient.BranchOf(u);
                var names = Session.Branches.Select(b => b.BranchName).ToList();
                if (!names.Contains(current)) names.Insert(0, current);   // a closed branch still shows where they are
                cboMoveBranch.BindStrings(names, current);
            }
            lblInfoNote.Text = _client.IsMe(u) ? "This is you. Another admin would have to disable your account."
                : u.IsActive ? "Disabling stops them signing in. Everything they recorded stays."
                : "Disabled: they can't sign in. Enable them to let them back in with their old password.";
        }

        // ---------------- moving a user (Premium) ----------------
        /// <summary>An arrow key on the closed picker opens it rather than moving the user at every press; Enter in the list moves them.</summary>
        private void cboMoveBranch_KeyDown(object sender, KeyEventArgs e)
        {
            if (cboMoveBranch.DroppedDown) return;
            if (e.KeyCode == Keys.Up || e.KeyCode == Keys.Down || e.KeyCode == Keys.PageUp || e.KeyCode == Keys.PageDown
                || e.KeyCode == Keys.Home || e.KeyCode == Keys.End)
            {
                e.Handled = e.SuppressKeyPress = true;
                cboMoveBranch.DroppedDown = true;
            }
            else if (e.KeyCode >= Keys.A && e.KeyCode <= Keys.Z && !e.Control && !e.Alt) cboMoveBranch.DroppedDown = true;   // typing a name opens the list first
        }

        private async void cboMoveBranch_SelectionChangeCommitted(object sender, EventArgs e)
        {
            var current = ManageUsersClient.BranchOf(_user);
            var target = Session.Branches.FirstOrDefault(b => b.BranchName == (string)cboMoveBranch.SelectedItem);
            if (target == null || target.BranchName == current) return;
            UiTheme.SetFieldError(cboMoveBranch, null);
            cboMoveBranch.Enabled = false;
            UseWaitCursor = true;
            try
            {
                var saved = await _client.MoveUserAsync(_user, target.BranchId);
                _user.BranchId = saved?.BranchId ?? target.BranchId;
                _user.BranchName = saved?.BranchName ?? target.BranchName;
                ShowUser(_user);
                UiTheme.ShowMessage(lblMessage, $"{FieldRules.FirstName(_user.FullName)} now works at {_user.BranchName}.", isError: false);
                AppEvents.Raise(AppEvents.Users);
            }
            catch (ApiException ex)
            {
                cboMoveBranch.SelectedItem = current;
                Fail(ex.Message, cboMoveBranch);
            }
            finally
            {
                UseWaitCursor = false;
                if (!IsDisposed) cboMoveBranch.Enabled = true;
            }
        }

        // ---------------- the username suggestion ----------------
        private void txtName_TextChanged(object sender, EventArgs e)
        {
            if (_usernameTyped) return;   // once the admin types a username, the name no longer changes it
            _suggestTimer.Stop();
            _suggestTimer.Start();
        }

        private void txtUsername_TextChanged(object sender, EventArgs e)
        {
            if (_settingUsername) return;
            _usernameTyped = txtUsername.TextLength > 0;
            UiTheme.SetFieldError(txtUsername, null);
        }

        private async Task SuggestAsync()
        {
            var ticket = ++_suggestTicket;
            var suggestion = await _client.SuggestUsernameAsync(txtName.Text);
            if (suggestion == null) return;   // the save checks again
            if (suggestion.Length == 0) { SetUsername(""); return; }
            if (ticket == _suggestTicket && !_usernameTyped && !IsDisposed) SetUsername(suggestion);
        }

        private void SetUsername(string value)
        {
            _settingUsername = true;
            txtUsername.Text = value;
            _settingUsername = false;
        }

        // ---------------- save: the temporary password, once ----------------
        protected override async Task<bool> SaveAsync()
        {
            _suggestTimer.Stop();
            if (txtName.Text.Trim().Length > 0 && txtUsername.TextLength == 0 && !_usernameTyped) await SuggestAsync();
            var name = txtName.Text.Trim();
            UserCreated created;
            try
            {
                var branch = cboBranch.Visible ? Session.Branches.FirstOrDefault(b => b.BranchName == (string)cboBranch.SelectedItem) : null;
                created = await _client.AddUserAsync(txtName.Text, txtUsername.Text, ChipGroup.SelectedChip(flpRole), branch?.BranchId);
            }
            catch (InputException ex) { return Fail(ex.Message, ex.Field == "fullName" ? (Control)txtName : txtUsername); }
            catch (ApiException ex) when (ex.Field == "username" && ex.ExtraText("suggestion") is string free)
            {
                SetUsername(free);   // taken somewhere: the next free one, as the plan says
                _usernameTyped = true;
                return Fail(ex.Message, txtUsername);
            }
            catch (ApiException ex) when (ex.Field == "fullName") { return Fail(ex.Message, txtName); }
            catch (ApiException ex) when (ex.Field == "username") { return Fail(ex.Message, txtUsername); }
            catch (ApiException ex) when (ex.Field == "branchId") { return Fail(ex.Message, cboBranch); }

            txtName.ReadOnly = txtUsername.ReadOnly = true;
            flpRole.Enabled = cboBranch.Enabled = false;
            lblPassword.Text = created.TemporaryPassword;
            lblPasswordHelp.Text = $"Shown once. Give it to {FieldRules.FirstName(name)}; they choose their own password at first sign-in.";
            pnlAdd.Height = cboBranch.Visible ? cboBranch.Bottom : lblRoleHelp.Bottom;   // the card goes right under the form, never under it
            pnlPassword.Top = pnlAdd.Bottom + UiTheme.Px(this, 16);
            pnlPassword.Visible = true;
            pnlPassword.BringToFront();
            SetHeader(name, "Active", cboBranch.Visible ? $"{created.User.Username} · {created.User.RoleName} · {ManageUsersClient.BranchOf(created.User)}"
                : $"{created.User.Username} · {created.User.RoleName}", avatarName: name);
            SavedMessage = $"User added. {created.User.Username} can sign in now.";
            AppEvents.Raise(AppEvents.Users);
            return true;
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

        // ---------------- disable and enable ----------------
        private async void btnDisable_Click(object sender, EventArgs e)
        {
            using (var confirm = new ConfirmDialog($"Disable {_user.FullName}?", $"{_user.FullName} won't be able to sign in. Their records stay.", "Disable user"))
                if (confirm.ShowDialog(FindForm()) != DialogResult.OK) return;
            await SetActiveAsync(false);
        }

        private async void btnEnable_Click(object sender, EventArgs e) => await SetActiveAsync(true);

        private async Task SetActiveAsync(bool active)
        {
            try
            {
                await _client.SetActiveAsync(_user.UserId, active);
                _user.IsActive = active;
                btnDisable.Visible = _client.CanDisable(_user);
                btnEnable.Visible = !active;
                ShowUser(_user);
                UiTheme.ShowMessage(lblMessage, active ? $"{_user.FullName} can sign in again." : $"{_user.FullName} is disabled.", isError: false);
                AppEvents.Raise(AppEvents.Users);
            }
            catch (ApiException ex) { Fail(ex.Message); }
        }

        private static KeyValuePair<string, string> Pair(string k, string v) => new KeyValuePair<string, string>(k, v);
    }
}
