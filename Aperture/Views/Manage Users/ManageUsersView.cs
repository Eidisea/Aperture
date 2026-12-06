using System;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using Aperture_CRM.Models;
using Aperture_CRM.Services;
using Aperture_CRM.Views.Shared;
using Aperture_CRM.Views.Shared.Base;

namespace Aperture_CRM.Views.Manage_Users
{
    /// <summary>
    /// Users (plan 5.11; Admin Client): Name, Username, Role, Last sign-in, Status. Search name or username; filter Role.
    /// Add user opens the user panel; a row opens that user, where they can be disabled or enabled again.
    /// The Branch column joins on Premium in the Final Lab.
    /// </summary>
    public partial class ManageUsersView : ViewBase
    {
        private static readonly string[] RoleFilters = { "All", "Staff", "Manager", "Admin Client" };

        private sealed class Row
        {
            public string FullName { get; set; }
            public string Username { get; set; }
            public string Role { get; set; }
            public string LastSignIn { get; set; }
            public string Status { get; set; }
            public UserView User { get; set; }
        }

        public ManageUsersView()
        {
            InitializeComponent();
            AppEvents.Changed += OnChanged;
            Disposed += (s, e) => AppEvents.Changed -= OnChanged;
        }

        protected override string CountNoun => "users";

        protected override Task OnFirstShownAsync()
        {
            cboRole.BindStrings(RoleFilters, "All");
            return RefreshAsync();
        }

        private async void OnChanged(string what)
        {
            if (what == AppEvents.Users && !IsDisposed) await RefreshAsync();
        }

        protected override async Task<int> LoadPageAsync(string query, int page, int size, CancellationToken ct)
        {
            var result = await Lookups.PageAsync<UserView>("tenant/users", query, page, size, ct, ("role", FilterValue("role")));
            dgvMain.ShowRows(result.Items.Select(u => new Row
                {
                    FullName = u.FullName, Username = u.Username, Role = u.RoleName, LastSignIn = SignedIn(u.LastSignInAt),
                    Status = u.Status, User = u
                }).ToList(),
                new Col(nameof(Row.FullName), "Name", weight: 170),
                new Col(nameof(Row.Username), "Username", weight: 130),
                new Col(nameof(Row.Role), "Role", weight: 90),
                new Col(nameof(Row.LastSignIn), "Last sign-in", weight: 120),
                new Col(nameof(Row.Status), "Status", weight: 80));
            return result.Total;
        }

        /// <summary>"Today, 9:14 AM", "Yesterday", "Nov 9", or "Never" (stored in UTC).</summary>
        public static string SignedIn(DateTime? utc)
        {
            if (utc == null) return "Never";
            var at = DateTime.SpecifyKind(utc.Value, DateTimeKind.Utc).ToLocalTime();
            if (at.Date == DateTime.Today) return "Today, " + at.ToString("h:mm tt", CultureInfo.InvariantCulture);
            if (at.Date == DateTime.Today.AddDays(-1)) return "Yesterday";
            return at.ToString(at.Year == DateTime.Today.Year ? "MMM d" : "MMM d, yyyy", CultureInfo.InvariantCulture);
        }

        protected override string EmptyText() => !string.IsNullOrEmpty(Query)
            ? $"No users match \"{Query}\". Check the name or username."
            : "No users with this role.";

        private void cboRole_SelectionChangeCommitted(object sender, EventArgs e)
        {
            var label = (string)cboRole.SelectedItem;
            SetFilter("role", "Role: " + label, label == "All" ? null : label == "Admin Client" ? Roles.AdminClient : label);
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
            if (dgvMain.Selected<Row>() is Row row) MainShellForm.Current?.OpenPanel(new UserPanel(row.User));
        }

        private void btnAdd_Click(object sender, EventArgs e) => MainShellForm.Current?.OpenPanel(new UserPanel(null));
    }
}
