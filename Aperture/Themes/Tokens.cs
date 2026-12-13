using System.Drawing;

namespace Aperture_CRM.Themes
{
    /// <summary>A type token: family (with its fallback), size in points and style.</summary>
    public sealed class TypeToken
    {
        public TypeToken(string family, string fallback, float size, FontStyle style = FontStyle.Regular,
            bool caps = false, float trackingPt = 0f)
        {
            Family = family; Fallback = fallback; Size = size; Style = style; Caps = caps; TrackingPt = trackingPt;
        }

        public string Family { get; }
        public string Fallback { get; }
        public float Size { get; }
        public FontStyle Style { get; }
        public bool Caps { get; }
        public float TrackingPt { get; }
    }

    /// <summary>A status pill: text color on a fill color.</summary>
    public sealed class PillToken
    {
        public PillToken(Color fore, Color back) { Fore = fore; Back = back; }
        public Color Fore { get; }
        public Color Back { get; }
    }

    /// <summary>
    /// FILE 2 · every value the styler may use (UI Guide "Palette tokens"). Colors come from
    /// Palette / Tints / Tones; this is the only class besides them that holds a color value or a
    /// font name. It knows nothing about forms or controls.
    /// </summary>
    public static class Tokens
    {
        private static readonly Palette P = new Palette();
        private static readonly Tints T = new Tints();
        private static readonly Shades D = new Shades();
        private static Color Hex(string hex) => ColorTranslator.FromHtml(hex);

        // ---------------- Action and signal (redesign U1: graphite and sage) ----------------
        public static readonly Color Graphite = Hex(P.Primary);                  // #1F1F1F main buttons, selected pill, checks, tabs, selected-row bar
        public static readonly Color GraphiteHover = Hex(P.BodyText);            // #333333
        public static readonly Color GraphitePressed = Hex(P.GraphitePressed);   // #111111
        public static readonly Color OnGraphite = Hex(P.TextOnDark);             // #FDFDFC text on graphite
        public static readonly Color OnGraphiteMuted = Hex(P.OnGraphiteMuted);   // #B5B5B5
        public static readonly Color Mist = Hex(P.Mist);                         // #F4F4F4 panels, search field, previews, tags
        public static readonly Color Sage = Hex(P.Sage);                         // #F6F7ED summary band, selected row
        public static readonly Color SageLine = Hex(P.SageLine);                 // #E6E8D6 the band's edge
        public static readonly Color RowHover = Hex(P.RowHover);                 // #F7F7F7
        public static readonly Color NavActive = Hex(P.NavActive);               // #F0F0F0 the selected sidebar row
        public static readonly Color Hairline = Hex(P.NavActive);                // #F0F0F0 row dividers
        public static readonly Color ControlEdge = Hex(P.ControlEdge);           // #D9D9D9 buttons, pills, chips
        public static readonly Color BodyText = Hex(P.BodyText);                 // #333333 body text
        public static readonly Color Disabled = Hex(P.Disabled);                 // #A3A3A3 disabled controls only

