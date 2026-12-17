using Aperture_CRM.Models.AdminClient.StoreAdministration;
using Aperture_CRM.Models.Manager.ReportsAndAnalytics;
using Aperture_CRM.Models.Shared.Auth;
using Aperture_CRM.Models.Shared.MessageStaff;
using Aperture_CRM.Models.Shared.ReportsAndAnalytics;
using Aperture_CRM.Models.SuperAdmin.PlatformAdministration;

namespace Aperture_CRM.Models.Shared.Common
{
    /// <summary>One number in the Home row: "₱486k", "Sales this month", "▲ 12% vs October".</summary>
    public sealed class BigNum
    {
        public BigNum(string value, string label, string change = null, Trend trend = Trend.Flat)
        {
            Value = value; Label = label; Change = change; Trend = trend;
        }

        public string Value { get; }
        public string Label { get; }
        public string Change { get; }
        public Trend Trend { get; }
    }
}
