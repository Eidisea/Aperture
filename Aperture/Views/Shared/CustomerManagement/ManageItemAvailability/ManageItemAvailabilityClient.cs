using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Aperture_CRM.Services;
using Aperture_CRM.Models.AdminClient.StoreAdministration;
using Aperture_CRM.Models.Manager.ReportsAndAnalytics;
using Aperture_CRM.Models.Shared.Auth;
using Aperture_CRM.Models.Shared.Common;
using Aperture_CRM.Models.Shared.CustomerManagement;
using Aperture_CRM.Models.Shared.FollowUps;
using Aperture_CRM.Models.Shared.Home;
using Aperture_CRM.Models.Shared.MessageStaff;
using Aperture_CRM.Models.Shared.ReportsAndAnalytics;
using Aperture_CRM.Models.Shared.Sync;
using Aperture_CRM.Models.SuperAdmin.PlatformAdministration;
using Aperture_CRM.Views.Shared.CustomerManagement.LogCustomerInteraction;

namespace Aperture_CRM.Views.Shared.CustomerManagement.ManageItemAvailability
{
    /// <summary>
    /// UC Manage item availability: the Stock list, the item panel (its waitlist and stock history), Add item and
    /// Count stock (ManageItemAvailabilityView, ItemPanel, AddItemPanel, CountStockDialog). No prices, suppliers or
    /// reorder levels (CRM, not ERP).
    /// </summary>
    public sealed class ManageItemAvailabilityClient
    {
        public ManageItemAvailabilityClient() { }

        /// <summary>Add item is Manager only; Staff count stock.</summary>
        public bool CanAddItem => Session.IsInRole(Roles.Manager);

        // ---------------- the list ----------------
        public static readonly string[] StatusLabels = { "All", "In stock", "Low stock", "Out of stock" };

        /// <summary>The Status filter's value for the API ("In Stock"); null for All.</summary>
        public string StatusValue(string label) =>
            label == "In stock" ? "In Stock" : label == "Low stock" ? "Low Stock" : label == "Out of stock" ? "Out of Stock" : null;

        /// <summary>One page of items at this branch (services have no stock and are not listed).</summary>
        public async Task<(List<ItemListRow> Rows, int Total)> PageAsync(string query, int page, int size, CancellationToken ct, object status)
        {
            var result = await Lookups.PageAsync<AvailabilityView>("tenant/availability", query, page, size, ct, ("availability", status));
            return (result.Items.Select(a => new ItemListRow
            {
                ProductId = a.ProductId, ProductName = a.ProductName, CategoryName = a.CategoryName, QuantityOnHand = a.QuantityOnHand,
                Status = Lookups.StatusLabel(a.Availability), Waiting = a.WaitingCustomers == 0 ? "—" : a.WaitingCustomers.ToString(), Item = a,
                UnitPrice = a.UnitPrice > 0 ? Formats.Peso(a.UnitPrice, full: true) : "—", WaitAction = "+ Waitlist", RestockAction = RestockText(a.RestockStatus, a.ExpectedOn)
            }).ToList(), result.Total);
        }

        /// <summary>"Request stock", or "On order" with its expected date ("On order · ETA Dec 20").</summary>
        public static string RestockText(string status, System.DateTime? expectedOn) =>
            status != "On order" ? "Request stock"
            : expectedOn is System.DateTime eta ? "On order · ETA " + eta.ToString("MMM d", System.Globalization.CultureInfo.InvariantCulture) : "On order";

        public static bool IsOnOrder(string restockAction) => restockAction != null && restockAction.StartsWith("On order", System.StringComparison.Ordinal);

        /// <summary>POST /tenant/items/{id}/restock: opens the On order request (or updates its quantity and date).</summary>
        public Task<RestockView> RequestRestockAsync(int productId, int? quantity = null, System.DateTime? expectedOn = null) =>
            ApiClient.PostAsync<RestockView>($"tenant/items/{productId}/restock", new { quantity, expectedOn = expectedOn?.ToString("yyyy-MM-dd") });

        public Task<RestockView> CancelRestockAsync(int productId) =>
            ApiClient.PostAsync<RestockView>($"tenant/items/{productId}/restock/cancel", new { });

        /// <summary>POST /tenant/items/{id}/waitlist/notify: everyone Waiting becomes Contacted. Returns how many.</summary>
        public async Task<int> NotifyWaitingAsync(int productId) =>
            (await ApiClient.PostAsync<NotifyWaitingResult>($"tenant/items/{productId}/waitlist/notify", new { })).Notified;

