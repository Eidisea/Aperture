namespace Aperture_CRM.Themes
{
    /// <summary>
    /// The brand palette. Espresso handles structure and contrast
    /// (surfaces, borders, text); amber handles actions and accents.
    /// </summary>
    public class Palette
    {
        protected string primary = "#E8A33D";    // Tungsten amber: call-to-action buttons
        protected string secondary = "#1A1410";  // Espresso night: dark base

        protected string text_primary;            // headings and titles
        protected string text_secondary;          // body text
        protected string border_primary;          // structural lines and dividers
        protected string border_secondary;        // stronger lines: input boxes, card edges
        protected string background_primary;      // main canvas
        protected string background_secondary;    // cards and sidebars
        protected string background_page = "#F2EFE9"; // warm stone: the window behind cards (D3, Phase 5)
        protected string background_surface = "#FBFAF7"; // warm paper: cards, inputs, panels, grid rows, sidebar, top bar (D3)
        protected string text_on_dark = "#F5EDE3";    // latte foam: text on espresso
        protected string background_sidebar_light;    // the light sidebar: the Surface since Phase 5 (D3)
        protected string text_muted = "#66625E";      // subtitles, column headers, hints: 5.3:1 on the Page (D3)
        protected string border_input = "#8A857F";    // input, picker and chip edges: 3.2:1 on the Page (D3)
        protected string amber_text = "#8A5A12";      // amber as text (links, a highlighted number): 5.2:1 (D3)
        protected string focus_ring = "#B07419";      // the 2 px focus ring on every focusable control: 3.4:1 (D3)
        protected string error = "#B42318";           // error text and destructive actions
        protected string error_line = "#D9534F";      // border of a field with an error
        protected string text_label = "#3A3532";      // field labels, chips, neutral pills (UI Guide --a-text-2)
        // chart colours from the UI Guide's S7 mockup (Revisions R5): the doughnut's slices, the area's new band, the heatmap's green
        protected string chart_sand = "#C9BFB4";      // warm sand: the new customers' band, a doughnut slice
        protected string chart_taupe = "#8A7F76";     // taupe: a doughnut slice
        protected string chart_mist = "#E3DED8";      // mist: the last doughnut slice (Other)
        protected string chart_slice_teal = "#1F8A70";     // doughnut slot 2 (DASH-04: the warm neutrals read as grey to the palette check)
        protected string chart_slice_violet = "#6A4CB8";   // doughnut slot 3
        protected string chart_slice_clay = "#B5532E";     // doughnut slot 4
        protected string chart_good = "#4C8C4A";      // leaf green: Retained cells and a good Success share

        public Palette()
        {
            Tints tints = new Tints();
            Tones tones = new Tones();
            Shades shades = new Shades();

            text_primary = shades.EspressoAlmostBlack;         // #17120E, espresso shade 10%
            text_secondary = tones.EspressoNearBlackBrown;     // #241F1B, espresso tone 10%
            border_primary = tints.EspressoPaleGray;           // #D1D0CF, espresso tint 80%
            border_secondary = tints.EspressoLightWarmGray;    // #BAB9B7, espresso tint 70%
            background_primary = background_surface;           // #FBFAF7 warm paper (was #FFFFFF, espresso tint 100%): no pure white on screen
            background_sidebar_light = background_surface;
            background_secondary = tints.EspressoVeryLightGray; // #E8E8E7, espresso tint 90%
        }

        public string BackgroundSidebarLight
        {
            get { return background_sidebar_light; }
            set { background_sidebar_light = value; }
        }

        public string TextMuted { get { return text_muted; } set { text_muted = value; } }
        public string BorderInput { get { return border_input; } set { border_input = value; } }
        public string AmberText { get { return amber_text; } set { amber_text = value; } }
        public string FocusRing { get { return focus_ring; } set { focus_ring = value; } }

        public string Error
        {
            get { return error; }
            set { error = value; }
        }

        public string ErrorLine
        {
            get { return error_line; }
            set { error_line = value; }
        }

        public string TextLabel
        {
            get { return text_label; }
            set { text_label = value; }
        }

        public string ChartSand { get { return chart_sand; } set { chart_sand = value; } }
        public string ChartTaupe { get { return chart_taupe; } set { chart_taupe = value; } }
        public string ChartMist { get { return chart_mist; } set { chart_mist = value; } }
        public string ChartGood { get { return chart_good; } set { chart_good = value; } }
        public string ChartSliceTeal { get { return chart_slice_teal; } set { chart_slice_teal = value; } }
        public string ChartSliceViolet { get { return chart_slice_violet; } set { chart_slice_violet = value; } }
        public string ChartSliceClay { get { return chart_slice_clay; } set { chart_slice_clay = value; } }

        public string Primary
        {
            get { return primary; }
            set { primary = value; }
        }

        public string Secondary
        {
            get { return secondary; }
            set { secondary = value; }
        }

        public string TextPrimary
        {
            get { return text_primary; }
            set { text_primary = value; }
        }

        public string TextSecondary
        {
            get { return text_secondary; }
            set { text_secondary = value; }
        }

        public string BorderPrimary
        {
            get { return border_primary; }
            set { border_primary = value; }
        }

        public string BorderSecondary
        {
            get { return border_secondary; }
            set { border_secondary = value; }
        }

        public string BackgroundPrimary
        {
            get { return background_primary; }
            set { background_primary = value; }
        }

        public string BackgroundSecondary
        {
            get { return background_secondary; }
            set { background_secondary = value; }
        }
    
        /// <summary>Page #F2EFE9: the window background behind the paper cards.</summary>
        public string BackgroundPage
        {
            get { return background_page; }
            set { background_page = value; }
        }

        /// <summary>Latte foam #F5EDE3: text on espresso surfaces.</summary>
        public string TextOnDark
        {
            get { return text_on_dark; }
            set { text_on_dark = value; }
        }
    }
}
