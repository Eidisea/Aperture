using Aperture_CRM.Models.AdminClient.StoreAdministration;
using Aperture_CRM.Models.Manager.ReportsAndAnalytics;
using Aperture_CRM.Models.Shared.Auth;
using Aperture_CRM.Models.Shared.MessageStaff;
using Aperture_CRM.Models.Shared.ReportsAndAnalytics;
using Aperture_CRM.Models.SuperAdmin.PlatformAdministration;
namespace Aperture_CRM.Models.Shared.Common
{
    /// <summary>A rule one line of a multi-line form breaks (Record sale): the line's index and its field (productId, quantity, amount).</summary>
    public sealed class LineInputException : InputException
    {
        public LineInputException(int line, string field, string message) : base(field, message) => Line = line;

        public int Line { get; }
    }
}
