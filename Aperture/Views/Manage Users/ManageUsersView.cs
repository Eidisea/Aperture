using System;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using Aperture_CRM.Controllers;
using Aperture_CRM.Models.Rows;
using Aperture_CRM.Models;
using Aperture_CRM.Services;
using Aperture_CRM.Views.Shared.Base;
using Aperture_CRM.Views.Shared;

namespace Aperture_CRM.Views.Manage_Users
{
    /// <summary>
    /// Users (plan 5.11; Admin Client): Name, Username, Role, Last sign-in, Status. Search name or username; filter Role.
    /// Add user opens the user panel; a row opens that user, where they can be disabled or enabled again.
    /// The Branch column joins on Premium in the Final Lab.
    /// </summary>
    public partial class ManageUsersView : ViewBase
    {
        private readonly ManageUsersController _controller = new ManageUsersController();

        public ManageUsersView()
        {
            InitializeComponent();
            AppEvents.Changed += OnChanged;
            Disposed += (s, e) => AppEvents.Changed -= OnChanged;
        }

        protected override string CountNoun => "users";

        protected override Task OnFirstShownAsync()
        {
            cboRole.BindStrings(ManageUsersController.RoleFilters, "All");
            return RefreshAsync();
        }

        private async void OnChanged(string what)
        {
            if (what == AppEvents.Users && !IsDisposed) await RefreshAsync();
        }

        protected override async Task<int> LoadPageAsync(string query, int page, int size, CancellationToken ct)
        {
            var (rows, total) = await _controller.PageAsync(query, page, size, ct, FilterValue("role"));
            dgvMain.ShowRows(rows,
                new Col(nameof(UserListRow.FullName), "Name", weight: 170),
                new Col(nameof(UserListRow.Username), "Username", weight: 130),
                new Col(nameof(UserListRow.Role), "Role", weight: 90),
                new Col(nameof(UserListRow.LastSignIn), "Last sign-in", weight: 120),
                new Col(nameof(UserListRow.Status), "Status", weight: 80));
            return total;
        }

        protected override string EmptyText() => !string.IsNullOrEmpty(Query)
            ? $"No users match \"{Query}\". Check the name or username."
            : "No users with this role.";

        private void cboRole_SelectionChangeCommitted(object sender, EventArgs e)
        {
            var label = (string)cboRole.SelectedItem;
            SetFilter("role", "Role: " + label, _controller.RoleValue(label));
        }

        protected override void OnFilterRemoved(string key)
        {
            if (key == "role") cboRole.SelectedIndex = 0;
        }

        private void dgvMain_CellClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex >= 0) OpenSelected();
        }

        private void dgvMain_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode != Keys.Enter) return;
            e.SuppressKeyPress = true;
            OpenSelected();
        }

        private void OpenSelected()
        {
            if (dgvMain.Selected<UserListRow>() is UserListRow row) MainShellForm.Current?.OpenPanel(new UserPanel(row.User));
        }

        private void btnAdd_Click(object sender, EventArgs e) => MainShellForm.Current?.OpenPanel(new UserPanel(null));
    }
}
