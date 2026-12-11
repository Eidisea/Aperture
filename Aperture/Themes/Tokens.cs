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

        // ---------------- Brand colors ----------------
        public static readonly Color Amber = Hex(P.Primary);                     // #E8A33D main action, active nav, focus
        public static readonly Color AmberHover = Hex(T.AmberBrightAmber);        // #EAAC50 hover on amber
        public static readonly Color AmberPressed = Hex(D.AmberDeepAmber);        // #D19337 amber 10% shade: pressed
        public static readonly Color AmberSoft = Hex(T.AmberLightCream);          // #FAEDD8 amber 80%: focus ring, search highlight
        public static readonly Color Espresso = Hex(P.Secondary);                 // #1A1410 sidebar, login brand panel
        public static readonly Color EspressoRaised = Hex(T.EspressoVeryDarkBrown); // #312C28 espresso 10%: active nav item
        public static readonly Color EspressoLine = Hex(T.EspressoDarkBrown);     // #484340 espresso 20%: lines on dark
        public static readonly Color OnDark = Hex(P.TextOnDark);                  // #F5EDE3 latte foam: text on espresso
        public static readonly Color OnDarkMuted = Hex(T.EspressoLightWarmGray);  // #BAB9B7 espresso 70%: secondary text on espresso
        public static readonly Color Page = Hex(P.BackgroundPage);                // #F2EFE9 window background behind cards (D3)
        public static readonly Color Surface = Hex(P.BackgroundPrimary);          // #FBFAF7 cards, inputs, dialogs, panels, grid rows, sidebar, top bar (D3)
        public static readonly Color Tile = Hex(P.BackgroundSecondary);           // #E8E8E7 espresso 90%: segmented control, avatars
        public static readonly Color Line = Hex(P.BorderPrimary);                 // #D1D0CF espresso 80%: edges, dividers, input borders
        public static readonly Color Selected = Hex(T.AmberIvory);                // #FDF6EC amber 90%: selected row
        public static readonly Color Text = Hex(P.TextPrimary);                   // #17120E
        public static readonly Color Muted = Hex(P.TextMuted);                    // #66625E subtitles, column headers (D3: 5.3:1 on the Page)
        public static readonly Color InputBorder = Hex(P.BorderInput);            // #8A857F input, picker and chip edges (D3: 3.2:1 on the Page)
        public static readonly Color AmberText = Hex(P.AmberText);                // #8A5A12 amber used as text (D3: 5.2:1)
        public static readonly Color FocusRingColor = Hex(P.FocusRing);           // #B07419 the 2 px focus ring; AmberSoft is its halo (D3)
        public static readonly Color LineStrong = Hex(P.BorderSecondary);         // #BAB9B7 espresso 70%: chip and picker edges, plain timeline dot
        public static readonly Color TextLabel = Hex(P.TextLabel);                // #3A3532 field labels, chips, neutral pill text

        // ---------------- Status (functional) ----------------
        public static readonly PillToken Warn = new PillToken(Hex("#6B4B16"), Hex("#FAEDD8"));
        public static readonly PillToken Bad = new PillToken(Hex("#8A1C14"), Hex("#FBE3E1"));
        public static readonly PillToken Good = new PillToken(Hex("#1E5A22"), Hex("#E3F0E4"));
        public static readonly PillToken Neutral = new PillToken(Hex(P.TextLabel), Hex(T.EspressoVeryLightGray));   // grey: neutral or inactive
        public static readonly Color Danger = Hex(P.Error);                       // #B42318 destructive buttons (same red as Error)

        // ---------------- Planned screens (UI Guide) ----------------
        public static readonly Color SidebarLight = Hex(P.BackgroundSidebarLight); // #FBFAF7 the light sidebar = the Surface (D3)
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
        public static readonly Color Veil = Color.FromArgb(77, Hex(P.Secondary));  // espresso at 30 %: behind a side panel
        public static readonly Color BigMarkStroke = Color.FromArgb(140, Hex(T.EspressoVeryDarkBrown));   // the faint mark on the brand panel (55 %)
        public static readonly Color BigMarkDot = Color.FromArgb(140, Hex(P.Primary));

        // ---------------- Type (Inter, fallback Segoe UI) ----------------
        public const string Inter = "Inter";
        public const string InterMedium = "Inter Medium";
        public const string InterSemiBold = "Inter SemiBold";
        public const string FallbackFamily = "Segoe UI";
        public const string FallbackSemibold = "Segoe UI Semibold";
        public const string Mono = "JetBrains Mono Medium";      // the "aperture" wordmark only
        public const string FallbackMono = "Consolas";

        public static readonly TypeToken Title = new TypeToken(InterSemiBold, FallbackSemibold, 14f);
        public static readonly TypeToken Section = new TypeToken(InterSemiBold, FallbackSemibold, 8f, caps: true, trackingPt: 0.5f);
        public static readonly TypeToken Body = new TypeToken(Inter, FallbackFamily, 9.5f);
        public static readonly TypeToken BodyStrong = new TypeToken(InterSemiBold, FallbackSemibold, 9.5f);
        public static readonly TypeToken Label = new TypeToken(InterMedium, FallbackFamily, 8.5f);
        public static readonly TypeToken Caption = new TypeToken(Inter, FallbackFamily, 8f);
        public static readonly TypeToken CaptionStrong = new TypeToken(InterSemiBold, FallbackSemibold, 8f);   // status pills, "1–25" in the pager
        public static readonly TypeToken Kpi = new TypeToken(InterSemiBold, FallbackSemibold, 18f);
        public static readonly TypeToken Brand = new TypeToken(InterSemiBold, FallbackSemibold, 20f);
        // Sign-in window (UI Guide "Sign in: brand left, form right")
        public static readonly TypeToken BrandName = new TypeToken(InterSemiBold, FallbackSemibold, 13f);   // "Aperture CRM" by the mark
        public static readonly TypeToken Hero = new TypeToken(InterSemiBold, FallbackSemibold, 24f);        // brand headline
        public static readonly TypeToken Tagline = new TypeToken(Inter, FallbackFamily, 10f);              // under the headline
        public static readonly TypeToken Display = new TypeToken(InterSemiBold, FallbackSemibold, 20f);     // "Sign in"
        public static readonly TypeToken FieldLabel = new TypeToken(InterMedium, FallbackFamily, 9f);       // labels on the sign-in form
        public static readonly TypeToken ButtonLarge = new TypeToken(InterSemiBold, FallbackSemibold, 10.5f); // Sign in button
        // Phase 2 components (UI Guide, Planned screens)
        public static readonly TypeToken PillStruck = new TypeToken(InterSemiBold, FallbackSemibold, 8f, FontStyle.Strikeout);  // "Voided"
        public static readonly TypeToken Chip = new TypeToken(Inter, FallbackFamily, 8.625f);                  // 11.5 px quick-select chip
        public static readonly TypeToken ChipStrong = new TypeToken(InterSemiBold, FallbackSemibold, 8.625f);  // the selected chip
        public static readonly TypeToken FieldError = new TypeToken(InterMedium, FallbackFamily, 8.25f);       // 11 px red text under a field
        public static readonly TypeToken PanelTitle = new TypeToken(InterSemiBold, FallbackSemibold, 12f);     // 16 px side panel title
        public static readonly TypeToken BigNum = new TypeToken(InterMedium, FallbackFamily, 22.5f);          // 30 px Home number
        public static readonly TypeToken BigNumLabel = new TypeToken(Inter, FallbackFamily, 9f);              // 12 px its label
        public static readonly TypeToken BigNumChange = new TypeToken(Inter, FallbackFamily, 7.875f);         // 10.5 px its change line
        // Phase 3: sign-in lockup and the light sidebar (UI Guide "Sign in", "Shell")
        public static readonly TypeToken WordmarkLarge = new TypeToken(Mono, FallbackMono, 16.5f);                // 22 px lockup on the brand panel
        public static readonly TypeToken LockupCaption = new TypeToken(InterSemiBold, FallbackSemibold, 6.375f);   // 8.5 px "CRM FOR CAMERA STORES"
        public static readonly TypeToken NavTile = new TypeToken(InterMedium, FallbackFamily, 8.625f);            // 11.5 px tile label
        public static readonly TypeToken SmallStrong = new TypeToken(InterSemiBold, FallbackSemibold, 9f);        // 12 px plan and user names
        public static readonly TypeToken Small = new TypeToken(Inter, FallbackFamily, 7.875f);                    // 10.5 px plan and role lines
        // Phase 4: Home greeting, links, the customer panel's summary row
        public static readonly TypeToken HeroTitle = new TypeToken(InterSemiBold, FallbackSemibold, 21f);      // 28 px "Good morning, Maria"
        public static readonly TypeToken Link = new TypeToken(Inter, FallbackFamily, 8.625f, FontStyle.Underline);   // 11.5 px "Open Follow-ups"
        public static readonly TypeToken SummaryValue = new TypeToken(InterSemiBold, FallbackSemibold, 10.5f);  // 14 px values in the summary row
        public static readonly TypeToken TotalValue = new TypeToken(Inter, FallbackSemibold, 13.5f, FontStyle.Bold);   // 18 px sale total
        public static readonly TypeToken Wordmark = new TypeToken(Mono, FallbackMono, 11.25f);   // "aperture": JetBrains Mono Medium, 15 px
        public static readonly string[] FontFiles = { "Inter-Regular.ttf", "Inter-Medium.ttf", "Inter-SemiBold.ttf", "Inter-Bold.ttf" };
        public static readonly string[] MonoFontFiles = { "JetBrainsMono-Medium.ttf" };
        public const string FontFolder = "Fonts";

        // ---------------- Spacing (px) ----------------
        public const int S1 = 4, S2 = 8, S3 = 12, S4 = 16, S5 = 20;   // S5 is the page gutter

        // ---------------- Radius (px) ----------------
        public const int RControl = 6, RCard = 10, RDialog = 12;

        // ---------------- Sizes (logical px at 96 DPI; UiKit multiplies by DeviceDpi / 96) ----------------
        public const int WSidebar = 196, HTop = 60, HInput = 30, HRow = 36;
        public const int PadInput = 8;                        // text inset inside a painted input frame
        public const int FocusRing = 3;                       // amber-soft halo outside a focused input (the 2 px FocusRingColor edge is inside it)
        public const int FocusEdge = 2;                       // the focus ring's own width (D3)
        public const int HButton = 34, HPagerButton = 28, HChip = 28, HFilterChip = 26, HPill = 22, Avatar = 24;
        public const int ChipGap = 6;                         // space between quick-select chips (UI Guide .chips gap)
        public const int Check = 16;                          // painted check box and radio dot
        public const int TopInset = 6;                        // page title below the top edge of the content area
        public const int HNavGroup = 30, AccentBar = 3, HTab = 36;
        public const int WPagerSize = 64, WPagerPrev = 84, WPagerNext = 64, WPagerPill = 30;
        // Sign-in form: larger fields (UI Guide mock)
        public const int HInputLarge = 40, RInputLarge = 8, PadInputLarge = 12, HButtonLarge = 44, WSignIn = 360;
        public const int MarkLarge = 32, MarkSmall = 22;      // Aperture mark on the brand panel and in the sidebar
        public const int BrandRing = 220, BrandRingStroke = 22, BrandDot = 16;   // the one ring on the brand panel
        // Side panel, timeline, Home numbers
        public const int WSidePanel = 440, SlideMs = 160, PanelShadow = 24;   // panel width, slide-in time, shadow on the veil
        public const int WSidePanelWide = 560;                              // a panel that holds a table: the graph detail (Revisions R3)
        public const int WChartTip = 280, ChartTipOffset = 14;              // the hover card on a graph: widest, gap from the mouse
        public const int PanelPadX = 18, PanelPadTop = 16;                  // header and body insets (UI Guide .sp-h, .sp-b)
        public const int HTimelineRow = 54, TimelineDot = 8;                // one timeline entry, its dot
        public const int HBigNums = 80, BigNumGap = 18;                     // the Home number row, space either side of a divider
        // Light sidebar shell
        public const int WSidebarLight = 232, WSidebarCollapsed = 64, SidebarPad = 12;   // sidebar width open and collapsed, inner gutter
        public const int HTile = 58, TileGap = 6, TileIcon = 18, NavIcon = 15;            // nav tiles and their icons
        public const int HShortcut = 28, Dot = 7, HNavPill = 32;                           // shortcut rows, their dot, Insights pills
        public const int HTopBar = 44, BellSize = 28, BellDot = 6;                          // the bar above every screen
        public const int LockupMark = 40, BigMark = 300, BigMarkOffsetX = 96, BigMarkOffsetY = 80;   // sign-in brand panel
        public const int BarHeight = 5;                                                     // the plan card's bar
        public const int HKeyValue = 24, WKey = 118;                       // Details rows in a panel: row height, label column
        public const int HSummary = 54, AvatarLarge = 36;                  // the panel's summary row, the header avatar
        public const int HSmallButton = 26;
        public const int Star = 26, StarGap = 6;                           // the feedback rating                                // one action inside a list row
        public const int PageSizeDefault = 25;
        public static readonly int[] PageSizes = { 25, 50, 100 };
        public const int PickerSize = 8;
        public const int SearchDebounceMs = 250;
    }
}
