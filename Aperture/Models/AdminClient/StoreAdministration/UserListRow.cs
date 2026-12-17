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
namespace Aperture_CRM.Models.AdminClient.StoreAdministration
{
    /// <summary>One user in the Users list: Name, Username, Role, Last sign-in, Status. User opens the user panel.</summary>
    public sealed class UserListRow
    {
        public string FullName { get; set; }
        public string Username { get; set; }
        public string Role { get; set; }
        public string Branch { get; set; }
        public string LastSignIn { get; set; }
        public string Status { get; set; }
        public UserView User { get; set; }
    }
}
