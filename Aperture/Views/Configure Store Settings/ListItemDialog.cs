using System.Threading.Tasks;
using Aperture_CRM.Controllers;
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
        private readonly ConfigureStoreSettingsController _controller = new ConfigureStoreSettingsController();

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
            try
            {
                await _controller.SaveListItemAsync(_mode, _item, txtName.Text, IsCategory ? ChipGroup.SelectedChip(flpKind) : null);
            }
            catch (InputException ex) { return FieldError(ex.Message); }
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
    }
}
