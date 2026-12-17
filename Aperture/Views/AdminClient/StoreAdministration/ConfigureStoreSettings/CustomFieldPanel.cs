using System;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using Aperture_CRM.Services;
using Aperture_CRM.Themes;
using Aperture_CRM.Views.Shared.Base;
using Aperture_CRM.Views.Shared.Components;
using Aperture_CRM.Models.AdminClient.StoreAdministration;
using Aperture_CRM.Models.Manager.ReportsAndAnalytics;
using Aperture_CRM.Models.Shared.Auth;
using Aperture_CRM.Models.Shared.Common;
using Aperture_CRM.Models.Shared.MessageStaff;
using Aperture_CRM.Models.Shared.ReportsAndAnalytics;
using Aperture_CRM.Models.SuperAdmin.PlatformAdministration;

namespace Aperture_CRM.Views.AdminClient.StoreAdministration.ConfigureStoreSettings
{
    /// <summary>
    /// A custom field (plan 5.12): Label · Type (chips: Text, Number, Date, Choice) · Choices (Choice only, one per line)
    /// · Required (switch). Up to 10 in use. It shows on Add contact under Additional details.
    /// </summary>
    public partial class CustomFieldPanel : SidePanelBase
    {
        private readonly ConfigureStoreSettingsClient _client = new ConfigureStoreSettingsClient();

        private readonly CustomFieldItem _field;

        public CustomFieldPanel() : this(null) { }

        public CustomFieldPanel(CustomFieldItem field)
        {
            InitializeComponent();
            _field = field;
        }

        protected override async Task OnLoadDataAsync()
        {
            SetHeader(_field == null ? "Add custom field" : "Edit custom field", _field == null ? null : _field.Status,
                "An extra detail Add contact asks for, like Camera system.");
            ChipGroup.SelectChip(flpType, _field?.FieldType ?? "Text");
            if (_field != null)
            {
                txtLabel.Text = _field.Label;
                txtChoices.Text = string.Join(Environment.NewLine, (_field.Choices ?? "").Split('|').Where(c => c.Length > 0));
                chkRequired.Checked = _field.IsRequired;
            }
            btnSave.Text = _field == null ? "Add field" : "Save";
            ShowChoices();
            var inUse = await _client.CustomFieldsInUseAsync();
            lblUsage.Text = $"{inUse} of {ConfigureStoreSettingsClient.MaxCustomFields} custom fields in use.";
            if (_field == null && inUse >= ConfigureStoreSettingsClient.MaxCustomFields)
            {
                btnSave.Enabled = false;   // the API refuses an 11th too
                UiTheme.ShowMessage(lblMessage, "The store already has 10 custom fields. Deactivate one first.", isError: true);
            }
        }

        private void chipType_CheckedChanged(object sender, EventArgs e) => ShowChoices();

        private void ShowChoices()
        {
            var choice = ChipGroup.SelectedChip(flpType) == "Choice";
            pnlChoices.Visible = choice;
            int px(float v) => UiTheme.Px(this, v);
            var y = (choice ? pnlChoices.Bottom : flpType.Bottom) + px(14);
            chkRequired.Top = y;
            lblRequiredHelp.Top = chkRequired.Bottom + px(2);
            lblUsage.Top = lblRequiredHelp.Bottom + px(16);
        }

        protected override async Task<bool> SaveAsync()
        {
            var label = txtLabel.Text.Trim();
            try
            {
                await _client.SaveCustomFieldAsync(_field, label, ChipGroup.SelectedChip(flpType), txtChoices.Lines, chkRequired.Checked);
            }
            catch (InputException ex) { return Fail(ex.Message, ex.Field == "label" ? (Control)txtLabel : txtChoices); }
            catch (ApiException ex) when (ex.Message.StartsWith("A custom field named")) { return Fail(ex.Message, txtLabel); }
            catch (ApiException ex) when (ex.Message.StartsWith("Add the choices")) { return Fail(ex.Message, txtChoices); }
            SavedMessage = _field == null ? $"Field added. {label} now shows on Add contact." : "Saved";
            AppEvents.Raise(AppEvents.StoreLists);
            return true;
        }
    }
}
