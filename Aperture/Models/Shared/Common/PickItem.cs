using Aperture_CRM.Models.AdminClient.StoreAdministration;
using Aperture_CRM.Models.Manager.ReportsAndAnalytics;
using Aperture_CRM.Models.Shared.Auth;
using Aperture_CRM.Models.Shared.MessageStaff;
using Aperture_CRM.Models.Shared.ReportsAndAnalytics;
using Aperture_CRM.Models.SuperAdmin.PlatformAdministration;

namespace Aperture_CRM.Models.Shared.Common
{
    /// <summary>One option in a searchable picker: main text, a second detail line and an optional pill.</summary>
    public sealed class PickItem
    {
        public PickItem(object value, string text, string detail = null, string pill = null)
        {
            Value = value; Text = text; Detail = Formats.Mobile(detail); Pill = pill;   // a mobile detail reads 0917 555 0142
        }

        public object Value { get; }
        public string Text { get; }
        public string Detail { get; }
        public string Pill { get; }

        /// <summary>The last row of a picker that opens an "add new" dialog instead of picking.</summary>
        internal bool IsAddNew { get; set; }

        /// <summary>Shows the initials avatar before the text (people: "BR  Bea Ramos").</summary>
        public bool ShowInitials { get; set; }

        /// <summary>The chosen item shows its detail inline: "Bea Ramos · 0917 555 0142".</summary>
        public override string ToString() => string.IsNullOrEmpty(Detail) ? Text : $"{Text} · {Detail}";
    }
}
