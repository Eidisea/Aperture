namespace Aperture_CRM.Themes
{
    /// <summary>
    /// Both brand colors mixed with black (#000000) in 10% steps.
    /// Read-only outside this class (private set).
    /// </summary>
    public class Shades
    {
        // Tungsten amber (#E8A33D) mixed with black (#000000)
        public string AmberDeepAmber { get; private set; } = "#D19337";      // 10%
        public string AmberDarkAmber { get; private set; } = "#BA8231";      // 20%
        public string AmberDarkGold { get; private set; } = "#A2722B";       // 30%
        public string AmberDarkOchre { get; private set; } = "#8B6225";      // 40%
        public string AmberBrown { get; private set; } = "#74521F";          // 50%
        public string AmberDarkBrown { get; private set; } = "#5D4118";      // 60%
        public string AmberDeepBrown { get; private set; } = "#463112";      // 70%
        public string AmberVeryDarkBrown { get; private set; } = "#2E210C";  // 80%
        public string AmberNearBlack { get; private set; } = "#171006";      // 90%
        public string AmberBlack { get; private set; } = "#000000";          // 100%

        // Espresso night (#1A1410) mixed with black (#000000)
        public string EspressoAlmostBlack { get; private set; } = "#17120E";    // 10%
        public string EspressoRichBlack { get; private set; } = "#15100D";      // 20%
        public string EspressoDeepBlack { get; private set; } = "#120E0B";      // 30%
        public string EspressoCoalBlack { get; private set; } = "#100C0A";      // 40%
        public string EspressoEbonyBlack { get; private set; } = "#0D0A08";     // 50%
        public string EspressoMidnightBlack { get; private set; } = "#0A0806";  // 60%
        public string EspressoPitchBlack { get; private set; } = "#080605";     // 70%
        public string EspressoDarkestBlack { get; private set; } = "#050403";   // 80%
        public string EspressoInkBlack { get; private set; } = "#030202";       // 90%
        public string EspressoBlack { get; private set; } = "#000000";          // 100%
    }
}
