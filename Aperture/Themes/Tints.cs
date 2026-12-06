namespace Aperture_CRM.Themes
{
    /// <summary>
    /// Both brand colors mixed with white (#FFFFFF) in 10% steps.
    /// Read-only outside this class (private set).
    /// </summary>
    public class Tints
    {
        // Tungsten amber (#E8A33D) mixed with white (#FFFFFF)
        public string AmberBrightAmber { get; private set; } = "#EAAC50";  // 10%
        public string AmberLightAmber { get; private set; } = "#EDB564";   // 20%
        public string AmberSoftAmber { get; private set; } = "#EFBF77";    // 30%
        public string AmberPaleOrange { get; private set; } = "#F1C88B";   // 40%
        public string AmberLightPeach { get; private set; } = "#F4D19E";   // 50%
        public string AmberPalePeach { get; private set; } = "#F6DAB1";    // 60%
        public string AmberCream { get; private set; } = "#F8E3C5";        // 70%
        public string AmberLightCream { get; private set; } = "#FAEDD8";   // 80%
        public string AmberIvory { get; private set; } = "#FDF6EC";        // 90%
        public string AmberWhite { get; private set; } = "#FFFFFF";        // 100%

        // Espresso night (#1A1410) mixed with white (#FFFFFF)
        public string EspressoVeryDarkBrown { get; private set; } = "#312C28";   // 10%
        public string EspressoDarkBrown { get; private set; } = "#484340";       // 20%
        public string EspressoDarkTaupe { get; private set; } = "#5F5B58";       // 30%
        public string EspressoTaupeGray { get; private set; } = "#767270";       // 40%
        public string EspressoWarmGray { get; private set; } = "#8D8A88";        // 50%
        public string EspressoMediumWarmGray { get; private set; } = "#A3A19F";  // 60%
        public string EspressoLightWarmGray { get; private set; } = "#BAB9B7";   // 70%
        public string EspressoPaleGray { get; private set; } = "#D1D0CF";        // 80%
        public string EspressoVeryLightGray { get; private set; } = "#E8E8E7";   // 90%
        public string EspressoWhite { get; private set; } = "#FFFFFF";           // 100%
    }
}
