using System;
using System.Linq;
using System.Threading.Tasks;
using Aperture_CRM.Core;
using Aperture_CRM.Core.Api;
using Aperture_CRM.Core.Ui;
using Aperture_CRM.Forms.Base;
using Aperture_CRM.Models;

namespace Aperture_CRM.Forms.Panels
{
    /// <summary>
    /// Add item (plan 5.9; Manager only): Name · Category (products and services) · Starting count (default 0, hidden for
    /// a service). Prices and reorder levels are not asked for. Saving calls POST /tenant/items.
    /// </summary>
    public partial class AddItemPanel : SidePanelBase
    {
        public AddItemPanel()
        {
            InitializeComponent();
            AllowRecordAnother = true;
        }

        private Category Picked => cboCategory.SelectedItem as Category;
        private bool IsService => Picked?.Kind == "Service";

        protected override async Task OnLoadDataAsync()
        {
            SetHeader("Add item", null, "Something the store sells. A service has no stock.");
            var categories = (await Lookups.CategoriesAsync()).OrderBy(c => c.Kind == "Service").ThenBy(c => c.SortOrder).ThenBy(c => c.Name);
            cboCategory.BindItems(categories, nameof(Category.ItemCategoryName), nameof(Category.CategoryId), "Pick a category");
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
            var name = txtName.Text.Trim();
            if (name.Length == 0) return Fail("Enter the item name.", txtName);
            if (Picked == null) return Fail("Pick a category.", cboCategory);
            var start = IsService ? (int?)null : (int)nudStart.Value;
            try
            {
                var created = await ApiClient.PostAsync<ItemCreated>("tenant/items", new { name, categoryId = Picked.CategoryId, startingCount = start });
                SavedMessage = IsService ? $"Item added. {created.ProductName} · service" : $"Item added. {created.ProductName} · {start} on hand";
                AppEvents.Raise(AppEvents.Stock);
                return true;
            }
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
