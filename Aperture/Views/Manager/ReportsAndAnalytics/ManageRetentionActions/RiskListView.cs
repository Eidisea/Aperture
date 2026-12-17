using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using Aperture_CRM.Services;
using Aperture_CRM.Views.Shared.Base;
using Aperture_CRM.Views.Shared;

using Aperture_CRM.Views.Shared.Components;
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
    /// Retention → At risk (Lab 2 plan, Phase 12; UI Guide S8): Customer, Segment, Lifetime value, Last sale, Why, and Action
    /// ("Log action", or the customer's Pending action). Sorted by lifetime value. Filter: At risk, Lost or Both. Search.
    /// A row opens the customer panel; Log action opens the Log action panel.
    /// </summary>
    public partial class RiskListView : ViewBase
    {
        private readonly ManageRetentionActionsClient _client = new ManageRetentionActionsClient();
        private readonly RetentionEmailClient _email = new RetentionEmailClient();
        /// <summary>Phase 8: the rows ticked for Email offer (kept across pages), and why each row on this page can't be emailed.</summary>
        private readonly Dictionary<int, RiskRow> _picked = new Dictionary<int, RiskRow>();
        private Dictionary<int, EmailRecipient> _recipients = new Dictionary<int, EmailRecipient>();

        public RiskListView()
        {
            InitializeComponent();
        }

        /// <summary>Listens for changes only at run time (the designer never subscribes), and stops when disposed.</summary>
        protected override void OnLoad(EventArgs e)
        {
            if (IsRuntime)
            {
                AppEvents.Changed -= OnChanged;
                AppEvents.Changed += OnChanged;
                Disposed -= StopListening;
                Disposed += StopListening;
            }
            base.OnLoad(e);
        }

        private void StopListening(object sender, EventArgs e) => AppEvents.Changed -= OnChanged;

        protected override string CountNoun => "customers";

        protected override Task OnFirstShownAsync()
        {
            cboSegment.BindStrings(ManageRetentionActionsClient.Shows, "Both");
            lblHint.Text = "Sorted by lifetime value · click a name to open the customer";
            colPick.Visible = colEmail.Visible = btnEmailOffer.Visible = _email.ShowsEmail;   // Standard and up, Manager or Admin Client
            btnEmailOffer.BringToFront();   // the count label's box reaches under it (visible since the Page and Surface differ, D3)
            if (_email.ShowsEmail) lblHint.Text += " · tick customers to email an offer";
            return RefreshAsync();
        }

        private async void OnChanged(string what)
        {
            if ((AppEvents.Is(what, AppEvents.Retention) || AppEvents.Is(what, AppEvents.Sales) || AppEvents.Is(what, AppEvents.Interactions)) && !IsDisposed) await RefreshWhenShownAsync();
        }

        /// <summary>Filters the list the way the dashboard's Graph 6 click asks for.</summary>
        public void ShowSegment(string segment)
        {
            if (cboSegment.Items.Count == 0) cboSegment.BindStrings(ManageRetentionActionsClient.Shows, "Both");
            ResetFilters();
            cboSegment.SelectedItem = ManageRetentionActionsClient.Shows.Contains(segment) ? segment : "Both";
            cboSegment_SelectionChangeCommitted(cboSegment, EventArgs.Empty);
        }


        protected override IReadOnlyDictionary<string, string> SortKeys { get; } = new Dictionary<string, string>
        {
            ["CustomerName"] = "customerName", ["Segment"] = "segment", ["LifetimeValue"] = "lifetimeValue", ["LastSale"] = "lastSaleAt",
        };

        protected override async Task<int> LoadPageAsync(string query, int page, int size, CancellationToken ct)
        {
            var (rows, total) = await _client.RiskPageAsync(query, page, size, ct, FilterValue("show") as string, Sort);
            dgvMain.ShowRows(rows);   // the row's button (Log action, or Open action when one is Pending) ends the row
            if (_email.ShowsEmail && _email.IsOnline)
            {
                try { _recipients = await _email.RecipientsAsync(rows.Select(r => r.CustomerId), ct); }
                catch (ApiException) { _recipients = new Dictionary<int, EmailRecipient>(); }
                FillEmailCells();
            }
            UpdateEmailButton();
            return total;
        }

        protected override string EmptyText() => !string.IsNullOrEmpty(Query) ? $"No one at risk matches \"{Query}\"."
            : IsFiltered ? "No one in this group right now." : "No one is at risk right now.";

        private void cboSegment_SelectionChangeCommitted(object sender, EventArgs e)
        {
            var show = (string)cboSegment.SelectedItem;
            SetFilter("show", "Show: " + show, show == "Both" ? null : show);
        }

        protected override void OnFilterRemoved(string key)
        {
            if (key == "show") cboSegment.SelectedItem = "Both";
        }

        /// <summary>
        /// The tick and the Email consent of each row on this page (unbound cells: filled after each page loads). A row that
        /// can't be emailed now has its tick dimmed, and the tick's tooltip says why ("No email consent").
        /// </summary>
        private void FillEmailCells()
        {
            dgvMain.ShowCellToolTips = false;   // the tick's reason shows in the app's own HoverTip (11 px), not Windows' tooltip
            foreach (DataGridViewRow gr in dgvMain.Rows)
            {
                if (!(gr.DataBoundItem is RiskListRow row)) continue;
                _recipients.TryGetValue(row.CustomerId, out var r);
                gr.Cells[colPick.Index].Value = _picked.ContainsKey(row.CustomerId);
                gr.Cells[colPick.Index].ToolTipText = r == null ? "" : r.CanEmail ? "Tick to email an offer" : WhyNot(r.Reason);
                gr.Cells[colEmail.Index].Value = r == null ? "" : Consent(r.Reason);
            }
            if (!_pickHooked)
            {
                _pickHooked = true;
                dgvMain.CellPainting += PaintPick;
                dgvMain.CellMouseEnter += (s, e) =>
                {
                    if (e.RowIndex < 0 || e.ColumnIndex != colPick.Index) { HoverTip.Hide(dgvMain); return; }
                    HoverTip.Show(dgvMain, dgvMain.GetCellDisplayRectangle(e.ColumnIndex, e.RowIndex, true), dgvMain.Rows[e.RowIndex].Cells[e.ColumnIndex].ToolTipText);
                };
                dgvMain.CellMouseLeave += (s, e) => HoverTip.Hide(dgvMain);
                dgvMain.MouseLeave += (s, e) => HoverTip.Hide(dgvMain);
                dgvMain.Scroll += (s, e) => HoverTip.Hide(dgvMain);
            }
            dgvMain.Invalidate();
        }

        private bool _pickHooked;

        /// <summary>The consent itself: Opted in, No consent or Unsubscribed (No email and Inactive when there is nothing to consent with).</summary>
        private static string Consent(string reason) =>
            reason == "No consent" || reason == "Unsubscribed" || reason == "No email" || reason == "Inactive" ? reason : "Opted in";

        /// <summary>The dimmed tick's tooltip.</summary>
        private static string WhyNot(string reason) =>
            reason == "No consent" ? "No email consent"
            : reason == "Unsubscribed" ? "Unsubscribed from offers"
            : reason == "No email" ? "No email address"
            : reason == "Has a pending action" ? "Has a pending retention action"
            : reason ?? "Can't be emailed";

        private bool CanPick(int customerId) => _recipients.TryGetValue(customerId, out var r) && r.CanEmail;

        /// <summary>
        /// A tick that can't be used is drawn disabled and at 40% opacity, so it reads as unavailable before the mouse gets
        /// there (the hover tip then says why).
        /// </summary>
        private void PaintPick(object sender, DataGridViewCellPaintingEventArgs e)
        {
            if (e.RowIndex < 0 || e.ColumnIndex != colPick.Index || !(dgvMain.Rows[e.RowIndex].DataBoundItem is RiskListRow row)) return;
            if (!_recipients.ContainsKey(row.CustomerId) || CanPick(row.CustomerId)) return;
            e.PaintBackground(e.CellBounds, (e.State & DataGridViewElementStates.Selected) != 0);
            var size = System.Windows.Forms.CheckBoxRenderer.GetGlyphSize(e.Graphics, System.Windows.Forms.VisualStyles.CheckBoxState.UncheckedDisabled);
            var at = new System.Drawing.Point(e.CellBounds.X + (e.CellBounds.Width - size.Width) / 2, e.CellBounds.Y + (e.CellBounds.Height - size.Height) / 2);
            using (var glyph = new System.Drawing.Bitmap(size.Width, size.Height))
            {
                using (var gg = System.Drawing.Graphics.FromImage(glyph))
                    System.Windows.Forms.CheckBoxRenderer.DrawCheckBox(gg, System.Drawing.Point.Empty, System.Windows.Forms.VisualStyles.CheckBoxState.UncheckedDisabled);
                var fade = new System.Drawing.Imaging.ColorMatrix { Matrix33 = 0.4f };
                using (var attrs = new System.Drawing.Imaging.ImageAttributes())
                {
                    attrs.SetColorMatrix(fade);
                    e.Graphics.DrawImage(glyph, new System.Drawing.Rectangle(at, size), 0, 0, size.Width, size.Height, System.Drawing.GraphicsUnit.Pixel, attrs);
                }
            }
            e.Handled = true;
        }

        private void UpdateEmailButton()
        {
            btnEmailOffer.Text = _picked.Count == 0 ? "Email offer" : $"Email offer ({_picked.Count})";
            btnEmailOffer.Enabled = _picked.Count > 0 && _email.IsOnline;
        }

        private void TogglePick(DataGridViewRow gr, RiskListRow row)
        {
            if (_picked.Remove(row.CustomerId)) { }
            else if (!_recipients.TryGetValue(row.CustomerId, out var r) || !r.CanEmail) { lblHint.Text = r == null ? "Email offers need the connection." : $"{row.CustomerName} can't be emailed: {WhyNot(r.Reason).ToLowerInvariant()}."; return; }
            else if (_picked.Count >= RetentionEmailClient.MaxPerSend) { lblHint.Text = $"Up to {RetentionEmailClient.MaxPerSend} customers at a time."; return; }
            else _picked[row.CustomerId] = row.Risk;
            gr.Cells[colPick.Index].Value = _picked.ContainsKey(row.CustomerId);
            UpdateEmailButton();
        }

        private void btnEmailOffer_Click(object sender, EventArgs e)
        {
            if (_picked.Count == 0) return;
            var panel = new EmailOfferPanel(_picked.Values.ToList());
            panel.Saved += (s, a) => { _picked.Clear(); UpdateEmailButton(); };
            MainShellForm.Current?.OpenPanel(panel);
        }

        private void dgvMain_CellClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0 || !(dgvMain.Rows[e.RowIndex].DataBoundItem is RiskListRow row)) return;
            if (e.ColumnIndex == colPick.Index) { TogglePick(dgvMain.Rows[e.RowIndex], row); return; }
            var shell = MainShellForm.Current;
            if (dgvMain.Columns[e.ColumnIndex].Name == "colLogAction")
            {
                if (row.Risk.PendingActionId is int id) shell?.OpenPanel(new ActionPanel(id));
                else shell?.OpenPanel(new LogActionPanel(row.Risk, null));
                return;
            }
            shell?.OpenPanel(new CustomerPanel(row.CustomerId));
        }
    }
}
