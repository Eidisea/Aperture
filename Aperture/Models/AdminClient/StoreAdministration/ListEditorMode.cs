using Aperture_CRM.Models.Manager.ReportsAndAnalytics;
using Aperture_CRM.Models.Shared.Auth;
using Aperture_CRM.Models.Shared.Common;
using Aperture_CRM.Models.Shared.MessageStaff;
using Aperture_CRM.Models.Shared.ReportsAndAnalytics;
using Aperture_CRM.Models.SuperAdmin.PlatformAdministration;
namespace Aperture_CRM.Models.AdminClient.StoreAdministration
{
    /// <summary>Which store list a Store settings tab edits (ListEditor.Mode, set in ConfigureStoreSettingsView's designer).</summary>
    public enum ListEditorMode { Categories, ComplaintTypes, CustomFields, RetentionActionTypes }
}
