using System;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using Aperture_CRM.Controllers;
using Aperture_CRM.Models.Rows;
using Aperture_CRM.Services;
using Aperture_CRM.Views.Shared.Base;
using Aperture_CRM.Views.Shared;

namespace Aperture_CRM.Views.Manage_Users
{
    /// <summary>
    /// The Branches tab (UC-08; Premium, Admin Client): Branch, Address, Users, Status, inactive branches included. Search the
    /// name or address. A row opens the branch panel; Add branch is the screen's button (ManageUsersView). A new branch shows
    /// at once in the top-bar switcher and in every branch picker, so a user can be moved there from the Users tab.
    /// </summary>
    public partial class BranchesListView : ViewBase
    {
        private readonly ManageUsersController _controller = new ManageUsersController();

        public BranchesListView()
        {
            InitializeComponent();
            AppEvents.Changed += OnChanged;
            Disposed += (s, e) => AppEvents.Changed -= OnChanged;
        }

        protected override string CountNoun => "branches";

        protected override Task OnFirstShownAsync()
        {
            colUsers.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            colUsers.HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleRight;
            return RefreshAsync();
        }

        private async void OnChanged(string what)
        {
            // a user moved changes the Users counts; a branch saved changes its row
            if ((AppEvents.Is(what, AppEvents.Branches) || AppEvents.Is(what, AppEvents.Users)) && !IsDisposed) await RefreshWhenShownAsync();
        }

        protected override async Task<int> LoadPageAsync(string query, int page, int size, CancellationToken ct)
        {
            var (rows, total) = await _controller.BranchesAsync(query, page, size, ct);
            dgvMain.ShowRows(rows);
            return total;
        }

        protected override string EmptyText() => !string.IsNullOrEmpty(Query)
            ? $"No branches match \"{Query}\". Check the name or address."
            : "No branches yet.";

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
            if (dgvMain.Selected<BranchListRow>() is BranchListRow row) MainShellForm.Current?.OpenPanel(new BranchPanel(row.Branch));
        }
    }
}
