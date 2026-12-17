using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows.Forms;
using Aperture_CRM.Services.Offline;
using Aperture_CRM.Services;
using Aperture_CRM.Themes;
using Aperture_CRM.Views.Shared.Base;
using Aperture_CRM.Views.Shared.Components;
using Aperture_CRM.Views.Shared.Dialogs;
using Aperture_CRM.Models.AdminClient.StoreAdministration;
using Aperture_CRM.Models.Manager.ReportsAndAnalytics;
using Aperture_CRM.Models.Shared.Auth;
using Aperture_CRM.Models.Shared.Common;
using Aperture_CRM.Models.Shared.MessageStaff;
using Aperture_CRM.Models.Shared.ReportsAndAnalytics;
using Aperture_CRM.Models.Shared.Rules;
using Aperture_CRM.Models.SuperAdmin.PlatformAdministration;

namespace Aperture_CRM.Views.Shared.CustomerManagement.ManageCustomers
{
    /// <summary>
    /// Add contact / Edit (plan 5.4): Full name, Mobile number (11 digits, checked live against the people already
    /// on file), Email, and the store's custom fields (Choice: chips for 5 or fewer options, a dropdown above that).
    /// A number that belongs to someone else shows "This number belongs to Bea Ramos." with Open profile, and saving
    /// is blocked. New records start as Contact.
    /// </summary>
    public partial class ContactPanel : SidePanelBase
    {
        private readonly ManageCustomersClient _client = new ManageCustomersClient();

        private readonly int? _customerId;
        private CustomerDetail _detail;
        private readonly Dictionary<int, Control> _fieldInputs = new Dictionary<int, Control>();
        private readonly Dictionary<int, string> _requiredFields = new Dictionary<int, string>();   // Store settings: Required
        private readonly Timer _mobileTimer = new Timer { Interval = Tokens.SearchDebounceMs };
        private MobileMatch _duplicate;
        private int _mobileCheck;   // the latest check wins

        private readonly OfflineRow _fix;   // Revisions R1: a contact saved offline that the server refused, being fixed

        public ContactPanel() : this((int?)null) { }

        /// <summary>Sync issues → Fix: the contact as it was saved offline; saving sends it again under the same ClientRowId.</summary>
        public ContactPanel(OfflineRow fix) : this((int?)null)
        {
            _fix = fix;
            AllowRecordAnother = false;
        }

        public ContactPanel(int? customerId)
        {
            InitializeComponent();
            _customerId = customerId;
            AllowRecordAnother = customerId == null;
            _mobileTimer.Tick += async (s, e) => { _mobileTimer.Stop(); await CheckMobileAsync(); };
            Disposed += (s, e) => _mobileTimer.Dispose();
        }

        private bool IsEdit => _customerId != null;

        protected override async Task OnLoadDataAsync()
        {
            btnSave.Text = "Save contact";
            if (IsEdit)
            {
                _detail = await _client.CustomerAsync(_customerId.Value);
                SetHeader("Edit contact", _detail.Status, _detail.CustomerName, avatarName: _detail.CustomerName);
                txtName.Text = _detail.CustomerName;
                txtMobile.Text = _detail.ContactNumber ?? "";
                txtEmail.Text = _detail.EmailAddress ?? "";
                chkEmailOptIn.Checked = _detail.EmailOptIn;
                lblConsent.Text = ConsentNote(_detail);
                btnDeactivate.Text = _detail.IsActive ? "Deactivate" : "Reactivate";
                btnDeactivate.Tag = _detail.IsActive ? "danger" : "secondary";
                UiTheme.Apply(btnDeactivate);
                btnDeactivate.Visible = !Session.IsInRole("Staff");   // the API refuses Staff (403)
            }
            else
            {
                SetHeader("Add contact", null, "New records start as Contact and become Customer on their first sale.");
                btnDeactivate.Visible = false;
            }
            Newtonsoft.Json.Linq.JObject fix = null;
            if (_fix != null)   // Sync issues → Fix: what was saved offline
            {
                fix = Newtonsoft.Json.Linq.JObject.Parse(_fix.Payload);
                txtName.Text = (string)fix["customerName"] ?? "";
                txtMobile.Text = (string)fix["contactNumber"] ?? "";
                txtEmail.Text = (string)fix["emailAddress"] ?? "";
                chkEmailOptIn.Checked = (bool?)fix["emailOptIn"] ?? false;
            }
            txtEmail.TextChanged += (s, e) => SyncConsentBox();
            SyncConsentBox();
            await BuildCustomFieldsAsync(fix?["fieldValues"] as Newtonsoft.Json.Linq.JObject);
            SetHeader(IsEdit ? "Edit contact" : _fix != null ? "Fix contact" : "Add contact", IsEdit ? _detail.Status : _fix != null ? Offline.NotSynced : null,
                IsEdit ? _detail.CustomerName : _fix != null ? _fix.LastError : "New records start as Contact and become Customer on their first sale.",
                avatarName: IsEdit ? _detail.CustomerName : null);
            if (_fix != null) btnSave.Text = "Send again";
            Relayout();
            txtName.Focus();
        }

