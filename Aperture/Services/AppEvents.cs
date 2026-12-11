using System;

namespace Aperture_CRM.Services
{
    /// <summary>
    /// "Something changed" between screens and panels: a panel that saves a customer tells the Customers list
    /// and Home to reload, without either knowing about the other.
    /// </summary>
    public static class AppEvents
    {
        public const string Customers = "customers";
        public const string Sales = "sales";
        public const string Interactions = "interactions";
        public const string Stock = "stock";   // a count or a new item: Stock, Follow-ups (Ready to call), Home
        public const string Users = "users";
        public const string Tenants = "tenants";   // Super Admin: a plan, dates, suspend or reactivate, or a new store
        public const string Branches = "branches";   // a branch added or edited: the switcher, pickers and the Branches tab
        public const string Retention = "retention";   // a retention action logged or given its outcome (Lab 2)
        public const string StoreLists = "store-lists";   // categories, complaint types, custom fields, thresholds
        public const string FollowUpScope = "follow-up-scope";
        public const string Synced = "synced";   // an offline upload or discard: customers, sales and interactions at once (one event)

        public static event Action<string> Changed;

        public static void Raise(string what) => Changed?.Invoke(what);

        /// <summary>True when the change is about <paramref name="kind"/>; a sync counts as customers, sales and interactions.</summary>
        public static bool Is(string what, string kind) =>
            what == kind || (what == Synced && (kind == Customers || kind == Sales || kind == Interactions));
    }
}
