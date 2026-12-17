using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using Aperture_CRM.Models.Manager.ReportsAndAnalytics;
using Aperture_CRM.Services;
using Aperture_CRM.Themes;
using Aperture_CRM.Views.Shared;

namespace Aperture_CRM.Views.Manager.ReportsAndAnalytics.ManageRetentionActions
{
    /// <summary>
    /// Phase E: Tab 3 of ManageRetentionActionsView — Sent Promotions & Holdout Lift.
    /// Shows incremental lift banner (GET /tenant/email/holdouts with explicit 0% holdout empty state),
    /// sent emails list (GET /tenant/email/sends), and opens the 4-Pillar Promotion Grounds Drawer on click.
    /// </summary>
    public sealed class PromotionsLiftView : UserControl
    {
        private readonly RetentionEmailClient _email = new RetentionEmailClient();
        private List<EmailSendView> _sends = new List<EmailSendView>();

        private readonly Panel _pnlLift = new Panel { Name = "pnlHoldoutLift", Tag = "card", BackColor = Tokens.Surface };
        private readonly Label _lblLiftTitle = new Label { Text = "Promotion attribution & holdout lift", Tag = "card-title", AutoSize = true };
        private readonly Label _lblLiftBody = new Label { Name = "lblLiftSummary", AutoSize = false };
        private readonly Button _btnRefresh = new Button { Name = "btnRefreshPromos", Text = "Refresh", Tag = "secondary" };

        private readonly Label _lblSendsTitle = new Label { Text = "Sent promotional emails (click a row for its 4-Pillar Grounds Dossier)", Tag = "field-label", AutoSize = true };
        private readonly DataGridView _dgvSends = new DataGridView { Name = "dgvSentPromotions" };
        private readonly Label _lblEmpty = new Label { Name = "lblPromosEmpty", Tag = "hint", AutoSize = true, Visible = false };

        public PromotionsLiftView()
        {
            BackColor = Tokens.Page;
            _pnlLift.Controls.AddRange(new Control[] { _lblLiftTitle, _lblLiftBody, _btnRefresh });
            Controls.AddRange(new Control[] { _pnlLift, _lblSendsTitle, _lblEmpty, _dgvSends });

            ConfigureGrid();
            _btnRefresh.Click += async (s, e) => await LoadAsync();
            _dgvSends.CellClick += (s, e) =>
            {
                if (e.RowIndex < 0 || e.RowIndex >= _dgvSends.Rows.Count) return;
                if (_dgvSends.Rows[e.RowIndex].Tag is EmailSendView send)
                    MainShellForm.Current?.OpenPanel(new PromotionGroundsDrawer(send.SendId, send.ActionId));
            };
            Resize += (s, e) => LayoutControls();
            UiTheme.Apply(this);
            LayoutControls();
        }

        private void ConfigureGrid()
        {
            _dgvSends.ReadOnly = true;
            _dgvSends.AllowUserToAddRows = false;
            _dgvSends.AllowUserToDeleteRows = false;
            _dgvSends.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            _dgvSends.MultiSelect = false;
            _dgvSends.RowHeadersVisible = false;
            _dgvSends.AutoGenerateColumns = false;
            _dgvSends.BackgroundColor = Tokens.Surface;
            _dgvSends.BorderStyle = BorderStyle.FixedSingle;
            _dgvSends.RowTemplate.Height = 34;
            _dgvSends.Columns.Add(new DataGridViewTextBoxColumn { Name = "colSentAt", HeaderText = "Sent", Width = 122 });
            _dgvSends.Columns.Add(new DataGridViewTextBoxColumn { Name = "colTo", HeaderText = "Recipient", Width = 190 });
            _dgvSends.Columns.Add(new DataGridViewTextBoxColumn { Name = "colSubject", HeaderText = "Subject", AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill });
            _dgvSends.Columns.Add(new DataGridViewTextBoxColumn { Name = "colStatus", HeaderText = "Status", Width = 96 });
            _dgvSends.Columns.Add(new DataGridViewTextBoxColumn { Name = "colBy", HeaderText = "Sent by", Width = 120 });
            _dgvSends.Columns.Add(new DataGridViewButtonColumn { Name = "colGrounds", HeaderText = "Evidence", Text = "4-Pillar Grounds", UseColumnTextForButtonValue = true, Width = 126 });
        }