        // ---------------- custom fields from Store settings ----------------
        private async Task BuildCustomFieldsAsync(Newtonsoft.Json.Linq.JObject fixValues = null)
        {
            var fields = (await _client.CustomFieldsAsync(includeInactive: IsEdit)).OrderBy(f => f.SortOrder).ThenBy(f => f.Label).ToList();
            var values = _detail?.FieldValues.ToDictionary(v => v.FieldId, v => v.Value)
                ?? fixValues?.Properties().Where(x => int.TryParse(x.Name, out _)).ToDictionary(x => int.Parse(x.Name), x => (string)x.Value)
                ?? new Dictionary<int, string>();
            // inactive fields only show on a record that already has a value for them
            fields = fields.Where(f => f.IsActive || (values.TryGetValue(f.FieldId, out var v) && !string.IsNullOrEmpty(v))).ToList();
            int px(float v) => UiTheme.Px(this, v);
            var y = 0;
            pnlCustomFields.SuspendLayout();
            foreach (var f in fields)
            {
                values.TryGetValue(f.FieldId, out var value);
                var label = new Label { Text = f.Label, Tag = "field", AutoSize = true, Location = new Point(0, y) };
                pnlCustomFields.Controls.Add(label);
                y += px(26);
                Control input;
                var choices = (f.Choices ?? "").Split('|').Select(c => c.Trim()).Where(c => c.Length > 0).ToList();
                if (f.FieldType == "Choice" && choices.Count <= 5)
                {
                    var chips = new FlowLayoutPanel { Tag = "chips", Location = new Point(0, y), Width = pnlCustomFields.Width, Height = px(36), Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right };
                    pnlCustomFields.Controls.Add(chips);
                    ChipGroup.SetChips(chips, choices, value ?? "");
                    if (string.IsNullOrEmpty(value)) foreach (var rb in chips.Controls.OfType<RadioButton>()) rb.Checked = false;
                    input = chips;
                    y += px(40);
                }
                else if (f.FieldType == "Choice")
                {
                    var combo = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Location = new Point(px(8), y), Width = pnlCustomFields.Width - px(16), Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right };
                    pnlCustomFields.Controls.Add(combo);
                    combo.Items.Add("");
                    foreach (var c in choices) combo.Items.Add(c);
                    combo.SelectedItem = value ?? "";
                    input = combo;
                    y += px(42);
                }
                else if (f.FieldType == "Date")
                {
                    var date = new DateTimePicker { Format = DateTimePickerFormat.Custom, CustomFormat = "MMM d, yyyy", ShowCheckBox = true,
                        Location = new Point(px(8), y), Width = px(200) };
                    pnlCustomFields.Controls.Add(date);
                    if (DateTime.TryParse(value, out var d)) { date.Value = d; date.Checked = true; } else date.Checked = false;
                    input = date;
                    y += px(42);
                }
                else
                {
                    var box = new TextBox { Location = new Point(px(8), y + px(4)), Width = pnlCustomFields.Width - px(16), Text = value ?? "",
                        AccessibleDescription = f.FieldType == "Number" ? "A number" : "Optional", Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right };
                    pnlCustomFields.Controls.Add(box);
                    input = box;
                    y += px(42);
                }
                input.Name = "fld" + f.FieldId;
                _fieldInputs[f.FieldId] = input;
                if (f.IsRequired && f.IsActive)
                {
                    _requiredFields[f.FieldId] = f.Label;
                    pnlCustomFields.Controls.Add(new Label { Name = "err" + f.FieldId, Tag = "field-error", AutoSize = true, Location = new Point(0, y - px(4)) });
                    y += px(16);
                }
            }
            pnlCustomFields.Height = Math.Max(1, y);
            pnlCustomFields.ResumeLayout(true);
            lblSecMore.Visible = pnlCustomFields.Visible = fields.Count > 0;
            UiTheme.Apply(pnlCustomFields);
        }

