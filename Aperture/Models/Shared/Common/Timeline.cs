using Aperture_CRM.Models.AdminClient.StoreAdministration;
using Aperture_CRM.Models.Manager.ReportsAndAnalytics;
using Aperture_CRM.Models.Shared.Auth;
using Aperture_CRM.Models.Shared.MessageStaff;
using Aperture_CRM.Models.Shared.ReportsAndAnalytics;
using Aperture_CRM.Models.SuperAdmin.PlatformAdministration;

namespace Aperture_CRM.Models.Shared.Common
{
    /// <summary>The dot before a timeline entry: plain grey, amber (a sale) or red (a complaint).</summary>
    public enum TimelineDot { Plain, Amber, Red }

    /// <summary>One timeline entry: a title, a gray detail line, and on the right the date with a status pill.</summary>
    public sealed class TimelineEntry
    {
        public TimelineEntry(string title, string detail, string when, string status = null,
            TimelineDot dot = TimelineDot.Plain, string statusKind = null, object value = null)
        {
            Title = title; Detail = detail; When = when; Status = status; Dot = dot; StatusKind = statusKind; Value = value;
        }

        public string Title { get; }
        public string Detail { get; }
        public string When { get; }
        public string Status { get; }
        /// <summary>The record the status belongs to ("complaint"), when its word means something else elsewhere.</summary>
        public string StatusKind { get; }
        public TimelineDot Dot { get; }
        public object Value { get; }
        /// <summary>Small buttons under the detail line (the item panel's waitlist): clicking one runs the timeline's act.</summary>
        public string[] Actions { get; set; }
    }
}
