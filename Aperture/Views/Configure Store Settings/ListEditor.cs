using System;
using System.ComponentModel;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using Aperture_CRM.Models;
using Aperture_CRM.Services;
using Aperture_CRM.Themes;
using Aperture_CRM.Views.Shared;
using Aperture_CRM.Views.Shared.Base;

namespace Aperture_CRM.Views.Configure_Store_Settings
{
    public enum ListEditorMode { Categories, ComplaintTypes, CustomFields, RetentionActionTypes }

    /// <summary>
    /// One Store settings tab (plan 5.12; UI Guide P5): a small list with Add, Rename and Deactivate. Nothing is deleted:
    /// deactivated values stay on old records. Categories and complaint types use the short dialog; a custom field
    /// (label, type, choices, required) opens the custom field panel. Up to 10 custom fields.
    /// </summary>
    public partial class ListEditor : ViewBase
    {
        public ListEditor()
        {
            InitializeComponent();
            AppEvents.Changed += OnChanged;
            Disposed += (s, e) => AppEvents.Changed -= OnChanged;
        }

        [DefaultValue(ListEditorMode.Categories)]
        public ListEditorMode Mode { get; set; } = ListEditorMode.Categories;

        protected override string CountNoun =>
            Mode == ListEditorMode.Categories ? "categories" : Mode == ListEditorMode.ComplaintTypes ? "complaint types"
            : Mode == ListEditorMode.RetentionActionTypes ? "retention actions" : "custom fields";

        private string Path =>
            Mode == ListEditorMode.Categories ? "tenant/categories" : Mode == ListEditorMode.ComplaintTypes ? "tenant/complaint-types"
            : Mode == ListEditorMode.RetentionActionTypes ? "tenant/retention/action-types" : "tenant/custom-fields";

        protected override Task OnFirstShownAsync()
        {
            switch (Mode)
            {
                case ListEditorMode.Categories:
                    btnAdd.Text = "Add category";
                    UiTheme.SetPlaceholder(txtSearch, "Search categories");
                    break;
                case ListEditorMode.RetentionActionTypes:
                    btnAdd.Text = "Add action";
                    UiTheme.SetPlaceholder(txtSearch, "Search retention actions");
                    lblHint.Text = "What the store can offer a customer it may be losing.";
                    break;
                case ListEditorMode.ComplaintTypes:
                    btnAdd.Text = "Add type";
                    UiTheme.SetPlaceholder(txtSearch, "Search complaint types");
                    break;
                default:
                    btnAdd.Text = "Add field";
                    UiTheme.SetPlaceholder(txtSearch, "Search custom fields");
                    lblHint.Text = "Up to 10 custom fields. They show on Add contact under Additional details.";
                    break;
            }
            return RefreshAsync();
        }

        private async void OnChanged(string what)
        {
            if (what == AppEvents.StoreLists && !IsDisposed && Visible) await RefreshAsync();
        }

        protected override async Task<int> LoadPageAsync(string query, int page, int size, CancellationToken ct)
        {
            switch (Mode)
            {
                case ListEditorMode.Categories:
                {
                    var r = await Lookups.PageAsync<Category>(Path, query, page, size, ct, ("includeInactive", true));
                    dgvMain.ShowRows(r.Items, new Col(nameof(Category.Name), "Name", weight: 220),
                        new Col(nameof(Category.Kind), "Kind", weight: 90), new Col(nameof(Category.Status), "Status", weight: 80));
                    UpdateButtons();
                    return r.Total;
                }
                case ListEditorMode.RetentionActionTypes:
                {
                    var ra = await Lookups.PageAsync<RetentionActionType>(Path, query, page, size, ct, ("includeInactive", true));
                    dgvMain.ShowRows(ra.Items, new Col(nameof(RetentionActionType.Name), "Name", weight: 300),
                        new Col(nameof(RetentionActionType.Status), "Status", weight: 80));
                    UpdateButtons();
                    return ra.Total;
                }
                case ListEditorMode.ComplaintTypes:
                {
                    var r = await Lookups.PageAsync<ComplaintTypeItem>(Path, query, page, size, ct, ("includeInactive", true));
                    dgvMain.ShowRows(r.Items, new Col(nameof(ComplaintTypeItem.Name), "Name", weight: 300),
                        new Col(nameof(ComplaintTypeItem.Status), "Status", weight: 80));
                    UpdateButtons();
                    return r.Total;
                }
                default:
                {
                    var r = await Lookups.PageAsync<CustomFieldItem>(Path, query, page, size, ct, ("includeInactive", true));
                    dgvMain.ShowRows(r.Items, new Col(nameof(CustomFieldItem.Label), "Label", weight: 150),
                        new Col(nameof(CustomFieldItem.FieldType), "Type", weight: 70),
                        new Col(nameof(CustomFieldItem.ChoiceList), "Choices", weight: 190),
                        new Col(nameof(CustomFieldItem.Required), "Required", weight: 70),
                        new Col(nameof(CustomFieldItem.Status), "Status", weight: 80));
                    UpdateButtons();
                    return r.Total;
                }
            }
        }

        protected override string EmptyText() => !string.IsNullOrEmpty(Query) ? $"Nothing matches \"{Query}\"."
            : Mode == ListEditorMode.CustomFields ? "No custom fields yet. Add one, like Camera system." : "Nothing here yet. Add the first one.";

        private object Selected => dgvMain.CurrentRow?.DataBoundItem;

        private bool SelectedIsActive =>
            Selected is Category c ? c.IsActive : Selected is ComplaintTypeItem t ? t.IsActive
            : Selected is RetentionActionType r ? r.IsActive : Selected is CustomFieldItem f && f.IsActive;

        private void UpdateButtons()
        {
            btnEdit.Enabled = btnToggle.Enabled = Selected != null;
            btnEdit.Text = Mode == ListEditorMode.CustomFields ? "Edit" : "Rename";
            btnToggle.Text = Selected != null && !SelectedIsActive ? "Reactivate" : "Deactivate";
        }

        private void dgvMain_SelectionChanged(object sender, EventArgs e) => UpdateButtons();

        private async void btnAdd_Click(object sender, EventArgs e) => await OpenAsync(null);

        private async void btnEdit_Click(object sender, EventArgs e) => await OpenAsync(Selected);

        private async void dgvMain_CellDoubleClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex >= 0) await OpenAsync(Selected);
        }

        private async Task OpenAsync(object item)
        {
            if (Mode == ListEditorMode.CustomFields)
            {
                MainShellForm.Current?.OpenPanel(new CustomFieldPanel(item as CustomFieldItem));   // it raises StoreLists on save
                return;
            }
            if (ShowDialog(new ListItemDialog(Mode, item))) await RefreshAsync();
        }

        /// <summary>Deactivate (or reactivate) without a form: the same values with IsActive flipped.</summary>
        private async void btnToggle_Click(object sender, EventArgs e)
        {
            var item = Selected;
            if (item == null) return;
            var active = !SelectedIsActive;
            if (await RunApiAsync(() => ListItemDialog.SaveItemAsync(Mode, item, active)))
            {
                AppEvents.Raise(AppEvents.StoreLists);
                await RefreshAsync();
            }
        }
    }
}
