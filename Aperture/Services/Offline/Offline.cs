using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;
using Aperture_CRM.Themes;
using Aperture_CRM.Models.AdminClient.StoreAdministration;
using Aperture_CRM.Models.Manager.ReportsAndAnalytics;
using Aperture_CRM.Models.Shared.Auth;
using Aperture_CRM.Models.Shared.Common;
using Aperture_CRM.Models.Shared.MessageStaff;
using Aperture_CRM.Models.Shared.ReportsAndAnalytics;
using Aperture_CRM.Models.SuperAdmin.PlatformAdministration;

namespace Aperture_CRM.Services.Offline
{
    /// <summary>
    /// The counter keeps working when the internet drops (Revisions R1).
    /// - Add contact, Log interaction and Record sale save to offline.db with IsSynced = 0 when the API can't be reached.
    /// - Every 30 seconds while offline the app checks GET /ping; the moment the API answers again (that check, or any call),
    ///   the queue uploads by itself through POST /tenant/sync, in the order the records were made, and each row becomes
    ///   IsSynced = 1. The server never makes a second row for the same ClientRowId.
    /// - A record the server refuses (a sale that would oversell, a mobile that now belongs to someone else) goes to Sync issues
    ///   with the reason, where the user fixes and resends it, or discards it. Nothing is ever lost silently.
    /// Everything else needs the connection: "You're offline. This needs a connection."
    /// </summary>
    public static class Offline
    {
        public const string OfflineMessage = "You're offline. This needs a connection.";
        public const string SavedOfflineMessage = "Saved on this computer. It uploads by itself when you're back online.";
        public const string NumberOnUpload = "Number on upload";
        public const string NotSynced = "Not synced";
        public const int RetrySeconds = 30;

        private static SynchronizationContext _ui;
        private static System.Windows.Forms.Timer _timer;
        private static readonly SemaphoreSlim SyncGate = new SemaphoreSlim(1, 1);
        private static DateTime _cacheAt = DateTime.MinValue;
        private static DateTime _refreshAfter = DateTime.MaxValue;   // the first refresh waits for the first screen (PERF-03)
        private static int _refreshing;
        public const int FirstRefreshSeconds = 30;
        private static volatile bool _offline;

        /// <summary>Raised on the UI thread when going offline or online, when the queue changes and after an upload.</summary>
        public static event Action StateChanged;

        /// <summary>"Synced 3 records." after an upload that sent something; cleared when the next state is shown.</summary>
        public static string LastSyncMessage { get; private set; }

        public static bool IsOffline => _offline;
        public static bool IsStarted => _timer != null;

        /// <summary>When this computer's copy was last refreshed (for checks).</summary>
        public static DateTime CacheRefreshedAt => _cacheAt;

        public static int WaitingCount => SafeCount("Waiting");
        public static int IssueCount => SafeCount("Issue");

        /// <summary>Waiting and issue counts together, one statement (PERF-17); safe to call off the UI thread.</summary>
        public static (int Waiting, int Issues) Counts()
        {
            try { return IsStarted ? OfflineStore.Counts() : (0, 0); }
            catch (Exception) { return (0, 0); }
        }

        private static int SafeCount(string status)
        {
            try { return IsStarted ? OfflineStore.Count(status) : 0; }
            catch (Exception) { return 0; }
        }

        /// <summary>Starts with the shell (after sign-in): the 30-second check, the caches, and anything left from last time.</summary>
        public static void Start()
        {
            _ui = SynchronizationContext.Current ?? new System.Windows.Forms.WindowsFormsSynchronizationContext();
            _timer?.Dispose();
            _timer = new System.Windows.Forms.Timer { Interval = RetrySeconds * 1000 };
            _timer.Tick += async (s, e) => await TickAsync();
            _timer.Start();
            // the copy survives a restart: one refreshed in the last 10 minutes is not fetched again (PERF-03)
            try { _cacheAt = OfflineStore.CacheRefreshedAt() ?? DateTime.MinValue; } catch (Exception) { _cacheAt = DateTime.MinValue; }
            // the first refresh waits until the first screen has loaded (ScreenLoaded) or 30 s, so it never competes with Home
            _refreshAfter = DateTime.Now.AddSeconds(FirstRefreshSeconds);
            _ = TickAsync();   // uploads anything left from last time at once
        }

        /// <summary>The first screen finished loading: the offline copy may refresh now.</summary>
        public static void ScreenLoaded()
        {
            if (!IsStarted || _refreshAfter <= DateTime.Now) return;
            _refreshAfter = DateTime.Now;
            _ = TickAsync();
        }

