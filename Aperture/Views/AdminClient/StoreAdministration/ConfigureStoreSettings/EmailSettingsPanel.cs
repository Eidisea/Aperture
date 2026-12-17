using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using Aperture_CRM.Services;
using Aperture_CRM.Themes;
using Aperture_CRM.Models.AdminClient.StoreAdministration;
using Aperture_CRM.Models.Manager.ReportsAndAnalytics;
using Aperture_CRM.Models.Shared.Auth;
using Aperture_CRM.Models.Shared.Common;
using Aperture_CRM.Models.Shared.MessageStaff;
using Aperture_CRM.Models.Shared.ReportsAndAnalytics;
using Aperture_CRM.Models.SuperAdmin.PlatformAdministration;
using Aperture_CRM.Views.Manager.ReportsAndAnalytics.ManageRetentionActions;

namespace Aperture_CRM.Views.AdminClient.StoreAdministration.ConfigureStoreSettings
{
    /// <summary>
    /// Store settings › Email (phase 8, D7; Admin Client, Standard and up): the store's Gmail connection (Connect Gmail opens
    /// Google's sign-in in the browser; Disconnect deletes the connection), the limits (days between offers to one customer,
    /// offers a day) and the email templates. The token never reaches this computer: the API keeps it, encrypted.
    /// </summary>
    public partial class EmailSettingsPanel : UserControl
    {
        private readonly RetentionEmailClient _client = new RetentionEmailClient();
        private List<EmailTemplate> _templates = new List<EmailTemplate>();
        private EmailTemplate _editing;
        private CancellationTokenSource _connecting;
        private readonly Button btnBuildBlocks = new Button { Name = "btnBuildBlocks", Text = "Build with blocks", Tag = "secondary", Visible = false };
        private readonly Label lblPromotedCats = new Label { Name = "lblPromotedCats", Text = "Promoted categories (for merchandising match)", Tag = "field-label", AutoSize = true };
        private readonly CheckedListBox clbPromotedCats = new CheckedListBox { Name = "clbPromotedCats", CheckOnClick = true, BorderStyle = BorderStyle.FixedSingle };
        private List<Category> _categories = new List<Category>();
        private bool? _blocksReady;   // U8: does the API have blocks (B2)? Asked once, on the first template shown

        public EmailSettingsPanel()
        {
            InitializeComponent();
            Disposed += (s, e) => _connecting?.Cancel();
        }

        private bool _sideBySide;

        /// <summary>
        /// U6 (redesign spec, Store settings › Email): Gmail connection and Limits side by side at the top, the templates
        /// under them. Runs once, on the designer's own positions, so it holds at any DPI.
        /// </summary>
        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            if (_sideBySide || DesignMode) return;
            _sideBySide = true;
            int px(float v) => UiTheme.Px(this, v);
            var half = px(400);
            var limits = new Control[] { lblSecLimits, lblCooldown, nudCooldown, lblCap, nudCap, lblLimitsHelp, btnSaveLimits, lblLimitsMessage };
            var gmail = new Control[] { lblSecGmail, lblGmailStatus, btnConnect, btnDisconnect, lblGmailMessage };
            foreach (var c in gmail) if (c.Right > lblSecGmail.Left + half - px(24)) c.Width = Math.Max(px(60), lblSecGmail.Left + half - px(24) - c.Left);
            var dy = lblSecLimits.Top - lblSecGmail.Top;
            var dx = half;
            var capGap = lblCap.Left - lblCooldown.Left;   // the two numbers sit side by side; keep them close
            foreach (var c in limits) { c.Top -= dy; c.Left += dx; }
            lblCap.Left = nudCap.Left = lblCooldown.Left + Math.Min(capGap, px(200));
            lblCooldown.Width = Math.Min(lblCooldown.Width, px(190));
            foreach (var c in new Control[] { lblLimitsHelp, lblLimitsMessage })
                c.Width = Math.Max(px(120), Math.Min(c.Width, px(380) - (c.Left - lblSecLimits.Left)));
            var top = Math.Max(lblGmailMessage.Bottom, lblLimitsMessage.Bottom) + px(20);
            var up = lblSecTemplates.Top - top;
            foreach (Control c in Controls)
                if (!limits.Contains(c) && !gmail.Contains(c) && c.Top >= lblSecTemplates.Top) c.Top -= up;
            // the templates list draws its rows like the app's other lists, not with Windows' blue highlight
            lstTemplates.DrawMode = DrawMode.OwnerDrawFixed;
            lstTemplates.BorderStyle = BorderStyle.FixedSingle;
            lstTemplates.ItemHeight = px(Tokens.HRow - 4);
            lstTemplates.DrawItem += (s, e2) =>
            {
                if (e2.Index < 0) return;
                var selected = (e2.State & DrawItemState.Selected) != 0;
                using (var back = new System.Drawing.SolidBrush(selected ? Tokens.Selected : Tokens.Surface)) e2.Graphics.FillRectangle(back, e2.Bounds);
                var inactive = e2.Index < _templates.Count && !_templates[e2.Index].IsActive;
                TextRenderer.DrawText(e2.Graphics, lstTemplates.Items[e2.Index].ToString(), UiTheme.Font(selected ? Tokens.BodyStrong : Tokens.Body, this),
                    new System.Drawing.Rectangle(e2.Bounds.Left + px(10), e2.Bounds.Top, e2.Bounds.Width - px(14), e2.Bounds.Height),
                    inactive ? Tokens.Muted : Tokens.Text, TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);
            };
            // U8: Build with blocks sits after New template; shown once the API has blocks
            Controls.Add(btnBuildBlocks);
            btnBuildBlocks.SetBounds(btnNewTemplate.Right + px(10), btnNewTemplate.Top, px(150), btnNewTemplate.Height);
            UiTheme.Apply(btnBuildBlocks);
            btnBuildBlocks.Click += (s, e2) => OpenBuilder();

