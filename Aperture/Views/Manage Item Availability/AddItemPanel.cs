using System;
using System.Linq;
using System.Threading.Tasks;
using Aperture_CRM.Controllers;
using Aperture_CRM.Models;
using Aperture_CRM.Services;
using Aperture_CRM.Views.Shared.Base;
using Aperture_CRM.Views.Shared;

namespace Aperture_CRM.Views.Manage_Item_Availability
{
    /// <summary>
    /// Add item (plan 5.9; Manager only): Name · Category (products and services) · Starting count (default 0, hidden for
    /// a service). Prices and reorder levels are not asked for. Saving calls POST /tenant/items.
    /// </summary>
    public partial class AddItemPanel : SidePanelBase
    {
        private readonly ManageItemAvailabilityController _controller = new ManageItemAvailabilityController();

        public AddItemPanel()
        {
            InitializeComponent();
            AllowRecordAnother = true;
        }

        private Category Picked => cboCategory.SelectedItem as Category;
        private bool IsService => _controller.IsService(Picked);

        protected override async Task OnLoadDataAsync()
        {
            SetHeader("Add item", null, "Something the store sells. A service has no stock.");
            cboCategory.BindItems(await _controller.CategoriesAsync(), nameof(Category.ItemCategoryName), nameof(Category.CategoryId), "Pick a category");
            ShowKind();
        }

        private void cboCategory_SelectionChangeCommitted(object sender, EventArgs e) => ShowKind();

        /// <summary>A product asks for its starting count; a service has none, so a note takes its place.</summary>
        private void ShowKind()
        {
            pnlStart.Visible = !IsService;
            pnlServiceNote.Visible = IsService;
        }

        protected override async Task<bool> SaveAsync()
        {
            try
            {
                SavedMessage = await _controller.AddItemAsync(txtName.Text, Picked, (int)nudStart.Value);
                AppEvents.Raise(AppEvents.Stock);
                return true;
            }
            catch (InputException ex) { return Fail(ex.Message, ex.Field == "name" ? (System.Windows.Forms.Control)txtName : cboCategory); }
            catch (ApiException ex) when (ex.Field == "name") { return Fail(ex.Message, txtName); }
            catch (ApiException ex) when (ex.Field == "categoryId") { return Fail(ex.Message, cboCategory); }
            catch (ApiException ex) when (ex.Field == "startingCount") { return Fail(ex.Message, nudStart); }
        }

        protected override void ResetForAnother()
        {
            txtName.Text = "";
            nudStart.Value = 0;   // the category repeats: items are often added a few of a kind at a time
        }
    }
}
