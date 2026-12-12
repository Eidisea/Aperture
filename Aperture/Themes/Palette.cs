namespace Aperture_CRM.Themes
{
    /// <summary>
    /// The brand palette (redesign U1). Graphite handles actions, structure and text; sage and mist
    /// shade the off-white ground; amber is kept only for counts, unread dots, stars and the logo dot.
    /// </summary>
    public class Palette
    {
        protected string primary = "#1F1F1F";    // Graphite: main buttons, selected pill, focus ring (U1; was amber)
        protected string secondary = "#1F1F1F";  // Graphite: dark base (U1; was espresso #1A1410)
        protected string accent = "#E8A33D";     // Tungsten amber, the accent: counts, dots, stars, logo dot, current tab and row, charts' main series; never a button

        protected string text_primary;            // headings and titles
        protected string text_secondary;          // body text
        protected string border_primary;          // structural lines and dividers
        protected string border_secondary;        // stronger lines: input boxes, card edges
        protected string background_primary;      // main canvas
        protected string background_secondary;    // cards and sidebars
        protected string background_page = "#FDFDFC"; // near-white: page, sidebar, top bar (U1; was warm stone #F2EFE9)
        protected string background_surface = "#FDFDFC"; // cards share the page color; their Line edge separates them (U1)
        protected string text_on_dark = "#FDFDFC";    // text on graphite (U1)
        protected string background_sidebar_light;    // the light sidebar: the Surface since Phase 5 (D3)
        protected string text_muted = "#6B6B6B";      // subtitles, column headers, hints: 5.2:1 on the page, 4.9:1 on sage (U1)
        protected string border_input = "#8A8A8A";    // input and picker edges: 3.4:1 on the page (U1)
        protected string amber_text = "#8A5A12";      // amber as text (links, a highlighted number): 5.2:1 (D3)
        protected string focus_ring = "#1F1F1F";      // the 2 px focus ring on every focusable control (U1)
        protected string error = "#B42318";           // error text and destructive actions
        protected string error_line = "#D9534F";      // border of a field with an error
        protected string text_label = "#4A4A4A";      // field labels, chips, neutral pills (U1)
        // U1 ground and lines (redesign spec, graphite and sage)
        protected string mist = "#F4F4F4";            // panels, search field, previews, tags, avatars
        protected string sage = "#F6F7ED";            // summary band, selected list row
        protected string sage_line = "#E6E8D6";       // the band's edge
        protected string row_hover = "#F7F7F7";
        protected string nav_active = "#F0F0F0";      // the selected sidebar row; also row dividers (hairline)
        protected string control_edge = "#D9D9D9";    // buttons, pills, chips
        protected string body_text = "#333333";       // body text; graphite hover
        protected string graphite_pressed = "#111111";
        protected string on_graphite_muted = "#B5B5B5";
        protected string disabled = "#A3A3A3";        // disabled controls only
        protected string neutral_fill = "#EFEFEF";    // neutral pill
        protected string notice_fill = "#FAF3E3";     // banners
        // chart colours from the UI Guide's S7 mockup (Revisions R5): the doughnut's slices, the area's new band, the heatmap's green
        protected string chart_sand = "#C9C9C2";      // light grey: the new customers' band (U1; was warm sand)
        protected string chart_taupe = "#8A8A8A";     // mid grey (U1; was taupe)
        protected string chart_mist = "#E2E2DD";      // pale grey: the last doughnut slice, Other (U1)
        protected string chart_slice_teal = "#1F8A70";     // doughnut slot 2 (DASH-04: the warm neutrals read as grey to the palette check)
        protected string chart_slice_violet = "#6A4CB8";   // doughnut slot 3
        protected string chart_slice_clay = "#B5532E";     // doughnut slot 4
        protected string chart_good = "#4C8C4A";      // leaf green: Retained cells and a good Success share

        public Palette()
        {
            // U1: graphite and sage replace the espresso tints (Tints/Tones/Shades keep the old scales for reference)
            text_primary = primary;                            // #1F1F1F graphite
            text_secondary = body_text;                        // #333333
            border_primary = "#E6E6E6";                        // card, pane and panel edges
            border_secondary = control_edge;                   // #D9D9D9 buttons, chips, picker edges
            background_primary = background_surface;           // #FDFDFC near-white: no pure white on screen
            background_sidebar_light = background_surface;
            background_secondary = mist;                       // #F4F4F4 segmented control, tiles, avatars
        }

        public string Accent { get { return accent; } set { accent = value; } }
        public string Mist { get { return mist; } set { mist = value; } }
        public string Sage { get { return sage; } set { sage = value; } }
        public string SageLine { get { return sage_line; } set { sage_line = value; } }
        public string RowHover { get { return row_hover; } set { row_hover = value; } }
        public string NavActive { get { return nav_active; } set { nav_active = value; } }
        public string ControlEdge { get { return control_edge; } set { control_edge = value; } }
        public string BodyText { get { return body_text; } set { body_text = value; } }
        public string GraphitePressed { get { return graphite_pressed; } set { graphite_pressed = value; } }
        public string OnGraphiteMuted { get { return on_graphite_muted; } set { on_graphite_muted = value; } }
        public string Disabled { get { return disabled; } set { disabled = value; } }
        public string NeutralFill { get { return neutral_fill; } set { neutral_fill = value; } }
        public string NoticeFill { get { return notice_fill; } set { notice_fill = value; } }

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
    
        /// <summary>Page #FDFDFC: the window background (U1).</summary>
        public string BackgroundPage
        {
            get { return background_page; }
            set { background_page = value; }
        }

        /// <summary>#FDFDFC: text on graphite surfaces (U1).</summary>
        public string TextOnDark
        {
            get { return text_on_dark; }
            set { text_on_dark = value; }
        }
    }
}
