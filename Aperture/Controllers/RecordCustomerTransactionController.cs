using System.Linq;
using System.Threading.Tasks;
using Aperture_CRM.Models;
using Aperture_CRM.Services;

namespace Aperture_CRM.Controllers
{
    /// <summary>UC Record customer transaction: the sales list, Record sale, a sale's panel and voiding (RecordCustomerTransactionView and its panels).</summary>
    public sealed class RecordCustomerTransactionController
    {
        public RecordCustomerTransactionController() { }

        /// <summary>One item as Record sale's picker shows it (Follow-ups' Sold opens Record sale with it filled in).</summary>
        public async Task<AvailabilityView> AvailabilityAsync(int productId) =>
            (await ApiClient.GetAsync<Paged<AvailabilityView>>($"tenant/availability?productId={productId}&page=1&size=1")).Items.FirstOrDefault();
    }
}
