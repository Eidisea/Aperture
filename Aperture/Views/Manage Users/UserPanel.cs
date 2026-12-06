using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using Aperture_CRM.Models;
using Aperture_CRM.Services;
using Aperture_CRM.Themes;
using Aperture_CRM.Views.Shared.Base;
using Aperture_CRM.Views.Shared.Dialogs;
using Aperture_CRM.Views.Shared.Components;

namespace Aperture_CRM.Views.Manage_Users
{
    /// <summary>
    /// Add user (plan 5.11): Full name · Username (suggested from the name; unique across all stores, a number is added
    /// when taken) · Role (chips: Staff, Manager). Saving shows the temporary password once, with Copy; the user picks
    /// their own at first sign-in. For an existing user: their details, and Disable user (with its dialog) or Enable user.
    /// </summary>
    public partial class UserPanel : SidePanelBase
    {
        private static readonly string[] RoleChips = { "Staff", "Manager" };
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
            btnDisable.Visible = !IsAdd && _user.IsActive && _user.UserId != Session.UserId;
            btnEnable.Visible = !IsAdd && !_user.IsActive;
            if (IsAdd)
            {
                SetHeader("Add user", null, "They sign in with a temporary password and choose their own.");
                ChipGroup.SetChips(flpRole, RoleChips, "Staff");
                btnSave.Text = "Add user";
                return Task.CompletedTask;
            }
            ShowUser(_user);
            return Task.CompletedTask;
        }

        private void ShowUser(UserView u)
        {
            SetViewOnly();
            SetHeader(u.FullName, u.Status, $"{u.Username} · {u.RoleName}", avatarName: u.FullName);
            UiTheme.SetKeyValues(pnlInfo, new[]
            {
                Pair("Username", u.Username),
                Pair("Role", u.RoleName),
                Pair("Last sign-in", ManageUsersView.SignedIn(u.LastSignInAt)),
                Pair("Status", u.Status),
            });
            lblInfoNote.Top = pnlInfo.Bottom + UiTheme.Px(this, 12);
            lblInfoNote.Text = u.UserId == Session.UserId ? "This is you. Another admin would have to disable your account."
                : u.IsActive ? "Disabling stops them signing in. Everything they recorded stays."
                : "Disabled: they can't sign in. Enable them to let them back in with their old password.";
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
            var name = txtName.Text.Trim();
            var ticket = ++_suggestTicket;
            if (name.Length == 0) { SetUsername(""); return; }
            string suggestion;
            try { suggestion = (await ApiClient.GetAsync<Suggestion>("tenant/users/suggest-username?fullName=" + Uri.EscapeDataString(name))).Username; }
            catch (ApiException) { return; }   // the save checks again
            if (ticket == _suggestTicket && !_usernameTyped && !IsDisposed) SetUsername(suggestion);
        }

        private void SetUsername(string value)
        {
            _settingUsername = true;
            txtUsername.Text = value;
            _settingUsername = false;
        }

        private sealed class Suggestion { public string Username { get; set; } }

        // ---------------- save: the temporary password, once ----------------
        protected override async Task<bool> SaveAsync()
        {
            var name = txtName.Text.Trim();
            if (name.Length == 0) return Fail("Enter the full name.", txtName);
            _suggestTimer.Stop();
            if (txtUsername.TextLength == 0 && !_usernameTyped) await SuggestAsync();
            var username = txtUsername.Text.Trim();
            if (username.Length == 0) return Fail("Enter a username.", txtUsername);
            var role = ChipGroup.SelectedChip(flpRole) ?? "Staff";
            UserCreated created;
            try
            {
                created = await ApiClient.PostAsync<UserCreated>("tenant/users", new { fullName = name, username, role });
            }
            catch (ApiException ex) when (ex.Field == "username" && ex.ExtraText("suggestion") is string free)
            {
                SetUsername(free);   // taken somewhere: the next free one, as the plan says
                _usernameTyped = true;
                return Fail(ex.Message, txtUsername);
            }
            catch (ApiException ex) when (ex.Field == "fullName") { return Fail(ex.Message, txtName); }
            catch (ApiException ex) when (ex.Field == "username") { return Fail(ex.Message, txtUsername); }

            txtName.ReadOnly = txtUsername.ReadOnly = true;
            flpRole.Enabled = false;
            lblPassword.Text = created.TemporaryPassword;
            lblPasswordHelp.Text = $"Shown once. Give it to {FirstName(name)}; they choose their own password at first sign-in.";
            pnlAdd.Height = lblRoleHelp.Bottom;   // the card goes right under the form, never under it
            pnlPassword.Top = pnlAdd.Bottom + UiTheme.Px(this, 16);
            pnlPassword.Visible = true;
            pnlPassword.BringToFront();
            SetHeader(name, "Active", $"{created.User.Username} · {created.User.RoleName}", avatarName: name);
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
                await ApiClient.PostAsync($"tenant/users/{_user.UserId}/{(active ? "enable" : "disable")}", new { });
                _user.IsActive = active;
                btnDisable.Visible = active && _user.UserId != Session.UserId;
                btnEnable.Visible = !active;
                ShowUser(_user);
                UiTheme.ShowMessage(lblMessage, active ? $"{_user.FullName} can sign in again." : $"{_user.FullName} is disabled.", isError: false);
                AppEvents.Raise(AppEvents.Users);
            }
            catch (ApiException ex) { Fail(ex.Message); }
        }

        private static string FirstName(string name) => (name ?? "").Split(' ').FirstOrDefault(p => p.Length > 0) ?? name;
        private static KeyValuePair<string, string> Pair(string k, string v) => new KeyValuePair<string, string>(k, v);
    }
}
