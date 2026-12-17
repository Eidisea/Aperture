using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using Aperture_CRM.Services.Offline;
using Aperture_CRM.Themes;
using Aperture_CRM.Views.Shared.Base;
using Aperture_CRM.Views.Shared.Dialogs;
using Aperture_CRM.Models.AdminClient.StoreAdministration;
using Aperture_CRM.Models.Manager.ReportsAndAnalytics;
using Aperture_CRM.Models.Shared.CustomerManagement;
using Aperture_CRM.Models.Shared.FollowUps;
using Aperture_CRM.Models.Shared.Home;
using Aperture_CRM.Models.Shared.ReportsAndAnalytics;
using Aperture_CRM.Models.Shared.Sync;
using Aperture_CRM.Models.SuperAdmin.PlatformAdministration;
using Aperture_CRM.Views.Shared.CustomerManagement.LogCustomerInteraction;
using Aperture_CRM.Views.Shared.CustomerManagement.ManageCustomers;
using Aperture_CRM.Views.Shared.CustomerManagement.RecordCustomerTransaction;

namespace Aperture_CRM.Views.Shared
{
    /// <summary>
    /// Sync issues (Revisions R1): records saved offline that the server refused when they uploaded, each with the reason
    /// ("Only 1 on hand…", "This number belongs to…"). Nothing is lost: Fix opens the record as it was saved, to edit and send again
    /// under the same ClientRowId; Discard (after a confirm) drops it from the queue but keeps it in offline.db, marked Discarded.
    /// Below: what is still waiting to upload.
    /// </summary>
    public partial class SyncIssuesPanel : SidePanelBase
    {
        private readonly SyncClient _client = new SyncClient();

        public SyncIssuesPanel()
        {
            InitializeComponent();
            _client.StateChanged += OnStateChanged;
            Disposed += (s, e) => _client.StateChanged -= OnStateChanged;
        }

        protected override Task OnLoadDataAsync()
        {
            SetViewOnly();
            SetHeader("Sync issues", null, "Records saved on this computer while offline");
            ShowRows();
            return Task.CompletedTask;
        }

        private void OnStateChanged()
        {
            if (!IsDisposed) ShowRows();
        }

        private void ShowRows()
        {
            var issues = _client.IssueRows();
            var waiting = _client.WaitingRows();
            lblSummary.Text = issues.Count == 0 && waiting.Count == 0
                ? "Everything saved offline is in the cloud."
                : $"{Plural(issues.Count, "record")} the server refused · {waiting.Count} waiting to upload" +
                  (_client.IsOffline ? " · you're offline, so they upload when the connection is back" : "");
            dgvIssues.ShowRows(issues);   // Fix and Discard end each row
            // the record and the server's reason wrap onto more lines instead of ending in "…" (Revisions R4)
            dgvIssues.DefaultCellStyle.WrapMode = DataGridViewTriState.True;
            foreach (DataGridViewRow r in dgvIssues.Rows) r.MinimumHeight = UiTheme.Px(this, Tokens.HRow);
            dgvIssues.AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.AllCells;
            dgvWaiting.ShowRows(waiting);
        }

        private void dgvIssues_CellClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0 || !(dgvIssues.Rows[e.RowIndex].DataBoundItem is SyncIssueRow row)) return;
            var column = dgvIssues.Columns[e.ColumnIndex].Name;
            if (column == "colFix")
            {
                var r = row.Source;
                SwitchTo(r.Kind == "contact" ? new ContactPanel(r) : r.Kind == "sale" ? (SidePanelBase)new RecordSalePanel(r) : new LogInteractionPanel(r));
            }
            else if (column == "colDiscard")
            {
                using (var confirm = new ConfirmDialog("Discard this record?",
                    $"{SyncClient.Describe(row.Source)} won't be uploaded. It stays in this computer's file, marked Discarded.", "Discard"))
                    if (confirm.ShowDialog(FindForm()) != DialogResult.OK) return;
                _client.Discard(row.Source);
            }
        }

        private static string Plural(int n, string word) => $"{n} {word}{(n == 1 ? "" : "s")}";
    }
}
