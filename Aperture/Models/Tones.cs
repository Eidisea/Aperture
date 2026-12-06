namespace Aperture_CRM.Models
{
    /// <summary>
    /// Both brand colors mixed with gray (#808080) in 10% steps.
    /// Read-only outside this class (private set).
    /// </summary>
    public class Tones
    {
        // Tungsten amber (#E8A33D) mixed with gray (#808080)
        public string AmberMutedAmber { get; private set; } = "#DEA044";  // 10%
        public string AmberDustyAmber { get; private set; } = "#D39C4A";  // 20%
        public string AmberMutedGold { get; private set; } = "#C99951";   // 30%
        public string AmberDustyGold { get; private set; } = "#BE9558";   // 40%
        public string AmberSand { get; private set; } = "#B4925F";        // 50%
        public string AmberMutedTan { get; private set; } = "#AA8E65";    // 60%
        public string AmberGrayishTan { get; private set; } = "#9F8B6C";  // 70%
        public string AmberWarmGray { get; private set; } = "#958773";    // 80%
        public string AmberTaupeGray { get; private set; } = "#8A8479";   // 90%
        public string AmberMediumGray { get; private set; } = "#808080";  // 100%

        // Espresso night (#1A1410) mixed with gray (#808080)
        public string EspressoNearBlackBrown { get; private set; } = "#241F1B";  // 10%
        public string EspressoDarkCharcoal { get; private set; } = "#2E2A26";    // 20%
        public string EspressoDarkGraphite { get; private set; } = "#393432";    // 30%
        public string EspressoDarkWarmGray { get; private set; } = "#433F3D";    // 40%
        public string EspressoIronGray { get; private set; } = "#4D4A48";        // 50%
        public string EspressoGraphiteGray { get; private set; } = "#575553";    // 60%
        public string EspressoSmokeGray { get; private set; } = "#61605E";       // 70%
        public string EspressoGraniteGray { get; private set; } = "#6C6A6A";     // 80%
        public string EspressoSteelGray { get; private set; } = "#767575";       // 90%
        public string EspressoMediumGray { get; private set; } = "#808080";      // 100%
    }
}
