
namespace Aperture_CRM.Models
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