        // ---------------- Brand colors ----------------
        public static readonly Color Amber = Hex(P.Accent);                      // #E8A33D the accent: counts, unread dots, stars, the logo dot, the current tab and row, chart main series; never a button (U1)
        public static readonly Color AmberHover = Hex(T.AmberBrightAmber);        // #EAAC50 hover on amber
        public static readonly Color AmberPressed = Hex(D.AmberDeepAmber);        // #D19337 amber 10% shade: pressed
        public static readonly Color AmberSoft = Hex(T.AmberLightCream);          // #FAEDD8 amber 80%: focus ring, search highlight
        public static readonly Color Espresso = Hex(P.Secondary);                 // #1F1F1F graphite since U1: login brand panel, current tile
        public static readonly Color EspressoRaised = Hex(P.BodyText);            // #333333 raised graphite (U1)
        public static readonly Color EspressoLine = Hex(P.TextLabel);             // #4A4A4A lines on graphite (U1)
        public static readonly Color OnDark = Hex(P.TextOnDark);                  // #FDFDFC text on graphite
        public static readonly Color OnDarkMuted = Hex(P.OnGraphiteMuted);        // #B5B5B5 secondary text on graphite (U1)
        public static readonly Color Page = Hex(P.BackgroundPage);                // #FDFDFC page, sidebar, top bar (U1)
        public static readonly Color Surface = Hex(P.BackgroundPrimary);          // #FDFDFC cards, inputs, dialogs, panels, grid rows (U1)
        public static readonly Color Tile = Hex(P.BackgroundSecondary);           // #F4F4F4 mist: segmented control, avatars (U1)
        public static readonly Color Line = Hex(P.BorderPrimary);                 // #E6E6E6 card, pane and panel edges (U1)
        public static readonly Color Selected = Hex(P.Sage);                      // #F6F7ED sage: selected row (U1)
        public static readonly Color Text = Hex(P.TextPrimary);                   // #1F1F1F graphite (U1)
        public static readonly Color Muted = Hex(P.TextMuted);                    // #6B6B6B subtitles, column headers (5.2:1 on the page)
        public static readonly Color InputBorder = Hex(P.BorderInput);            // #8A8A8A input and picker edges (3.4:1 on the page)
        public static readonly Color AmberText = Hex(P.AmberText);                // #8A5A12 amber used as text (D3: 5.2:1)
        public static readonly Color FocusRingColor = Hex(P.FocusRing);           // #1F1F1F the 2 px focus ring; the page color is its gap (U1)
        public static readonly Color LineStrong = Hex(P.BorderSecondary);         // #D9D9D9 chip and picker edges, plain timeline dot (U1)
        public static readonly Color TextLabel = Hex(P.TextLabel);                // #4A4A4A field labels, chips, neutral pill text

        // ---------------- Status (functional) ----------------
        public static readonly PillToken Warn = new PillToken(Hex("#6B4B16"), Hex("#FAEDD8"));
        public static readonly PillToken Bad = new PillToken(Hex("#8A1C14"), Hex("#FBE3E1"));
        public static readonly PillToken Good = new PillToken(Hex("#1E5A22"), Hex("#E3F0E4"));
        public static readonly PillToken Neutral = new PillToken(Hex(P.TextLabel), Hex(P.NeutralFill));   // grey: neutral or inactive (U1)
        public static readonly PillToken Notice = new PillToken(Hex("#6B4B16"), Hex(P.NoticeFill));        // banners (U1)
        public static PillToken Critical => Bad;      // the spec's status names (U1)
        public static PillToken Warning => Warn;
        public static PillToken Positive => Good;
        public static readonly Color Danger = Hex(P.Error);                       // #B42318 destructive buttons (same red as Error)

        // ---------------- Planned screens (UI Guide) ----------------
        public static readonly Color SidebarLight = Hex(P.BackgroundSidebarLight); // #FDFDFC the light sidebar = the Surface
        public static readonly Color Error = Hex(P.Error);                         // #B42318 error text under a field
        public static readonly Color ErrorLine = Hex(P.ErrorLine);                 // #D9534F border of a field with an error
        // ---------------- Chart colours (Revisions R5, UI Guide S7) ----------------
        public static readonly Color ChartSand = Hex(P.ChartSand);                 // #C9BFB4 the area's new band, a doughnut slice
        public static readonly Color ChartTaupe = Hex(P.ChartTaupe);               // #8A7F76 a doughnut slice
        public static readonly Color ChartMist = Hex(P.ChartMist);                 // #E3DED8 the doughnut's last slice
        public static readonly Color ChartSlice2 = Hex(P.ChartSliceTeal);          // #1F8A70 doughnut slot 2 (DASH-04)
        public static readonly Color ChartSlice3 = Hex(P.ChartSliceViolet);        // #6A4CB8 doughnut slot 3
        public static readonly Color ChartSlice4 = Hex(P.ChartSliceClay);          // #B5532E doughnut slot 4
        public static readonly Color ChartGood = Hex(P.ChartGood);                 // #4C8C4A Retained cells, a good Success share
        public static readonly Color Veil = Color.FromArgb(77, Hex(P.Secondary));  // graphite at 30 %: behind a side panel
        public static readonly Color BigMarkStroke = Color.FromArgb(140, Hex(P.BodyText));   // the faint mark on the brand panel (55 %)
        public static readonly Color BigMarkDot = Color.FromArgb(140, Hex(P.Accent));

