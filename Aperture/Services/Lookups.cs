using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Aperture_CRM.Services.Offline;
using Aperture_CRM.Themes;
using Aperture_CRM.Models.AdminClient.StoreAdministration;
using Aperture_CRM.Models.Manager.ReportsAndAnalytics;
using Aperture_CRM.Models.Shared.Auth;
using Aperture_CRM.Models.Shared.Common;
using Aperture_CRM.Models.Shared.MessageStaff;
using Aperture_CRM.Models.Shared.ReportsAndAnalytics;
using Aperture_CRM.Models.SuperAdmin.PlatformAdministration;

namespace Aperture_CRM.Services
{
    /// <summary>
    /// The store's own lists and the picker sources, always read from the API, so a category or custom
    /// field the Admin Client adds in Store Settings appears in every form with no code change (L1-R7).
    /// Every list call uses the list contract: q, page, size -> { items, total }.
    /// </summary>
    public static class Lookups
    {
        /// <summary>Builds "path?q=..&page=..&size=..&key=value" skipping empty values.</summary>
        public static string Url(string path, string q = null, int page = 1, int size = Tokens.PageSizeDefault,
            params (string Key, object Value)[] extra)
        {
            var parts = new List<string> { "page=" + page, "size=" + size };
            if (!string.IsNullOrWhiteSpace(q)) parts.Add("q=" + Uri.EscapeDataString(q.Trim()));
            foreach (var (key, value) in extra)
            {
                if (value == null) continue;
                var text = value is DateTime d ? d.ToString("yyyy-MM-dd") : value is bool b ? (b ? "true" : "false") : value.ToString();
                if (text.Length > 0) parts.Add(key + "=" + Uri.EscapeDataString(text));
            }
            return path + "?" + string.Join("&", parts);
        }

        public static Task<Paged<T>> PageAsync<T>(string path, string q, int page, int size, CancellationToken ct,
            params (string Key, object Value)[] extra) =>
            ApiClient.GetAsync<Paged<T>>(Url(path, q, page, size, extra), ct);

        // ---------------- store lists (small: one page of up to 100) ----------------
        public static async Task<List<Category>> CategoriesAsync(bool includeInactive = false) =>
            (await ApiClient.GetAsync<Paged<Category>>(Url("tenant/categories", null, 1, 100, ("includeInactive", includeInactive)))).Items;

        public static async Task<List<ComplaintTypeItem>> ComplaintTypesAsync(bool includeInactive = false) =>
            (await ApiClient.GetAsync<Paged<ComplaintTypeItem>>(Url("tenant/complaint-types", null, 1, 100, ("includeInactive", includeInactive)))).Items;

        public static async Task<List<CustomFieldItem>> CustomFieldsAsync(bool includeInactive = false) =>
            (await ApiClient.GetAsync<Paged<CustomFieldItem>>(Url("tenant/custom-fields", null, 1, 100, ("includeInactive", includeInactive)))).Items;

        public static Task<CustomerDetail> CustomerAsync(int id) => ApiClient.GetAsync<CustomerDetail>("tenant/customers/" + id);

        public static async Task<AvailabilityView> AvailabilityAsync(int productId)
        {
            var page = await ApiClient.GetAsync<Paged<AvailabilityView>>(Url("tenant/availability", null, 1, 1, ("productId", productId)));
            return page.Items.FirstOrDefault();
        }

        // ---------------- picker sources (size = 8) ----------------

        /// <summary>"Bea Ramos · 0917 555 0142" with Contact or Customer as a pill and the initials avatar.</summary>
        public static PickItem ToPick(CustomerSummary c) =>
            new PickItem(c.CustomerId, c.CustomerName,
                string.IsNullOrEmpty(c.ContactNumber) ? (c.EmailAddress ?? c.CustomerCode) : c.ContactNumber, c.Status ?? c.Segment)
            { ShowInitials = true };