        public static void Stop()
        {
            _timer?.Stop();
            _timer?.Dispose();
            _timer = null;
            _offline = false;
        }

        private static void Raise() => _ui?.Post(_ => StateChanged?.Invoke(), null);

        /// <summary>Called by ApiClient when the server can't be reached.</summary>
        public static void MarkOffline()
        {
            if (_offline || !IsStarted) return;
            _offline = true;
            LastSyncMessage = null;
            Raise();
        }

        /// <summary>Called by ApiClient when any call gets an answer: back online, so upload right away.</summary>
        public static void MarkOnline()
        {
            if (!_offline) return;
            _offline = false;
            Raise();
            _ui?.Post(async _ => await SyncNowAsync(), null);
        }

        private static async Task TickAsync()
        {
            if (!IsStarted) return;
            if (_offline)
            {
                try { await ApiClient.GetAsync<JObject>("ping"); } catch (ApiException) { return; }   // MarkOnline runs in ApiClient
            }
            if (!_offline)
            {
                if (WaitingCount > 0) await SyncNowAsync();
                if (DateTime.Now >= _refreshAfter && DateTime.Now - _cacheAt > TimeSpan.FromMinutes(10)) await RefreshCacheAsync();
            }
        }

        // ---------------- saving: online, or into the queue ----------------
        public static bool IsLocalCustomer(PickItem customer) => customer?.Value is int id && id < 0;

        /// <summary>The ClientRowId of a contact made offline that a picker shows with a negative ID.</summary>
        public static Guid? LocalContactId(PickItem customer)
        {
            if (!IsLocalCustomer(customer)) return null;
            var id = -(int)customer.Value;
            return OfflineStore.Rows(OfflineStore.Contacts, "Waiting", "Issue").FirstOrDefault(r => r.Id == id)?.ClientRowId;
        }

        /// <summary>
        /// Posts the body to the API, or saves it in the queue when offline (or when it's for a contact that hasn't uploaded yet).
        /// Returns null when it was queued; otherwise the API's answer. Any other API error is thrown as usual.
        /// </summary>
        public static async Task<T> PostOrQueueAsync<T>(string path, string kind, JObject body, PickItem customer, JObject summary) where T : class
        {
            var localContact = LocalContactId(customer);
            if (!_offline && localContact == null)
            {
                try { return await ApiClient.PostAsync<T>(path, body); }
                catch (ApiException ex) when (ex.IsUnreachable) { /* the connection dropped: keep it on this computer */ }
            }
            if (localContact != null) body["customerId"] = 0;
            Queue(kind, body, summary, localContact);
            return null;
        }

        public static OfflineRow Queue(string kind, JObject body, JObject summary, Guid? customerClientRowId = null)
        {
            var row = new OfflineRow
            {
                ClientRowId = Guid.NewGuid(), Kind = kind, Payload = body.ToString(Newtonsoft.Json.Formatting.None),
                Summary = summary.ToString(Newtonsoft.Json.Formatting.None), CustomerClientRowId = customerClientRowId, CreatedAt = DateTime.Now
            };
            OfflineStore.Add(row);
            Raise();
            return row;
        }

        /// <summary>Fix: the edited body goes back in the queue under the same ClientRowId, and uploads now if online.</summary>
        public static async Task ResendAsync(OfflineRow row, JObject body, JObject summary)
        {
            OfflineStore.Requeue(row, body.ToString(Newtonsoft.Json.Formatting.None), summary.ToString(Newtonsoft.Json.Formatting.None));
            Raise();
            if (!_offline) await SyncNowAsync();
        }

        public static void Discard(OfflineRow row)
        {
            OfflineStore.Discard(row);
            Raise();
            AppEvents.Raise(AppEvents.Synced);   // one event: each screen reloads once (PERF-20)
        }

