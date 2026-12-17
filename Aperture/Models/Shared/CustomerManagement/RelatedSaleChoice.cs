namespace Aperture_CRM.Models.Rows
{
    /// <summary>A complaint's Related sale: "OR 1045 · Nov 20 · ₱2,000.00", or "No related sale" with no receipt.</summary>
    public sealed class RelatedSaleChoice
    {
        public string ReceiptNo;
        public string Text;
        public override string ToString() => Text;
    }
}