            // Phase E: Promoted categories checklist for Offer & Merchandising Grounds (EmailTemplateCategories)
            Controls.Add(lblPromotedCats);
            Controls.Add(clbPromotedCats);
            lblPromotedCats.Location = new System.Drawing.Point(lstTemplates.Left, lstTemplates.Bottom + px(10));
            clbPromotedCats.SetBounds(lstTemplates.Left, lblPromotedCats.Bottom + px(4), lstTemplates.Width, px(116));
            clbPromotedCats.Font = UiTheme.Font(Tokens.Caption, this);
            UiTheme.Apply(lblPromotedCats);
        }

        /// <summary>U8: the email builder for the template being edited (saved templates only).</summary>
        private async void OpenBuilder()
        {
            if (_editing == null || _editing.TemplateId == 0) { UiTheme.ShowMessage(lblTplMessage, "Save the template first, then build it with blocks.", isError: true); return; }
            using (var form = new EmailBuilderForm(_editing)) form.ShowDialog(FindForm());
            try { await LoadTemplatesAsync(_editing?.TemplateId); } catch (ApiException) { }
        }

        private async Task ProbeBlocksAsync(int templateId)
        {
            if (_blocksReady != null) return;
            _blocksReady = await EmailBuilderClient.ProbeAsync(templateId);
            if (!IsDisposed) btnBuildBlocks.Visible = _blocksReady == true && _client.CanManage;
        }

        /// <summary>Loads the status, limits, categories and templates in parallel.</summary>
        public async Task LoadAsync()
        {
            try
            {
                var statusTask = _client.StatusAsync();
                var catsTask = LoadCategoriesAsync();
                var tplsTask = LoadTemplatesAsync(selectId: null);
                await Task.WhenAll(statusTask, catsTask, tplsTask);
                if (!IsDisposed) ShowStatus(statusTask.Result);
                if (!IsDisposed && _editing != null && _editing.TemplateId > 0)
                    await LoadTemplateCategoriesAsync(_editing.TemplateId);
            }
            catch (ApiException ex) { if (!IsDisposed) UiTheme.ShowMessage(lblGmailMessage, ex.Message, isError: true); }
        }

        private async Task LoadCategoriesAsync()
        {
            try
            {
                _categories = await _client.ActiveCategoriesAsync();
                if (IsDisposed) return;
                clbPromotedCats.Items.Clear();
                foreach (var c in _categories) clbPromotedCats.Items.Add(c.Name);
            }
            catch (ApiException) { }
        }

        private async Task LoadTemplateCategoriesAsync(int templateId)
        {
            try
            {
                var linked = await _client.TemplateCategoriesAsync(templateId);
                if (IsDisposed || _editing?.TemplateId != templateId) return;
                var ids = new HashSet<int>((linked ?? new List<EmailTemplateCategoryLink>()).Select(x => x.CategoryId));
                for (var i = 0; i < _categories.Count && i < clbPromotedCats.Items.Count; i++)
                    clbPromotedCats.SetItemChecked(i, ids.Contains(_categories[i].CategoryId));
            }
            catch (ApiException) { }
        }

        private void ShowStatus(EmailStatus s)
        {
            lblGmailStatus.Text = RetentionEmailClient.Describe(s);
            var connected = s.Connection == "Connected" || s.Connection == "Expired";
            btnConnect.Text = s.Connection == "Expired" ? "Reconnect Gmail" : "Connect Gmail";
            btnConnect.Enabled = s.SetUp && _client.IsOnline;
            btnDisconnect.Visible = connected;
            nudCooldown.Value = Math.Max(nudCooldown.Minimum, Math.Min(nudCooldown.Maximum, s.CooldownDays));
            nudCap.Value = Math.Max(nudCap.Minimum, Math.Min(nudCap.Maximum, s.DailyCap));
        }

