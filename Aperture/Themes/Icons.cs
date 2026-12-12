namespace Aperture_CRM.Themes
{
    /// <summary>One stroke or fill of an icon, in SVG path syntax inside the icon's square box.</summary>
    public sealed class IconPart
    {
        public IconPart(string path, float stroke, bool filled = false, bool accent = false)
        {
            Path = path; Stroke = stroke; Filled = filled; Accent = accent;
        }

        public string Path { get; }
        /// <summary>Line width in box units (0 for a fill).</summary>
        public float Stroke { get; }
        public bool Filled { get; }
        /// <summary>Drawn in the accent color (the amber dot of the mark).</summary>
        public bool Accent { get; }
    }

    /// <summary>An icon: its box size (16 for the UI icons, 240 for the mark) and its parts.</summary>
    public sealed class IconToken
    {
        public IconToken(float box, params IconPart[] parts) { Box = box; Parts = parts; }
        public float Box { get; }
        public IconPart[] Parts { get; }
    }

    /// <summary>
    /// FILE 2 · the icon shapes from the UI Guide's symbol sheet (16 × 16 box, 1.4 strokes) and the Aperture
    /// mark from 01 Documentation\Brand (240 × 240). UiKit draws them at any DPI; colors come from Tokens.
    /// </summary>
    public static class Icons
    {
        private const float S = 1.4f;

        public static readonly IconToken Mark = new IconToken(240f,
            new IconPart("M184.2 76C176.477 62.6238 165.37 51.5158 151.994 43.7923C138.618 36.0688 123.445 32.0018 108 32L36 208M108 32V208C123.445 207.998 138.618 203.931 151.994 196.208C165.37 188.484 176.477 177.376 184.2 164", 18f),
            new IconPart("M200 134C207.732 134 214 127.732 214 120C214 112.268 207.732 106 200 106C192.268 106 186 112.268 186 120C186 127.732 192.268 134 200 134Z", 0f, filled: true, accent: true));

        public static readonly IconToken Search = new IconToken(16f,
            new IconPart("M2 7a5 5 0 1 0 10 0a5 5 0 1 0 -10 0z", 1.6f),
            new IconPart("M11 11 14.5 14.5", 1.6f));

        public static readonly IconToken Home = new IconToken(16f, new IconPart("M2.5 7.2 8 2.8l5.5 4.4V13.5H9.8V10H6.2v3.5H2.5z", S));
        public static readonly IconToken Flag = new IconToken(16f, new IconPart("M3.5 14.5V2M3.5 2.8h8.5L10 5.9l2 3.1H3.5", S));
        public static readonly IconToken Users = new IconToken(16f,
            new IconPart("M3.6 5.5a2.4 2.4 0 1 0 4.8 0a2.4 2.4 0 1 0 -4.8 0z", S),
            new IconPart("M1.6 13.6c.6-2.4 2.2-3.6 4.4-3.6s3.8 1.2 4.4 3.6M11 3.4a2.2 2.2 0 0 1 0 4.3M12 10.2c1.4.4 2.2 1.5 2.5 3.4", S));
        public static readonly IconToken Receipt = new IconToken(16f, new IconPart("M3.5 1.8h9v12.6l-1.5-1-1.5 1-1.5-1-1.5 1-1.5-1-1.5 1zM6 5.2h4M6 8.2h4", S));
        public static readonly IconToken Chat = new IconToken(16f, new IconPart("M2 3h12v8.4H6.4L3.4 14v-2.6H2z", S));
        public static readonly IconToken Box = new IconToken(16f, new IconPart("M2 4.8 8 2l6 2.8v6.4L8 14l-6-2.8zM2 4.8l6 2.9 6-2.9M8 7.7V14", S));
        public static readonly IconToken Bell = new IconToken(16f, new IconPart("M4 11.5V7a4 4 0 0 1 8 0v4.5l1.2 1.3H2.8zM6.6 14.2a1.5 1.5 0 0 0 2.8 0", S));
        public static readonly IconToken Chart = new IconToken(16f, new IconPart("M2.5 13.5h11M4.6 11V7.2M8 11V3.8M11.4 11V8.6", 1.5f));

        // Not in the guide's sheet; drawn in the same style for the Admin Client's tiles and the sidebar.
        public static readonly IconToken Sliders = new IconToken(16f,
            new IconPart("M2.5 5h3M8.5 5h5M2.5 11h7M12.5 11h1", S),
            new IconPart("M5.5 5a1.5 1.5 0 1 0 3 0a1.5 1.5 0 1 0 -3 0zM9.5 11a1.5 1.5 0 1 0 3 0a1.5 1.5 0 1 0 -3 0z", S));
        public static readonly IconToken Collapse = new IconToken(16f, new IconPart("M8.5 4 4.5 8l4 4M12.5 4 8.5 8l4 4", S));
        public static readonly IconToken Expand = new IconToken(16f, new IconPart("M3.5 4 7.5 8l-4 4M7.5 4 11.5 8l-4 4", S));
        // U2 (redesign spec): Retention, Reports and the store switcher's chevron
        public static readonly IconToken Heart = new IconToken(16f, new IconPart("M8 13.6S2 10 2 6.1A3 3 0 0 1 8 4.6a3 3 0 0 1 6 1.5C14 10 8 13.6 8 13.6z", S));
        public static readonly IconToken File = new IconToken(16f, new IconPart("M3.5 1.8h6l3 3v9.4h-9zM9.5 1.8v3h3M5.8 8.2h4.4M5.8 11h4.4", S));
        public static readonly IconToken UpDown = new IconToken(16f, new IconPart("M5 6.2 8 3.2l3 3M5 9.8l3 3 3-3", S));
        public static readonly IconToken More = new IconToken(16f,
            new IconPart("M2.6 8a1.1 1.1 0 1 0 2.2 0a1.1 1.1 0 1 0 -2.2 0zM6.9 8a1.1 1.1 0 1 0 2.2 0a1.1 1.1 0 1 0 -2.2 0zM11.2 8a1.1 1.1 0 1 0 2.2 0a1.1 1.1 0 1 0 -2.2 0z", 0f, filled: true));
    }
}