        // ---------------- Type (Inter, fallback Segoe UI) ----------------
        public const string Inter = "Inter";
        public const string InterMedium = "Inter Medium";
        public const string InterSemiBold = "Inter SemiBold";
        public const string FallbackFamily = "Segoe UI";
        public const string FallbackSemibold = "Segoe UI Semibold";
        public const string Mono = "JetBrains Mono Medium";      // the "aperture" wordmark only
        public const string FallbackMono = "Consolas";
        // U1 display and figure faces (both SIL Open Font License, files in Fonts\)
        public const string DisplayFamily = "Instrument Sans SemiBold";   // titles, card titles, big numbers: a static cut of Instrument Sans at weight 600
        public const string InterTab = "Inter Tab";                       // grid cells: Inter with tabular figures made the default digits
        public const string InterTabSemiBold = "Inter Tab SemiBold";      // KPI numbers: tabular figures at weight 600 (density pass)

        public static readonly TypeToken Title = new TypeToken(DisplayFamily, FallbackSemibold, 12.75f);   // density: 19 px page title
        public static readonly TypeToken CardTitle = new TypeToken(DisplayFamily, FallbackSemibold, 9.75f);   // density: 14 px card, pane and column titles
        public static readonly TypeToken Figure = new TypeToken(InterTab, FallbackFamily, 9f);               // U1: grid cells, amounts and dates line up
        public static readonly TypeToken Section = new TypeToken(InterMedium, FallbackFamily, 8.25f);   // column headers, group and section labels: sentence case since U1 (was 8 pt caps)
        // Compact scale (2026-12-13, the user's pro-tool spec): 12 px body and cells, 16-17 px titles, 13 px card titles,
        // 11 px headers and metadata, 20 px KPIs; 28 px buttons and inputs, 32 px rows, 20 px pills, 30 px nav rows.
        public static readonly TypeToken Body = new TypeToken(Inter, FallbackFamily, 9f);
        public static readonly TypeToken BodyStrong = new TypeToken(InterSemiBold, FallbackSemibold, 9f);
        public static readonly TypeToken Label = new TypeToken(InterMedium, FallbackFamily, 8.25f);
        public static readonly TypeToken Tip = new TypeToken(Inter, FallbackFamily, 8.625f);   // 11.5 px text in an ⓘ popover
        public static readonly TypeToken Caption = new TypeToken(Inter, FallbackFamily, 8.25f);   // density: 11 px metadata, timestamps
        public static readonly TypeToken EmptyTitle = new TypeToken(InterMedium, FallbackFamily, 9.375f);   // 12.5 px "Nothing needs you today."
        public static readonly TypeToken CaptionStrong = new TypeToken(InterSemiBold, FallbackSemibold, 8.25f);   // status pills, "1–25" in the pager
        public static readonly TypeToken Kpi = new TypeToken(InterTabSemiBold, FallbackSemibold, 15f);   // density: 22 px tabular
        public static readonly TypeToken Brand = new TypeToken(InterSemiBold, FallbackSemibold, 20f);
        // Sign-in window (UI Guide "Sign in: brand left, form right")
        public static readonly TypeToken BrandName = new TypeToken(InterSemiBold, FallbackSemibold, 13f);   // "Aperture CRM" by the mark
        public static readonly TypeToken Hero = new TypeToken(DisplayFamily, FallbackSemibold, 15f);        // brand headline (density: 24 px)
        public static readonly TypeToken Tagline = new TypeToken(Inter, FallbackFamily, 10f);              // under the headline
        public static readonly TypeToken Display = new TypeToken(DisplayFamily, FallbackSemibold, 12.75f);  // "Sign in" (density: 19 px)
        public static readonly TypeToken FieldLabel = new TypeToken(InterMedium, FallbackFamily, 8.625f);       // labels on the sign-in form
        public static readonly TypeToken ButtonLarge = new TypeToken(InterSemiBold, FallbackSemibold, 9f); // Sign in button (13 px)
        // Phase 2 components (UI Guide, Planned screens)
        public static readonly TypeToken PillStruck = new TypeToken(InterSemiBold, FallbackSemibold, 8.25f, FontStyle.Strikeout);  // "Voided"
        public static readonly TypeToken Chip = new TypeToken(Inter, FallbackFamily, 8.25f);                  // 11.5 px quick-select chip
        public static readonly TypeToken ChipStrong = new TypeToken(InterSemiBold, FallbackSemibold, 8.25f);  // the selected chip
        public static readonly TypeToken FieldError = new TypeToken(InterMedium, FallbackFamily, 8.25f);       // 11 px red text under a field
        public static readonly TypeToken PanelTitle = new TypeToken(DisplayFamily, FallbackSemibold, 9.75f);     // density: 14 px side panel title
        public static readonly TypeToken BigNum = new TypeToken(InterTabSemiBold, FallbackSemibold, 15f);     // density: 22 px tabular Home number
        public static readonly TypeToken BigNumLabel = new TypeToken(Inter, FallbackFamily, 8.25f);          // 11.5 px its label
        public static readonly TypeToken BigNumChange = new TypeToken(Inter, FallbackFamily, 8.25f);           // 11 px its change line
        // Phase 3: sign-in lockup and the light sidebar (UI Guide "Sign in", "Shell")
        public static readonly TypeToken WordmarkLarge = new TypeToken(Mono, FallbackMono, 16.5f);                // 22 px lockup on the brand panel
        public static readonly TypeToken LockupCaption = new TypeToken(InterSemiBold, FallbackSemibold, 6.375f);   // 8.5 px "CRM FOR CAMERA STORES"
        public static readonly TypeToken NavTile = new TypeToken(InterMedium, FallbackFamily, 9f);            // 11.5 px tile label
        public static readonly TypeToken SmallStrong = new TypeToken(InterSemiBold, FallbackSemibold, 9f);        // 12 px plan and user names
        public static readonly TypeToken Small = new TypeToken(Inter, FallbackFamily, 8.25f);                     // 11 px plan and role lines
        // Phase 4: Home greeting, links, the customer panel's summary row
        public static readonly TypeToken HeroTitle = new TypeToken(DisplayFamily, FallbackSemibold, 12.75f);   // density: 19 px Home date title
        public static readonly TypeToken Link = new TypeToken(Inter, FallbackFamily, 8.25f, FontStyle.Underline);   // 11.5 px "Open Follow-ups"
        public static readonly TypeToken SummaryValue = new TypeToken(InterSemiBold, FallbackSemibold, 9.75f);  // 14 px values in the summary row
        public static readonly TypeToken TotalValue = new TypeToken(InterTabSemiBold, FallbackSemibold, 12.75f);   // 18 px sale total, tabular
        public static readonly TypeToken Wordmark = new TypeToken(Mono, FallbackMono, 11.25f);   // "aperture": JetBrains Mono Medium, 15 px
        public static readonly string[] FontFiles = { "Inter-Regular.ttf", "Inter-Medium.ttf", "Inter-SemiBold.ttf", "Inter-Bold.ttf", "InstrumentSans-SemiBold.ttf", "InterTab-Regular.ttf", "InterTab-SemiBold.ttf" };
        public static readonly string[] MonoFontFiles = { "JetBrainsMono-Medium.ttf" };
        public const string FontFolder = "Fonts";