        // ---------------- upload ----------------
        /// <summary>Uploads everything waiting, in the order it was made (contacts first). Safe to call any time; one run at a time.</summary>
        public static async Task<int> SyncNowAsync()
        {
            if (!IsStarted || _offline) return 0;
            if (!await SyncGate.WaitAsync(0)) return 0;
            try
            {
                var waiting = OfflineStore.AllRows("Waiting").Take(100).ToList();
                if (waiting.Count == 0) return 0;
                var batch = new JObject
                {
                    ["items"] = new JArray(waiting.Select(r => new JObject
                    {
                        ["clientRowId"] = r.ClientRowId.ToString(),
                        ["kind"] = r.Kind,
                        ["createdAt"] = r.CreatedAt.ToString("yyyy-MM-ddTHH:mm:ss.fff", CultureInfo.InvariantCulture),
                        ["customerClientRowId"] = r.CustomerClientRowId?.ToString(),
                        ["payload"] = JObject.Parse(r.Payload)
                    }))
                };
                JObject answer;
                try { answer = await ApiClient.PostAsync<JObject>("tenant/sync", batch); }
                catch (ApiException ex) when (ex.IsUnreachable) { return 0; }   // still offline: the 30-second check tries again

                var byId = waiting.ToDictionary(r => r.ClientRowId);
                int synced = 0, issues = 0;
                var contactsSynced = false;
                foreach (var res in (JArray)answer["results"])
                {
                    if (!Guid.TryParse((string)res["clientRowId"], out var id) || !byId.TryGetValue(id, out var row)) continue;
                    var status = (string)res["status"];
                    if (status == "Accepted" || status == "Duplicate")
                    {
                        OfflineStore.MarkSynced(row, (int?)res["serverId"], (string)res["receiptNo"], DateTime.Now);
                        synced++;
                        if (row.Kind == "contact")
                        {
                            contactsSynced = true;
                            var p = JObject.Parse(row.Payload);
                            OfflineStore.AddCustomer(new CachedCustomer
                            {
                                CustomerId = (int)res["serverId"], Name = (string)p["customerName"], Mobile = (string)p["contactNumber"],
                                Email = (string)p["emailAddress"], Status = "Contact"
                            });
                        }
                    }
                    else
                    {
                        OfflineStore.MarkIssue(row, (string)res["reason"] ?? "The server refused it.", (string)res["field"]);
                        issues++;
                    }
                }
                // a sale or interaction refused only because its contact wasn't there yet goes again now that the contact is
                if (contactsSynced)
                    foreach (var r in OfflineStore.AllRows("Issue").Where(r => r.ErrorField == "customer")) { OfflineStore.Requeue(r); issues--; }

                LastSyncMessage = synced > 0 ? (synced == 1 ? "Synced 1 record." : $"Synced {synced} records.") : null;
                Raise();
                AppEvents.Raise(AppEvents.Synced);   // one event: each screen reloads once (PERF-20)
                if (contactsSynced && OfflineStore.Count("Waiting") > 0) _ui?.Post(async _ => await SyncNowAsync(), null);
                return synced;
            }
            finally { SyncGate.Release(); }
        }

        // ---------------- caches ----------------
        /// <summary>Keeps this computer's copy of the customers, items and store lists, for working offline.</summary>
        public static async Task RefreshCacheAsync()
        {
            if (_offline || !IsStarted) return;
            if (Interlocked.Exchange(ref _refreshing, 1) == 1) return;   // one refresh at a time (the timer and ScreenLoaded)
            try
            {
                // all at once (PERF-03): the three store lists (the offline forms can't be filled in without them), every
                // active person in one lean call, and the items
                var lists = Task.WhenAll(Lookups.CategoriesAsync(), Lookups.ComplaintTypesAsync(), Lookups.CustomFieldsAsync());
                var people = ApiClient.GetAsync<Paged<CustomerPick>>("tenant/customers/picks");
                var stock = ItemsAsync();
                await Task.WhenAll(lists, people, stock);
                OfflineStore.ReplaceCustomers(people.Result.Items.Select(c => new CachedCustomer
                {
                    CustomerId = c.CustomerId, Name = c.CustomerName, Mobile = c.ContactNumber, Email = c.EmailAddress, Status = c.Status
                }));
                OfflineStore.ReplaceItems(stock.Result);
                _cacheAt = DateTime.Now;
                OfflineStore.SetCacheRefreshedAt(_cacheAt);
            }
            catch (ApiException) { /* try again on the next tick */ }
            finally { Interlocked.Exchange(ref _refreshing, 0); }
        }

        private static async Task<List<CachedItem>> ItemsAsync()
        {
            var items = new List<CachedItem>();
            for (var page = 1; page <= 50; page++)
            {
                var p = await ApiClient.GetAsync<Paged<AvailabilityView>>(Lookups.Url("tenant/availability", null, page, 100, ("includeServices", true)));
                items.AddRange(p.Items.Select(a => new CachedItem
                {
                    ProductId = a.ProductId, Name = a.ProductName, Kind = a.Kind, CategoryId = a.CategoryId, CategoryName = a.CategoryName,
                    OnHand = a.QuantityOnHand, Availability = a.Availability
                }));
                if (items.Count >= p.Total || p.Items.Count == 0) break;
            }
            return items;
        }