        public static async Task<IList<PickItem>> CustomerPicksAsync(string q, CancellationToken ct)
        {
            // offline (Revisions R1): this computer's copy, plus the contacts made offline
            if (Services.Offline.Offline.IsOffline) return Services.Offline.Offline.CustomerPicks(q);
            try
            {
                var page = await PageAsync<CustomerSummary>("tenant/customers", q, 1, Tokens.PickerSize, ct);
                var picks = page.Items.Select(ToPick).ToList();
                // contacts made offline that haven't uploaded yet still show (online but still waiting)
                return Services.Offline.Offline.IsStarted && Services.Offline.Offline.WaitingCount > 0
                    ? Services.Offline.Offline.CustomerPicks(q).Where(p => (int)p.Value < 0).Concat(picks).Take(Tokens.PickerSize).ToList()
                    : picks;
            }
            catch (ApiException ex) when (ex.IsUnreachable) { return Services.Offline.Offline.CustomerPicks(q); }
        }

        /// <summary>
        /// Payment chips (plan 5.5) and the API's stored values: the chips read "E-wallet", "Bank transfer";
        /// the database keeps "E-Wallet", "Bank Transfer".
        /// </summary>
        public static readonly (string Label, string Value)[] Payments =
            { ("Cash", "Cash"), ("Card", "Card"), ("E-wallet", "E-Wallet"), ("Bank transfer", "Bank Transfer") };

        public static string PaymentLabel(string value) => Payments.FirstOrDefault(p => p.Value == value).Label ?? value;
        public static string PaymentValue(string label) => Payments.FirstOrDefault(p => p.Label == label).Value ?? label;

        /// <summary>Status words as plan section 6 writes them ("In progress", "Waiting for stock"); the API stores capitals.</summary>
        public static string StatusLabel(string status)
        {
            switch (status)
            {
                case "In Progress": return "In progress";
                case "Waiting for Stock": return "Waiting for stock";
                case "In Stock": return "In stock";
                case "Low Stock": return "Low stock";
                case "Out of Stock": return "Out of stock";
                default: return status;
            }
        }

        /// <summary>Sale lines: products ("3 on hand", stock pill) and services ("Service"), from one picker (plan 5.5).</summary>
        public static PickItem ToSalePick(AvailabilityView a) => a.Kind == "Service"
            ? new PickItem(a, a.ProductName, "Service", "Service")
            : new PickItem(a, a.ProductName, $"{a.QuantityOnHand} on hand", StatusLabel(a.Availability));

        public static async Task<IList<PickItem>> SaleItemPicksAsync(string q, CancellationToken ct)
        {
            if (Services.Offline.Offline.IsOffline) return Services.Offline.Offline.ItemPicks(q, includeServices: true).Select(ToSalePick).ToList();
            try
            {
                var page = await PageAsync<AvailabilityView>("tenant/availability", q, 1, Tokens.PickerSize, ct, ("includeServices", true));
                return page.Items.Select(ToSalePick).ToList();
            }
            catch (ApiException ex) when (ex.IsUnreachable) { return Services.Offline.Offline.ItemPicks(q, includeServices: true).Select(ToSalePick).ToList(); }
        }

        /// <summary>"Sony FE 85mm f/1.8 · 0 on hand" with the availability as a pill.</summary>
        public static PickItem ToPick(AvailabilityView a) =>
            new PickItem(a, a.ProductName, $"{a.QuantityOnHand} on hand · {a.CategoryName}", StatusLabel(a.Availability));

        public static async Task<IList<PickItem>> ItemPicksAsync(string q, CancellationToken ct)
        {
            if (Services.Offline.Offline.IsOffline) return Services.Offline.Offline.ItemPicks(q, includeServices: false).Select(ToPick).ToList();
            try
            {
                var page = await PageAsync<AvailabilityView>("tenant/availability", q, 1, Tokens.PickerSize, ct);
                return page.Items.Select(ToPick).ToList();
            }
            catch (ApiException ex) when (ex.IsUnreachable) { return Services.Offline.Offline.ItemPicks(q, includeServices: false).Select(ToPick).ToList(); }
        }
    }
}