        // ---------------- Gmail ----------------
        private async void btnConnect_Click(object sender, EventArgs e)
        {
            UiTheme.ShowMessage(lblGmailMessage, "Google's sign-in opened in your browser. Choose the store's Gmail account and allow sending.", isError: false);
            btnConnect.Enabled = false;
            _connecting = new CancellationTokenSource();
            try { ShowStatus(await _client.ConnectAsync(_connecting.Token)); UiTheme.ShowMessage(lblGmailMessage, "Gmail is connected.", isError: false); }
            catch (ApiException ex) { UiTheme.ShowMessage(lblGmailMessage, ex.Message, isError: true); }
            catch (InvalidOperationException ex) { UiTheme.ShowMessage(lblGmailMessage, ex.Message, isError: true); }
            catch (OperationCanceledException) { }
            finally { if (!IsDisposed) btnConnect.Enabled = _client.IsOnline; }
        }

        private async void btnDisconnect_Click(object sender, EventArgs e)
        {
            btnDisconnect.Enabled = false;
            try { ShowStatus(await _client.DisconnectAsync()); UiTheme.ShowMessage(lblGmailMessage, "Gmail is disconnected. No offers can be sent until it is connected again.", isError: false); }
            catch (ApiException ex) { UiTheme.ShowMessage(lblGmailMessage, ex.Message, isError: true); }
            finally { if (!IsDisposed) btnDisconnect.Enabled = true; }
        }

        private async void btnSaveLimits_Click(object sender, EventArgs e)
        {
            btnSaveLimits.Enabled = false;
            try { await _client.SaveLimitsAsync((int)nudCooldown.Value, (int)nudCap.Value); UiTheme.ShowMessage(lblLimitsMessage, "Limits saved.", isError: false); }
            catch (ApiException ex) { UiTheme.ShowMessage(lblLimitsMessage, ex.Message, isError: true); }
            finally { if (!IsDisposed) btnSaveLimits.Enabled = true; }
        }

        // ---------------- templates ----------------
        private async Task LoadTemplatesAsync(int? selectId)
        {
            _templates = await _client.TemplatesAsync(includeInactive: true);
            lstTemplates.BeginUpdate();
            lstTemplates.Items.Clear();
            foreach (var t in _templates) lstTemplates.Items.Add(t.IsActive ? t.Name : t.Name + " (inactive)");
            lstTemplates.EndUpdate();
            var index = selectId == null ? (_templates.Count > 0 ? 0 : -1) : _templates.FindIndex(t => t.TemplateId == selectId);
            if (index >= 0) lstTemplates.SelectedIndex = index; else Edit(null);
        }

        private void lstTemplates_SelectedIndexChanged(object sender, EventArgs e)
        {
            var i = lstTemplates.SelectedIndex;
            if (i >= 0 && i < _templates.Count) Edit(_templates[i]);
        }

        private void Edit(EmailTemplate t)
        {
            _editing = t;
            txtTplName.Text = t?.Name ?? "";
            txtTplSubject.Text = t?.Subject ?? "";
            txtTplBody.Text = (t?.Body ?? "").Replace("\r\n", "\n").Replace("\n", "\r\n");
            chkTplActive.Checked = t?.IsActive ?? true;
            UiTheme.ShowMessage(lblTplMessage, "", isError: false);
            for (var i = 0; i < clbPromotedCats.Items.Count; i++) clbPromotedCats.SetItemChecked(i, false);
            if (t != null && t.TemplateId > 0)
            {
                _ = ProbeBlocksAsync(t.TemplateId);
                _ = LoadTemplateCategoriesAsync(t.TemplateId);
            }
        }

        private void btnNewTemplate_Click(object sender, EventArgs e)
        {
            lstTemplates.ClearSelected();
            Edit(null);
            txtTplName.Focus();
        }

        private async void btnSaveTemplate_Click(object sender, EventArgs e)
        {
            btnSaveTemplate.Enabled = false;
            try
            {
                var saved = await _client.SaveTemplateAsync(new EmailTemplate
                {
                    TemplateId = _editing?.TemplateId ?? 0, Name = txtTplName.Text.Trim(), Subject = txtTplSubject.Text.Trim(),
                    Body = txtTplBody.Text.Trim(), SortOrder = _editing?.SortOrder ?? (short)(_templates.Count + 1), IsActive = chkTplActive.Checked
                });
                var checkedCatIds = new List<int>();
                for (var i = 0; i < _categories.Count && i < clbPromotedCats.Items.Count; i++)
                    if (clbPromotedCats.GetItemChecked(i)) checkedCatIds.Add(_categories[i].CategoryId);
                if (saved != null && saved.TemplateId > 0 && _categories.Count > 0)
                    await _client.SaveTemplateCategoriesAsync(saved.TemplateId, checkedCatIds);
                await LoadTemplatesAsync(saved.TemplateId);
                UiTheme.ShowMessage(lblTplMessage, "Template & promoted categories saved.", isError: false);
            }
            catch (ApiException ex) { UiTheme.ShowMessage(lblTplMessage, ex.Message, isError: true); }
            finally { if (!IsDisposed) btnSaveTemplate.Enabled = true; }
        }
    }
}