        private Dictionary<int, string> FieldValues()
        {
            var values = new Dictionary<int, string>();
            foreach (var pair in _fieldInputs)
            {
                switch (pair.Value)
                {
                    case FlowLayoutPanel chips: values[pair.Key] = ChipGroup.SelectedChip(chips); break;
                    case ComboBox combo: values[pair.Key] = combo.SelectedItem as string; break;
                    case DateTimePicker date: values[pair.Key] = date.Checked ? date.Value.ToString("yyyy-MM-dd") : null; break;
                    default: values[pair.Key] = pair.Value.Text.Trim(); break;
                }
                if (string.IsNullOrEmpty(values[pair.Key])) values[pair.Key] = null;
            }
            return values;
        }

        // ---------------- live duplicate-mobile check ----------------
        private void txtMobile_TextChanged(object sender, EventArgs e)
        {
            _mobileTimer.Stop();
            ShowDuplicate(null);
            if (FieldRules.Digits(txtMobile.Text).Length >= 11) _mobileTimer.Start();
        }

        private async Task CheckMobileAsync()
        {
            if (FieldRules.Digits(txtMobile.Text).Length < 11) return;
            var ticket = ++_mobileCheck;
            MobileMatch match;
            try { match = await _client.FindMobileAsync(txtMobile.Text); }   // offline: this computer's copy only
            catch (ApiException) { return; }   // the save checks again on the server
            if (ticket != _mobileCheck || IsDisposed) return;
            ShowDuplicate(match != null && match.CustomerId != _customerId ? match : null);
        }

        private void ShowDuplicate(MobileMatch match)
        {
            _duplicate = match;
            pnlDuplicate.Visible = match != null;
            if (match != null)
            {
                lblDuplicate.Text = $"This number belongs to {match.CustomerName}.";
                UiTheme.SetFieldError(txtMobile, null);
            }
            Relayout();
        }

        private void lnkOpenProfile_Click(object sender, EventArgs e)
        {
            if (_duplicate != null && _duplicate.CustomerId > 0) SwitchTo(new CustomerPanel(_duplicate.CustomerId));
        }

        // ---------------- save ----------------
        protected override async Task<bool> SaveAsync()
        {
            var name = txtName.Text.Trim();
            var mobile = txtMobile.Text.Trim();
            var email = txtEmail.Text.Trim();
            var errors = _client.ContactErrors(name, mobile, email, FieldValues(), _requiredFields);
            foreach (var (field, message) in errors)
                UiTheme.SetFieldError(field == "customerName" ? txtName : field == "contactNumber" ? txtMobile : field == "emailAddress" ? txtEmail
                    : _fieldInputs[int.Parse(field)], message);
            var bad = errors.Count > 0;
            if (_duplicate != null) { Relayout(); txtMobile.Focus(); return false; }   // saving is blocked (plan 5.4)
            Relayout();
            if (bad) { FirstError()?.Focus(); return false; }

            var body = new CustomerSave
            {
                CustomerName = name, ContactNumber = mobile, EmailAddress = email.Length == 0 ? null : email,
                FieldValues = FieldValues(),
                EmailOptIn = email.Length == 0 ? false : chkEmailOptIn.Checked   // FLD-02: never pre-ticked
            };
            try
            {
                // Revisions R1: offline, a new contact is kept on this computer and uploads by itself later
                SavedMessage = await _client.SaveContactAsync(_customerId, _fix, body);
            }
            catch (ApiException ex) when (ex.Field == "contactNumber" && ex.IsConflict)
            {
                await CheckMobileAsync();   // shows who has it, with Open profile
                return false;
            }
            catch (ApiException ex) when (ex.Field != null)
            {
                var field = ex.Field == "customerName" ? txtName : ex.Field == "emailAddress" ? txtEmail : ex.Field == "contactNumber" ? txtMobile : null;
                if (field == null) throw;
                UiTheme.SetFieldError(field, ex.Message);
                Relayout();
                field.Focus();
                return false;
            }
            AppEvents.Raise(AppEvents.Customers);
            if (IsEdit) BeginInvoke(new Action(() => SwitchTo(new CustomerPanel(_customerId.Value))));
            return true;
        }

