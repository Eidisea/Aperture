using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using Aperture_CRM.Controllers;
using Aperture_CRM.Models;
using Aperture_CRM.Services;
using Aperture_CRM.Themes;

namespace Aperture_CRM.Views.Configure_Store_Settings
{
    /// <summary>
    /// Store settings › Email (phase 8, D7; Admin Client, Standard and up): the store's Gmail connection (Connect Gmail opens
    /// Google's sign-in in the browser; Disconnect deletes the connection), the limits (days between offers to one customer,
    /// offers a day) and the email templates. The token never reaches this computer: the API keeps it, encrypted.
    /// </summary>
    public partial class EmailSettingsPanel : UserControl
    {
        private readonly RetentionEmailController _controller = new RetentionEmailController();
        private List<EmailTemplate> _templates = new List<EmailTemplate>();
        private EmailTemplate _editing;
        private CancellationTokenSource _connecting;

        public EmailSettingsPanel()
        {
            InitializeComponent();
            Disposed += (s, e) => _connecting?.Cancel();
        }

        /// <summary>Loads the status, limits and templates (the tab calls it when first shown).</summary>
        public async Task LoadAsync()
        {
            try
            {
                ShowStatus(await _controller.StatusAsync());
                await LoadTemplatesAsync(selectId: null);
            }
            catch (ApiException ex) { UiTheme.ShowMessage(lblGmailMessage, ex.Message, isError: true); }
        }

        private void ShowStatus(EmailStatus s)
        {
            lblGmailStatus.Text = RetentionEmailController.Describe(s);
            var connected = s.Connection == "Connected" || s.Connection == "Expired";
            btnConnect.Text = s.Connection == "Expired" ? "Reconnect Gmail" : "Connect Gmail";
            btnConnect.Enabled = s.SetUp && _controller.IsOnline;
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
            try { ShowStatus(await _controller.ConnectAsync(_connecting.Token)); UiTheme.ShowMessage(lblGmailMessage, "Gmail is connected.", isError: false); }
            catch (ApiException ex) { UiTheme.ShowMessage(lblGmailMessage, ex.Message, isError: true); }
            catch (InvalidOperationException ex) { UiTheme.ShowMessage(lblGmailMessage, ex.Message, isError: true); }
            catch (OperationCanceledException) { }
            finally { if (!IsDisposed) btnConnect.Enabled = _controller.IsOnline; }
        }

        private async void btnDisconnect_Click(object sender, EventArgs e)
        {
            btnDisconnect.Enabled = false;
            try { ShowStatus(await _controller.DisconnectAsync()); UiTheme.ShowMessage(lblGmailMessage, "Gmail is disconnected. No offers can be sent until it is connected again.", isError: false); }
            catch (ApiException ex) { UiTheme.ShowMessage(lblGmailMessage, ex.Message, isError: true); }
            finally { if (!IsDisposed) btnDisconnect.Enabled = true; }
        }

        private async void btnSaveLimits_Click(object sender, EventArgs e)
        {
            btnSaveLimits.Enabled = false;
            try { await _controller.SaveLimitsAsync((int)nudCooldown.Value, (int)nudCap.Value); UiTheme.ShowMessage(lblLimitsMessage, "Limits saved.", isError: false); }
            catch (ApiException ex) { UiTheme.ShowMessage(lblLimitsMessage, ex.Message, isError: true); }
            finally { if (!IsDisposed) btnSaveLimits.Enabled = true; }
        }

        // ---------------- templates ----------------
        private async Task LoadTemplatesAsync(int? selectId)
        {
            _templates = await _controller.TemplatesAsync(includeInactive: true);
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
                var saved = await _controller.SaveTemplateAsync(new EmailTemplate
                {
                    TemplateId = _editing?.TemplateId ?? 0, Name = txtTplName.Text.Trim(), Subject = txtTplSubject.Text.Trim(),
                    Body = txtTplBody.Text.Trim(), SortOrder = _editing?.SortOrder ?? (short)(_templates.Count + 1), IsActive = chkTplActive.Checked
                });
                await LoadTemplatesAsync(saved.TemplateId);
                UiTheme.ShowMessage(lblTplMessage, "Template saved.", isError: false);
            }
            catch (ApiException ex) { UiTheme.ShowMessage(lblTplMessage, ex.Message, isError: true); }
            finally { if (!IsDisposed) btnSaveTemplate.Enabled = true; }
        }
    }
}
