using System.Linq;

namespace Aperture_CRM.Services
{
    public enum Feature
    {
        Home, FollowUps, Customers, Interactions, Transactions, ItemAvailability, Reports, Users, StoreSettings,  // Basic
        BusinessIntelligence, Retention,                                                       // + Standard
        Branches,                                                                              // + Premium
        Platform,                                                                              // Super Admin
        Messages                                                                               // U9: every plan, once the API has B1
    }

    public static class Roles
    {
        public const string Staff = "Staff";
        public const string Manager = "Manager";
        public const string AdminClient = "AdminClient";
        public const string SuperAdmin = "SuperAdmin";
    }

    /// <summary>
    /// What the plan includes (DEVELOPMENT.md §5, §13.7) and who may use it (§4).
    /// The API checks roles again, so a hidden menu is never the only protection.
    /// </summary>
    public static class Features
    {
        private static readonly Feature[] Basic =
        {
            Feature.Home, Feature.FollowUps, Feature.Customers, Feature.Interactions, Feature.Transactions, Feature.ItemAvailability,
            Feature.Reports, Feature.Users, Feature.StoreSettings, Feature.Messages
        };

        private static readonly Feature[] Standard =
            Basic.Concat(new[] { Feature.BusinessIntelligence, Feature.Retention }).ToArray();

        private static readonly Feature[] Premium = Standard.Concat(new[] { Feature.Branches }).ToArray();

        /// <summary>Segments, Retention and the dashboard (Lab 2): Standard and Premium. The API checks the same.</summary>
        public static bool StandardOrUp => Session.PlanCode == "STANDARD" || Session.PlanCode == "PREMIUM";

        /// <summary>Is the feature part of the company's plan?</summary>
        public static bool InPlan(Feature feature)
        {
            if (Session.Role == Roles.SuperAdmin) return feature == Feature.Platform;
            switch (Session.PlanCode)
            {
                case "BASIC": return Basic.Contains(feature);
                case "STANDARD": return Standard.Contains(feature);
                case "PREMIUM": return Premium.Contains(feature);
                default: return false;
            }
        }

        /// <summary>Does the user's role allow the feature (roles table, DEVELOPMENT.md §4)?</summary>
        public static bool RoleAllows(Feature feature)
        {
            switch (feature)
            {
                case Feature.Home:
                    return Session.IsInRole(Roles.Staff, Roles.Manager, Roles.AdminClient);
                case Feature.FollowUps:
                case Feature.Customers:
                case Feature.Interactions:
                case Feature.Transactions:
                case Feature.ItemAvailability:
                    return Session.IsInRole(Roles.Staff, Roles.Manager);
                case Feature.Reports:
                case Feature.BusinessIntelligence:
                    return Session.IsInRole(Roles.Manager, Roles.AdminClient);
                case Feature.Retention:
                    return Session.IsInRole(Roles.Manager);
                case Feature.Users:
                case Feature.StoreSettings:
                case Feature.Branches:
                    return Session.IsInRole(Roles.AdminClient);
                case Feature.Platform:
                    return Session.IsInRole(Roles.SuperAdmin);
                case Feature.Messages:
                    return MessagingReady && Session.IsInRole(Roles.Staff, Roles.Manager, Roles.AdminClient);
                default:
                    return false;
            }
        }

        /// <summary>
        /// U9: true once the API answered the messaging routes (backend step B1) after sign-in. Until then Messages and
        /// message notifications stay hidden, so the client runs as before on an API without them.
        /// </summary>
        public static bool MessagingReady { get; set; }

        /// <summary>Show the menu item only when both the plan and the role allow it.</summary>
        public static bool Has(Feature feature) => InPlan(feature) && RoleAllows(feature);
    }
}