        // ---------------- Spacing (px) ----------------
        public const int S1 = 4, S2 = 8, S3 = 12, S4 = 16, S5 = 20;   // S5 is the page gutter

        // ---------------- Radius (px) ----------------
        public const int RTag = 6, RControl = 6, RCard = 10, RBand = 14, RDialog = 14;   // U1: larger, softer

        // ---------------- Sizes (logical px at 96 DPI; UiKit multiplies by DeviceDpi / 96) ----------------
        public const int WSidebar = 196, HTop = 60, HInput = 28, HRow = 32;
        public const int PadInput = 8;                        // text inset inside a painted input frame
        public const int FocusRing = 3;                       // amber-soft halo outside a focused input (the 2 px FocusRingColor edge is inside it)
        public const int FocusEdge = 2;                       // the focus ring's own width (D3)
        public const int HButton = 28, HPagerButton = 24, HChip = 24, HFilterChip = 24, HPill = 20, Avatar = 24;
        public const int ChipGap = 6;                         // space between quick-select chips (UI Guide .chips gap)
        public const int Check = 16;                          // painted check box and radio dot
        public const int TopInset = 6;                        // page title below the top edge of the content area
        public const int HNavGroup = 26, AccentBar = 3, HTab = 30;
        public const int WPagerSize = 64, WPagerPrev = 84, WPagerNext = 64, WPagerPill = 26;
        // Sign-in form: larger fields (UI Guide mock)
        public const int HInputLarge = 32, RInputLarge = 8, PadInputLarge = 10, HButtonLarge = 32, WSignIn = 360;
        public const int MarkLarge = 32, MarkSmall = 22;      // Aperture mark on the brand panel and in the sidebar
        public const int BrandRing = 220, BrandRingStroke = 22, BrandDot = 16;   // the one ring on the brand panel
        // Side panel, timeline, Home numbers
        public const int WSidePanel = 440, SlideMs = 160, PanelShadow = 24;   // panel width, slide-in time, shadow on the veil
        public const int WSidePanelWide = 560;                              // a panel that holds a table: the graph detail (Revisions R3)
        public const int WChartTip = 280, ChartTipOffset = 14;              // the hover card on a graph: widest, gap from the mouse
        public const int PanelPadX = 16, PanelPadTop = 14;                  // header and body insets (UI Guide .sp-h, .sp-b)
        public const int HTimelineRow = 54, TimelineDot = 8;                // one timeline entry, its dot
        public const int HBigNums = 68, BigNumGap = 18;                     // the Home number row, space either side of a divider
        // Light sidebar shell
        public const int WSidebarLight = 200, WSidebarCollapsed = 56, SidebarPad = 10;   // compact: 200 open (short one-word labels), a 56 rail   // sidebar width open and collapsed, inner gutter
        public const int HTile = 58, TileGap = 6, TileIcon = 18, NavIcon = 15;            // nav tiles and their icons
        public const int HShortcut = 26, Dot = 7, HNavPill = 28;                           // shortcut rows, their dot, Insights pills
        public const int HTopBar = 46, BellSize = 28, BellDot = 6;   // U2 top bar (density: 52)
        public const int PaneLoadDelayMs = 250, WCustomerPane = 440;   // U5: the Customers split view
        public const int UndoMs = 5000, HHomeNeedRow = 32, HHomeSaleRow = 32, HBand = 104;   // U3 Home (density: one-line 36 px rows)
        public const int HNavRow = 30, WCommandBar = 640, WTopSearch = 420, AvatarTop = 28;   // U2 shell                          // the bar above every screen
        public const int LockupMark = 40, BigMark = 300, BigMarkOffsetX = 96, BigMarkOffsetY = 80;   // sign-in brand panel
        public const int BarHeight = 5;                                                     // the plan card's bar
        public const int HKeyValue = 24, WKey = 118;                       // Details rows in a panel: row height, label column
        public const int HSummary = 54, AvatarLarge = 36;                  // the panel's summary row, the header avatar
        public const int HSmallButton = 24;
        public const int Star = 26, StarGap = 6;                           // the feedback rating                                // one action inside a list row
        public const int PageSizeDefault = 25;
        public static readonly int[] PageSizes = { 25, 50, 100 };
        public const int PickerSize = 8;
        public const int SearchDebounceMs = 250;
    }
}