        private void LayoutControls()
        {
            if (ClientSize.Width <= 0) return;
            int px(float v) => UiTheme.Px(this, v);
            var pad = px(14);
            var w = ClientSize.Width - pad * 2;
            _pnlLift.SetBounds(pad, pad, w, px(92));
            _lblLiftTitle.Location = new Point(px(14), px(12));
            _btnRefresh.SetBounds(_pnlLift.Width - px(14) - px(90), px(10), px(90), px(Tokens.HButton));
            _lblLiftBody.SetBounds(px(14), _lblLiftTitle.Bottom + px(6), _pnlLift.Width - px(28), px(46));

            _lblSendsTitle.Location = new Point(pad, _pnlLift.Bottom + px(14));
            _lblEmpty.Location = new Point(pad, _lblSendsTitle.Bottom + px(10));
            var top = _lblSendsTitle.Bottom + px(6);
            _dgvSends.SetBounds(pad, top, w, Math.Max(px(180), ClientSize.Height - top - pad));
        }

        public async Task LoadAsync()
        {
            if (!_email.ShowsEmail || !_email.IsOnline)
            {
                _lblLiftBody.Text = "Promotions & lift requires Standard plan or higher while online.";
                return;
            }
            _btnRefresh.Enabled = false;
            try
            {
                var holdoutsTask = _email.HoldoutsAsync();
                var sendsTask = _email.RecentSendsAsync();
                await Task.WhenAll(holdoutsTask, sendsTask);
                if (IsDisposed) return;

                RenderLift(holdoutsTask.Result);
                _sends = sendsTask.Result ?? new List<EmailSendView>();
                BindSends();
            }
            catch (ApiException ex)
            {
                if (!IsDisposed) _lblLiftBody.Text = ex.Message;
            }
            finally { if (!IsDisposed) _btnRefresh.Enabled = true; }
        }

        private void RenderLift(PromotionHoldoutSummaryView h)
        {
            if (h == null) { _lblLiftBody.Text = "No attribution data available."; return; }
            var en = CultureInfo.InvariantCulture;
            if (h.HoldoutPercent == 0 && h.HoldoutCount == 0)
            {
                var sentRate = h.SentConversionRatePct != null ? $"{h.SentConversionRatePct.Value.ToString("0.0", en)}%" : "—";
                _lblLiftBody.Text = $"Holdout control group is off (0%). Sent conversion ({h.ConversionWindowDays}d window): {h.SentConverted}/{h.SentCount} ({sentRate}). Enable a holdout % in Store settings › Thresholds & automation to measure incremental lift.";
                return;
            }
            var sRate = h.SentConversionRatePct != null ? $"{h.SentConversionRatePct.Value.ToString("0.0", en)}%" : "—";
            var hRate = h.HoldoutConversionRatePct != null ? $"{h.HoldoutConversionRatePct.Value.ToString("0.0", en)}%" : "—";
            var lift = h.IncrementalLiftPts != null ? $"{(h.IncrementalLiftPts.Value >= 0 ? "+" : "")}{h.IncrementalLiftPts.Value.ToString("0.0", en)} pts" : "Waiting for enough sends/holdouts";
            _lblLiftBody.Text = $"Holdout {h.HoldoutPercent}% · Window {h.ConversionWindowDays}d · Sent converted: {h.SentConverted}/{h.SentCount} ({sRate}) · Holdout converted: {h.HoldoutConverted}/{h.HoldoutCount} ({hRate}) · Incremental lift: {lift}";
        }

        private void BindSends()
        {
            _dgvSends.Rows.Clear();
            var en = CultureInfo.InvariantCulture;
            foreach (var s in _sends)
            {
                var status = s.TestMode ? $"{s.Status} (test)" : s.Status;
                var idx = _dgvSends.Rows.Add(s.SentAt.ToString("MMM d HH:mm", en), s.IntendedAddress ?? s.ToAddress, s.Subject, status, s.SentByName ?? "Automation");
                _dgvSends.Rows[idx].Tag = s;
            }
            _lblEmpty.Text = "No promotional emails sent yet.";
            _lblEmpty.Visible = _sends.Count == 0;
            _dgvSends.Visible = _sends.Count > 0;
        }
    }
}
