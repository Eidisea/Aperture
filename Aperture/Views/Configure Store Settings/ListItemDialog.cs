using System.Threading.Tasks;
using Aperture_CRM.Models;
using Aperture_CRM.Services;
using Aperture_CRM.Themes;
using Aperture_CRM.Views.Shared.Base;
using Aperture_CRM.Views.Shared.Components;

namespace Aperture_CRM.Views.Configure_Store_Settings
{
    /// <summary>
    /// Add or rename a category (Name, Kind chips: Product, Service) or a complaint type (Name): one short input, so a
    /// small dialog (plan 5.12). Custom fields use the custom field panel. Errors show under the name.
    /// </summary>
    public partial class ListItemDialog : DialogBase
    {
        private readonly ListEditorMode _mode;
        private readonly object _item;

        public ListItemDialog() : this(ListEditorMode.Categories, null) { }

        public ListItemDialog(ListEditorMode mode, object item)
        {
            InitializeComponent();
            _mode = mode;
            _item = item;
        }

        private bool IsCategory => _mode == ListEditorMode.Categories;

        protected override Task OnLoadDataAsync()
        {
            var noun = IsCategory ? "category" : _mode == ListEditorMode.RetentionActionTypes ? "retention action" : "complaint type";
            lblTitle.Text = Text = (_item == null ? "Add " : "Rename ") + noun;
            lblKind.Visible = flpKind.Visible = lblKindHelp.Visible = IsCategory;
            if (!IsCategory) ClientSize = new System.Drawing.Size(ClientSize.Width, ClientSize.Height - UiTheme.Px(this, 90));
            switch (_item)
            {
                case Category c:
                    txtName.Text = c.Name;
                    ChipGroup.SetChips(flpKind, Options.CategoryKinds, c.Kind);
                    break;
                case ComplaintTypeItem t:
                    txtName.Text = t.Name;
                    break;
                case RetentionActionType r:
                    txtName.Text = r.Name;
                    break;
                default:
                    if (IsCategory) ChipGroup.SetChips(flpKind, Options.CategoryKinds, "Product");
                    break;
            }
            btnSave.Text = _item == null ? "Add " + noun : "Save";
            txtName.Focus();
            txtName.SelectAll();
            return Task.CompletedTask;
        }

        protected override async Task<bool> SaveAsync()
        {
            UiTheme.ClearFieldErrors(pnlFields);
            var name = txtName.Text.Trim();
            if (name.Length == 0) return FieldError("Enter a name.");
            var active = _item is Category c ? c.IsActive : _item is ComplaintTypeItem t ? t.IsActive : !(_item is RetentionActionType r) || r.IsActive;
            try
            {
                await SaveItemAsync(_mode, _item, active, name, IsCategory ? ChipGroup.SelectedChip(flpKind) : null);
            }
            catch (ApiException ex) when (!ex.IsUnreachable) { return FieldError(ex.Message); }   // "A category named … already exists."
            AppEvents.Raise(AppEvents.StoreLists);
            return true;
        }

        private bool FieldError(string message)
        {
            UiTheme.SetFieldError(txtName, message);
            txtName.Focus();
            return false;
        }

        /// <summary>One save path for the dialog, the custom field panel and the list's Deactivate button.</summary>
        public static Task SaveItemAsync(ListEditorMode mode, object item, bool isActive,
            string name = null, string kind = null, string choices = null, bool? required = null)
        {
            switch (mode)
            {
                case ListEditorMode.Categories:
                {
                    var c = item as Category;
                    var body = new { name = name ?? c.Name, kind = kind ?? c?.Kind ?? "Product", sortOrder = c?.SortOrder ?? (short)99, isActive };
                    return c == null ? ApiClient.PostAsync("tenant/categories", body) : ApiClient.PutAsync($"tenant/categories/{c.CategoryId}", body);
                }
                case ListEditorMode.RetentionActionTypes:
                {
                    var r = item as RetentionActionType;
                    var body = new { name = name ?? r.Name, sortOrder = r?.SortOrder ?? (short)99, isActive };
                    return r == null ? ApiClient.PostAsync("tenant/retention/action-types", body) : ApiClient.PutAsync($"tenant/retention/action-types/{r.ActionTypeId}", body);
                }
                case ListEditorMode.ComplaintTypes:
                {
                    var t = item as ComplaintTypeItem;
                    var body = new { name = name ?? t.Name, sortOrder = t?.SortOrder ?? (short)99, isActive };
                    return t == null ? ApiClient.PostAsync("tenant/complaint-types", body) : ApiClient.PutAsync($"tenant/complaint-types/{t.ComplaintTypeId}", body);
                }
                default:
                {
                    var f = item as CustomFieldItem;
                    var type = kind ?? f?.FieldType ?? "Text";
                    var body = new
                    {
                        label = name ?? f.Label, fieldType = type,
                        choices = type == "Choice" ? (choices ?? f?.Choices) : null,
                        sortOrder = f?.SortOrder ?? (short)99, isActive, isRequired = required ?? f?.IsRequired ?? false
                    };
                    return f == null ? ApiClient.PostAsync("tenant/custom-fields", body) : ApiClient.PutAsync($"tenant/custom-fields/{f.FieldId}", body);
                }
            }
        }
    }
}
