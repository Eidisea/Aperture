using System.Collections.Generic;
using Aperture_CRM.Models.AdminClient.StoreAdministration;
using Aperture_CRM.Models.Manager.ReportsAndAnalytics;
using Aperture_CRM.Models.Shared.Auth;
using Aperture_CRM.Models.Shared.Common;
using Aperture_CRM.Models.Shared.CustomerManagement;
using Aperture_CRM.Models.Shared.Home;
using Aperture_CRM.Models.Shared.MessageStaff;
using Aperture_CRM.Models.Shared.ReportsAndAnalytics;
using Aperture_CRM.Models.Shared.Sync;
using Aperture_CRM.Models.SuperAdmin.PlatformAdministration;

namespace Aperture_CRM.Models.Shared.FollowUps
{
    /// <summary>The four Follow-ups groups as rows, with the page they came from (totals, overdue count, the store's day limits).</summary>
    public sealed class FollowUpGroups
    {
        public const string Complaints = "complaints", Ready = "ready", Inquiries = "inquiries", Retention = "retention";

        public FollowUpPage Page { get; set; }
        public List<FollowUpRow> ComplaintRows { get; set; }
        public List<FollowUpRow> ReadyRows { get; set; }
        public List<FollowUpRow> InquiryRows { get; set; }
        public List<FollowUpRow> RetentionRows { get; set; }
    }
}