        /// <summary>The GET paths whose last answer is kept for offline forms.</summary>
        public static bool IsCachedPath(string path) =>
            path.StartsWith("tenant/categories?") || path.StartsWith("tenant/complaint-types?") || path.StartsWith("tenant/custom-fields?");

        // ---------------- offline pickers and checks ----------------
        private static bool Matches(string text, string q) => string.IsNullOrWhiteSpace(q) || (text ?? "").IndexOf(q.Trim(), StringComparison.OrdinalIgnoreCase) >= 0;
        private static string Digits(string s) => new string((s ?? "").Where(char.IsDigit).ToArray());

        /// <summary>Customers from this computer's copy, plus contacts made offline (shown with a negative ID until they upload).</summary>
        public static IList<PickItem> CustomerPicks(string q)
        {
            var local = OfflineStore.Rows(OfflineStore.Contacts, "Waiting", "Issue").Select(r =>
            {
                var p = JObject.Parse(r.Payload);
                return new PickItem(-(int)r.Id, (string)p["customerName"], (string)p["contactNumber"], NotSynced) { ShowInitials = true };
            });
            var cached = OfflineStore.Customers().Select(c => new PickItem(c.CustomerId, c.Name, c.Mobile ?? c.Email, c.Status) { ShowInitials = true });
            var digits = Digits(q);
            return local.Concat(cached)
                .Where(p => Matches(p.Text, q) || (digits.Length >= 3 && Digits(p.Detail).Contains(digits)))
                .Take(Tokens.PickerSize).ToList();
        }

        /// <summary>Items from this computer's copy, with the stock it had when last online (the server checks again on upload).</summary>
        public static IList<AvailabilityView> ItemPicks(string q, bool includeServices) =>
            OfflineStore.Items().Where(i => (includeServices || i.Kind != "Service") && (Matches(i.Name, q) || Matches(i.CategoryName, q)))
                .Take(Tokens.PickerSize)
                .Select(i => new AvailabilityView
                {
                    ProductId = i.ProductId, ProductName = i.Name, Kind = i.Kind, CategoryId = i.CategoryId, CategoryName = i.CategoryName,
                    QuantityOnHand = i.OnHand, Availability = i.Availability
                }).ToList();

        public static AvailabilityView Item(int productId) =>
            OfflineStore.Items().Where(i => i.ProductId == productId).Select(i => new AvailabilityView
            {
                ProductId = i.ProductId, ProductName = i.Name, Kind = i.Kind, CategoryId = i.CategoryId, CategoryName = i.CategoryName,
                QuantityOnHand = i.OnHand, Availability = i.Availability
            }).FirstOrDefault();

        /// <summary>The duplicate-mobile check against this computer's copy only (the server checks again on upload).</summary>
        public static MobileMatch FindMobile(string digits)
        {
            var last10 = digits.Length >= 10 ? digits.Substring(digits.Length - 10) : digits;
            var hit = OfflineStore.Customers().FirstOrDefault(c => Digits(c.Mobile).EndsWith(last10));
            if (hit != null) return new MobileMatch { CustomerId = hit.CustomerId, CustomerName = hit.Name, ContactNumber = hit.Mobile, IsActive = true, Status = hit.Status };
            var local = OfflineStore.Rows(OfflineStore.Contacts, "Waiting", "Issue").Select(r => JObject.Parse(r.Payload))
                .FirstOrDefault(p => Digits((string)p["contactNumber"]).EndsWith(last10));
            return local == null ? null : new MobileMatch { CustomerId = 0, CustomerName = (string)local["customerName"] + " (saved offline)", ContactNumber = (string)local["contactNumber"] };
        }

        /// <summary>The rows a list shows with a Not synced pill: waiting or with an issue, of this kind.</summary>
        public static List<OfflineRow> Unsynced(string table) => IsStarted ? OfflineStore.Rows(table, "Waiting", "Issue") : new List<OfflineRow>();

        public static JObject SummaryOf(OfflineRow row) => JObject.Parse(row.Summary);

        /// <summary>
        /// The customer a queued record points at, for Sync issues → Fix: its customerId, or for a contact made offline,
        /// that contact's negative picker id.
        /// </summary>
        public static PickItem CustomerOf(OfflineRow row)
        {
            var id = (int?)JObject.Parse(row.Payload)["customerId"] ?? 0;
            if (id <= 0 && row.CustomerClientRowId is Guid local)
                id = -(int)(OfflineStore.Rows(OfflineStore.Contacts).FirstOrDefault(r => r.ClientRowId == local)?.Id ?? 0);
            return new PickItem(id, (string)SummaryOf(row)["customerName"], null) { ShowInitials = true };
        }
    }
}
