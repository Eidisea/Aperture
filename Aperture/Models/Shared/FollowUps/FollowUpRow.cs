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
    /// <summary>One row of any Follow-ups group: who, what, a pill, the age, and up to two actions.</summary>
    public sealed class FollowUpRow
    {
        public string Group;
        public int RecordId, CustomerId, ProductId;
        public string WaitlistStatus;
        public string CustomerName { get; set; }
        public string What { get; set; }
        public string Status { get; set; }
        public string Kind { get; set; }
        public string Age { get; set; }
        public bool AgeOld;                 // past 60 days: the age shows in the warning style (U4)
        public string Action1 { get; set; }
        public string Action2 { get; set; }
    }
}
