using System;
using System.Collections.Generic;

namespace Aperture_CRM.Models.Rows
{
    /// <summary>A sale saved offline that the server refused, put back into Record sale for Sync issues → Fix (Revisions R1).</summary>
    public sealed class SaleFix
    {
        public PickItem Customer { get; set; }
        public string ReceiptNo { get; set; }
        public DateTime? Date { get; set; }
        public string PaymentLabel { get; set; }
        public List<SaleLineInput> Lines { get; set; } = new List<SaleLineInput>();
        public string LastError { get; set; }
    }
}
