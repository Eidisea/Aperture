namespace Aperture.Domain.Rules
{
    /// <summary>
    /// Lifetime-value bands used by graph 6 and, from final round P7, by the evidence behind retention actions and promotions.
    /// One definition so the graph and the evidence always name the same band.
    /// </summary>
    public static class ValueBands
    {
        public const decimal NoCeiling = 1_000_000_000_000m;

        public static readonly (string Key, string Label, decimal Min, decimal Max)[] All =
        {
            ("b1", "₱150k and up", 150000m, NoCeiling), ("b2", "₱75k to 150k", 75000m, 150000m),
            ("b3", "₱30k to 75k", 30000m, 75000m), ("b4", "Under ₱30k", 0m, 30000m)
        };

        public static string LabelFor(decimal lifetimeValue) =>
            All.FirstOrDefault(b => lifetimeValue >= b.Min && lifetimeValue < b.Max).Label ?? All[^1].Label;
    }
}