        // ---------------- the item panel ----------------
        /// <summary>The item, everyone on its waitlist, and the latest stock moves (counts, sales and voids), in one go.</summary>
        public async Task<(ItemDetail Item, List<WaitingCustomer> Waitlist, Paged<StockMove> History)> ItemAsync(int productId, int historySize)
        {
            var detail = ApiClient.GetAsync<ItemDetail>($"tenant/items/{productId}");
            var waitlist = ApiClient.GetAsync<Paged<WaitingCustomer>>($"tenant/items/{productId}/waitlist?status=All&page=1&size=100");
            var history = ApiClient.GetAsync<Paged<StockMove>>($"tenant/items/{productId}/history?page=1&size={historySize}");
            await Task.WhenAll(detail, waitlist, history);
            return (detail.Result, waitlist.Result.Items, history.Result);
        }

        /// <summary>Waiting and Contacted entries are still open; Sold and Not interested are closed.</summary>
        public static bool IsOpen(WaitingCustomer w) => w.WaitlistStatus == "Waiting" || w.WaitlistStatus == "Contacted";

        /// <summary>The waitlist steps from the item panel: Waiting → Mark contacted → Sold or Not interested.</summary>
        public string[] WaitlistActions(string status) =>
            status == "Waiting" ? new[] { "Mark contacted" } : status == "Contacted" ? new[] { "Sold", "Not interested" } : null;

        /// <summary>
        /// Mark contacted or Not interested (Sold opens Record sale instead). The status change itself is
        /// LogCustomerInteractionClient's, as from the interaction panel. Returns the new status.
        /// </summary>
        public async Task<string> WaitlistStepAsync(int inquiryId, string action)
        {
            var status = action == "Mark contacted" ? "Contacted" : "Not interested";
            await new LogCustomerInteractionClient().SetWaitlistStatusAsync(inquiryId, status);
            return status;
        }

        // ---------------- Add item ----------------
        /// <summary>Products first, then services; each in the store's order.</summary>
        public async Task<List<Category>> CategoriesAsync() =>
            (await Lookups.CategoriesAsync()).OrderBy(c => c.Kind == "Service").ThenBy(c => c.SortOrder).ThenBy(c => c.Name).ToList();

        /// <summary>A service has no stock, so it has no starting count.</summary>
        public bool IsService(Category category) => category?.Kind == "Service";

        /// <summary>POST /tenant/items after the client checks (name, category). Returns "Item added. XF 23mm · 3 on hand".</summary>
        public async Task<string> AddItemAsync(string name, Category category, int startingCount)
        {
            name = (name ?? "").Trim();
            if (name.Length == 0) throw new InputException("name", "Enter the item name.");
            if (category == null) throw new InputException("categoryId", "Pick a category.");
            var start = IsService(category) ? (int?)null : startingCount;
            var created = await ApiClient.PostAsync<ItemCreated>("tenant/items", new { name, categoryId = category.CategoryId, startingCount = start });
            return start == null ? $"Item added. {created.ProductName} · service" : $"Item added. {created.ProductName} · {start} on hand";
        }

        // ---------------- Count stock ----------------
        public Task<IList<PickItem>> ItemPicksAsync(string q, CancellationToken ct) => Lookups.ItemPicksAsync(q, ct);
        public PickItem ItemPick(AvailabilityView item) => Lookups.ToPick(item);

        /// <summary>POST /tenant/stock-count (usp_SetStockCount): what is on the shelf now.</summary>
        public async Task<StockCountResult> CountStockAsync(AvailabilityView item, int counted)
        {
            if (item == null) throw new InputException("productId", "Pick the item you counted.");
            return await ApiClient.PostAsync<StockCountResult>("tenant/stock-count", new { productId = item.ProductId, quantityOnHand = counted });
        }

        /// <summary>"N people are waiting for this item. They're in Follow-ups." (null when nobody can be called yet).</summary>
        public static string WaitingMessage(int quantityOnHand, int waiting) =>
            quantityOnHand <= 0 || waiting <= 0 ? null
            : waiting == 1 ? "1 person is waiting for this item. They're in Follow-ups."
            : $"{waiting} people are waiting for this item. They're in Follow-ups.";
    }
}