        protected override void ResetForAnother()
        {
            txtName.Clear();
            txtMobile.Clear();
            txtEmail.Clear();
            chkEmailOptIn.Checked = false;
            ShowDuplicate(null);
            foreach (var input in _fieldInputs.Values)
            {
                switch (input)
                {
                    case FlowLayoutPanel chips: foreach (var rb in chips.Controls.OfType<RadioButton>()) rb.Checked = false; break;
                    case ComboBox combo: combo.SelectedIndex = 0; break;
                    case DateTimePicker date: date.Checked = false; break;
                    default: input.Text = ""; break;
                }
            }
        }

        private async void btnDeactivate_Click(object sender, EventArgs e)
        {
            if (_detail == null) return;
            var deactivate = _detail.IsActive;
            if (deactivate)
            {
                using (var confirm = new ConfirmDialog($"Deactivate {_detail.CustomerName}?",
                    "They'll be hidden from lists and pickers. Their history and lifetime value stay.", "Deactivate"))
                    if (confirm.ShowDialog(FindForm()) != DialogResult.OK) return;
            }
            try { await _client.SetActiveAsync(_detail.CustomerId, active: !deactivate); }
            catch (ApiException ex) { Fail(ex.Message); return; }
            AppEvents.Raise(AppEvents.Customers);
            SwitchTo(new CustomerPanel(_detail.CustomerId));
        }

        // ---------------- layout ----------------
        /// <summary>Fields stack: an error line or the duplicate note under the mobile number pushes the rest down.</summary>
        private void Relayout()
        {
            int px(float v) => UiTheme.Px(this, v);
            var y = txtMobile.Bottom + px(6);
            if (!string.IsNullOrEmpty(errMobile.Text)) { errMobile.Top = y; y = errMobile.Bottom + px(6); }
            if (pnlDuplicate.Visible) { pnlDuplicate.Top = y; y = pnlDuplicate.Bottom + px(10); }
            lblEmail.Top = y + px(8);
            txtEmail.Top = lblEmail.Bottom + px(10);
            errEmail.Top = txtEmail.Bottom + px(6);
            y = (string.IsNullOrEmpty(errEmail.Text) ? txtEmail.Bottom : errEmail.Bottom) + px(10);
            chkEmailOptIn.Top = y;
            y = chkEmailOptIn.Bottom;
            lblConsent.Visible = lblConsent.Text.Length > 0;
            if (lblConsent.Visible) { lblConsent.Top = y + px(2); y = lblConsent.Bottom; }
            y += px(24);
            lblSecMore.Top = y;
            pnlCustomFields.Top = lblSecMore.Bottom + px(10);
            pnlBody.Invalidate();
        }

        /// <summary>FLD-02: the box can be ticked only when an email is filled in; clearing the email unticks it.</summary>
        private void SyncConsentBox()
        {
            var hasEmail = txtEmail.Text.Trim().Length > 0;
            chkEmailOptIn.Enabled = hasEmail;
            if (!hasEmail) chkEmailOptIn.Checked = false;
        }

        /// <summary>"Agreed 7 Dec 2026 at the counter, by Paolo Lim" or "Unsubscribed 9 Dec 2026"; empty when never asked.</summary>
        private static string ConsentNote(CustomerDetail d)
        {
            if (d.EmailOptIn && d.EmailOptInAt != null)
                return $"Agreed {d.EmailOptInAt:d MMM yyyy} {(d.EmailOptInSource == "Counter" ? "when added" : "on edit")}" +
                       (string.IsNullOrEmpty(d.EmailOptInBy) ? "" : $", by {d.EmailOptInBy}");
            return d.EmailOptOutAt != null ? $"Unsubscribed {d.EmailOptOutAt:d MMM yyyy}" : "";
        }

        private Control FirstError() =>
            new Control[] { txtName, txtMobile, txtEmail }.FirstOrDefault(UiTheme.HasFieldError);

    }
}
