using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using Aperture_CRM.Views.Shared.Base;
using static Aperture_CRM.Views.Shared.Components.BigNumbers;
using static Aperture_CRM.Themes.ChartTheme;
using static Aperture_CRM.Views.Shared.Components.ChipGroup;
using static Aperture_CRM.Views.Shared.Components.FilterChips;
using static Aperture_CRM.Views.Shared.Components.NavShell;
using static Aperture_CRM.Views.Shared.Components.Pager;
using static Aperture_CRM.Views.Shared.Components.SearchPicker;
using static Aperture_CRM.Views.Shared.Components.SidePanelLook;
using static Aperture_CRM.Views.Shared.Components.StarRating;
using static Aperture_CRM.Views.Shared.Components.TabStrip;
using static Aperture_CRM.Views.Shared.Components.TimelineView;
using Aperture_CRM.Models.AdminClient.StoreAdministration;
using Aperture_CRM.Models.Manager.ReportsAndAnalytics;
using Aperture_CRM.Models.Shared.Auth;
using Aperture_CRM.Models.Shared.Common;
using Aperture_CRM.Models.Shared.MessageStaff;
using Aperture_CRM.Models.Shared.ReportsAndAnalytics;
using Aperture_CRM.Models.SuperAdmin.PlatformAdministration;

namespace Aperture_CRM.Themes
{
    /// <summary>
    /// FILE 3 · the one component styler (UI Guide "Component rules"). Apply(root) walks the plain
    /// designer controls, applies the type rule, then the role rule named by the control's Tag, and
    /// attaches the shared behaviors. It never changes Dock, Anchor, size or Visible of a designer
    /// control. All values come from Tokens.
    ///
    /// Sharp at any scale: the app is Per-Monitor V2 DPI aware (app.manifest + App.config). Every
    /// token is a logical 96-DPI pixel; UiTheme multiplies it by the control's DeviceDpi / 96 (Px) and
    /// builds fonts in whole device pixels (Font). When a window moves to a monitor with another
    /// scale, Apply runs again on the whole window.
    /// </summary>
    public static partial class UiTheme
    {
        // =====================================================================================
        // DPI: logical pixels to device pixels
        // =====================================================================================
        /// <summary>The DPI the control is drawn at (96 = 100 %, 144 = 150 %, 168 = 175 %).</summary>
        public static int Dpi(Control c) => c == null ? 96 : Math.Max(96, c.DeviceDpi);

        /// <summary>A token in logical pixels, in this control's device pixels.</summary>
        public static int Px(Control c, float logical) => (int)Math.Round(logical * Dpi(c) / 96f);

        internal static Padding Pad(Control c, int left, int top, int right, int bottom) =>
            new Padding(Px(c, left), Px(c, top), Px(c, right), Px(c, bottom));

        /// <summary>High-quality drawing for every custom shape; text goes through TextRenderer (GDI, ClearType).</summary>
        internal static void Hq(Graphics g)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
        }

        // =====================================================================================
        // Fonts
        // =====================================================================================
        private static readonly PrivateFontCollection Collection = new PrivateFontCollection();
        private static readonly Dictionary<string, Font> FontCache = new Dictionary<string, Font>();
        private static bool _interLoaded, _monoLoaded;

        [DllImport("gdi32.dll", CharSet = CharSet.Unicode)]
        private static extern int AddFontResourceEx(string lpszFilename, uint fl, IntPtr pdv);
        private const uint FR_PRIVATE = 0x10;

        /// <summary>
        /// Registers the bundled fonts for this process, twice each: in a PrivateFontCollection (for
        /// everything .NET draws) and with AddFontResourceEx(FR_PRIVATE) (for TextBox, ComboBox and
        /// DateTimePicker, which Windows draws). Inter is the app font; JetBrains Mono Medium is only the
        /// "aperture" wordmark. A missing file falls back (Segoe UI, Consolas). Each step is written to
        /// the debug output, so a run shows which fonts loaded.
        /// </summary>
        public static void LoadFonts()
        {
            var folder = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, Tokens.FontFolder);
            var inter = LoadFontFiles(folder, Tokens.FontFiles);
            var mono = LoadFontFiles(folder, Tokens.MonoFontFiles);
            _interLoaded = inter > 0 && Collection.Families.Any(f => f.Name == Tokens.Inter);
            _monoLoaded = mono > 0 && Collection.Families.Any(f => f.Name == Tokens.Mono);
            System.Diagnostics.Debug.WriteLine($"[Aperture fonts] Inter: {(_interLoaded ? "loaded" : "NOT loaded, using " + Tokens.FallbackFamily)} ({inter}/{Tokens.FontFiles.Length} files)");
            System.Diagnostics.Debug.WriteLine($"[Aperture fonts] JetBrains Mono: {(_monoLoaded ? "loaded" : "NOT loaded, using " + Tokens.FallbackMono)} ({mono}/{Tokens.MonoFontFiles.Length} files)");
            System.Diagnostics.Debug.WriteLine("[Aperture fonts] families: " + string.Join(", ", Collection.Families.Select(f => f.Name)));
        }

        private static int LoadFontFiles(string folder, IEnumerable<string> files)
        {
            var loaded = 0;
            foreach (var file in files)
            {
                var path = Path.Combine(folder, file);
                if (!File.Exists(path))
                {
                    System.Diagnostics.Debug.WriteLine($"[Aperture fonts] missing {path}");
                    continue;
                }
                try
                {
                    Collection.AddFontFile(path);
                    var added = AddFontResourceEx(path, FR_PRIVATE, IntPtr.Zero);   // fonts Windows itself draws
                    System.Diagnostics.Debug.WriteLine($"[Aperture fonts] {file}: PrivateFontCollection ok, AddFontResourceEx = {added}");
                    loaded++;
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"[Aperture fonts] {file}: failed ({ex.Message})");
                }
            }
            return loaded;
        }

        /// <summary>True when Inter loaded; otherwise every token uses Segoe UI.</summary>
        public static bool InterLoaded => _interLoaded;

        /// <summary>True when JetBrains Mono Medium loaded; otherwise the wordmark uses Consolas.</summary>
        public static bool MonoLoaded => _monoLoaded;

        /// <summary>
        /// The font for a type token at this control's DPI, in whole device pixels (points × DPI / 72,
        /// rounded), so glyphs land on the pixel grid at 100 %, 150 % and 175 % alike. Cached.
        /// </summary>
        public static Font Font(TypeToken t, Control c) => FontAt(t, Dpi(c));

        private static Font FontAt(TypeToken t, int dpi)
        {
            var px = Math.Max(1, (int)Math.Round(t.Size * dpi / 72f));
            var key = $"{t.Family}|{px}|{t.Style}";
            if (FontCache.TryGetValue(key, out var cached)) return cached;
            Font font = null;
            if (t.Family == Tokens.Mono ? _monoLoaded : _interLoaded)
            {
                var family = Collection.Families.FirstOrDefault(f => f.Name == t.Family);
                if (family != null && family.IsStyleAvailable(t.Style))
                    font = new Font(family, px, t.Style, GraphicsUnit.Pixel);
            }
            if (font == null) font = new Font(t.Fallback, px, t.Style, GraphicsUnit.Pixel);
            FontCache[key] = font;
            return font;
        }

        internal static Font Body(Control c) => Font(Tokens.Body, c);

        // =====================================================================================
        // Apply
        // =====================================================================================
        private static readonly ConditionalWeakTable<Control, object> Attached = new ConditionalWeakTable<Control, object>();
        internal static readonly object Marker = new object();

        /// <summary>Styles root and every descendant; attaches behaviors once per control. Safe to call again.</summary>
        public static void Apply(Control root)
        {
            if (root == null || IsDesignTime(root)) return;
            if (root is Form form) StyleWindow(form);
            StyleOne(root);
            if (SkipChildren(root)) return;
            foreach (Control child in root.Controls) Apply(child);
            if (!(root is ContainerControl) && !(root is Panel) && !(root is GroupBox) && !(root is TabControl) && !(root is TabPage)) return;
            if (FirstTime(root, "added"))
                root.ControlAdded += (s, e) => Apply(e.Control);   // runtime children (chips, field rows) get styled too
        }

        /// <summary>
        /// True inside the Visual Studio designer. Apply styles nothing there, so the designer shows and saves only what
        /// was set in it, and no font file or token code runs at design time.
        /// </summary>
        public static bool IsDesignTime(Control c)
        {
            if (System.ComponentModel.LicenseManager.UsageMode == System.ComponentModel.LicenseUsageMode.Designtime || InDesignerProcess) return true;
            for (var p = c; p != null; p = p.Parent)
                if (p.Site != null && p.Site.DesignMode) return true;
            return false;
        }

        private static readonly bool InDesignerProcess = IsDesignerProcess();

        private static bool IsDesignerProcess()
        {
            try
            {
                var name = System.Diagnostics.Process.GetCurrentProcess().ProcessName;
                return name.Equals("devenv", StringComparison.OrdinalIgnoreCase) || name.StartsWith("DesignToolsServer", StringComparison.OrdinalIgnoreCase);
            }
            catch (InvalidOperationException) { return false; }
        }

        /// <summary>Controls that draw themselves (Tag "own", e.g. the Messages pill composer) keep their children as they made them.</summary>
        private static bool SkipChildren(Control c) =>
            RoleOf(c) == "own" || c is DataGridView || c is NumericUpDown || c is ComboBox || c is DateTimePicker || c is TextBoxBase || c is ButtonBase;

        internal static bool FirstTime(Control c, string what)
        {
            if (!Attached.TryGetValue(c, out var bag)) { bag = new HashSet<string>(); Attached.Add(c, bag); }
            return ((HashSet<string>)bag).Add(what);
        }

        public static string RoleOf(Control c) => (c?.Tag as string)?.Trim().ToLowerInvariant();

        /// <summary>The panel a control sits in that changes its look: the login's "brand" or "signin" side.</summary>
        private static string Context(Control c)
        {
            for (var p = c.Parent; p != null; p = p.Parent)
            {
                var r = RoleOf(p);
                if (r == "brand" || r == "signin") return r;
                if (r == "panel-header") return "panel";
            }
            return null;
        }

        private static void StyleOne(Control c)
        {
            var role = RoleOf(c);
            if (c is Label label) label.UseMnemonic = false;   // "Lens & Light": an & is text, never a shortcut underline
            StyleType(c, role);
            StyleRole(c, role);
        }

        // =====================================================================================
        // Window frame: icon, Windows 11 caption colors and rounded corners, DPI changes
        // =====================================================================================
        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int value, int size);
        private const int DWMWA_USE_IMMERSIVE_DARK_MODE = 20, DWMWA_USE_IMMERSIVE_DARK_MODE_OLD = 19,
                          DWMWA_WINDOW_CORNER_PREFERENCE = 33, DWMWA_BORDER_COLOR = 34, DWMWA_CAPTION_COLOR = 35, DWMWA_TEXT_COLOR = 36,
                          DWMWCP_ROUND = 2;

        private static Icon _appIcon;

        /// <summary>The Aperture mark (16, 24, 32, 48 and 256 px), embedded in the exe.</summary>
        public static Icon AppIcon
        {
            get
            {
                if (_appIcon != null) return _appIcon;
                using (var s = Assembly.GetExecutingAssembly().GetManifestResourceStream("Aperture.ico"))
                    if (s != null) _appIcon = new Icon(s);
                return _appIcon;
            }
        }

        private static void StyleWindow(Form f)
        {
            if (!FirstTime(f, "window")) return;
            if (AppIcon != null) f.Icon = AppIcon;
            if (f.IsHandleCreated) ApplyFrame(f);
            f.HandleCreated += (s, e) => ApplyFrame(f);
            // Moved to a monitor with another scale: Windows Forms rescales the layout, then UiKit
            // re-applies every token at the new DPI (fonts, paddings, radii, row heights).
            f.DpiChanged += (s, e) => f.BeginInvoke(new Action(() => { Apply(f); f.Invalidate(true); }));
        }

        private static int ColorRef(Color c) => c.R | (c.G << 8) | (c.B << 16);

        /// <summary>
        /// Windows 11: an espresso caption with latte text, light caption buttons (immersive dark mode,
        /// so the minimize/close glyphs stay visible on espresso), rounded corners and a neutral grey window edge.
        /// Windows 10 ignores these attributes, so the call fails silently and the default frame stays.
        /// </summary>
        private static void ApplyFrame(Form f)
        {
            try
            {
                var on = 1;
                if (DwmSetWindowAttribute(f.Handle, DWMWA_USE_IMMERSIVE_DARK_MODE, ref on, 4) != 0)
                    DwmSetWindowAttribute(f.Handle, DWMWA_USE_IMMERSIVE_DARK_MODE_OLD, ref on, 4);
                var round = DWMWCP_ROUND;
                DwmSetWindowAttribute(f.Handle, DWMWA_WINDOW_CORNER_PREFERENCE, ref round, 4);
                var caption = ColorRef(Tokens.Espresso);
                DwmSetWindowAttribute(f.Handle, DWMWA_CAPTION_COLOR, ref caption, 4);
                var text = ColorRef(Tokens.OnDark);
                DwmSetWindowAttribute(f.Handle, DWMWA_TEXT_COLOR, ref text, 4);
                // a quiet grey edge, not the Windows accent colour (amber on some PCs, which made dialogs look like warnings)
                var border = ColorRef(Tokens.LineStrong);
                DwmSetWindowAttribute(f.Handle, DWMWA_BORDER_COLOR, ref border, 4);
            }
            catch (DllNotFoundException) { }
            catch (EntryPointNotFoundException) { }
        }

        // =====================================================================================
        // Type rules
        // =====================================================================================
        private static void StyleType(Control c, string role)
        {
            if (c.Parent is TableLayoutPanel cells) SetCellGap(c, cells, role);
            switch (c)
            {
                case Form f:
                    f.BackColor = FooterOf(f) != null ? Tokens.Surface : Tokens.Page;   // dialogs: white body, shaded footer
                    StyleFooter(FooterOf(f));
                    f.ForeColor = Tokens.Text;
                    f.Font = Body(f);
                    DoubleBuffer(f);
                    break;
                case UserControl u:
                    u.BackColor = Tokens.Page;
                    u.ForeColor = Tokens.Text;
                    u.Font = Body(u);
                    if (u.Controls.Cast<Control>().Any(x => RoleOf(x) == "top"))
                        u.Padding = Pad(u, Tokens.S5, 0, Tokens.S5, Tokens.S5);   // page gutter round the view
                    DoubleBuffer(u);
                    break;
                case DataGridView g:
                    StyleGrid(g);
                    break;
                case TabControl t:
                    StyleTabs(t);
                    break;
                case TabPage p:
                    p.UseVisualStyleBackColor = false;
                    p.BackColor = Tokens.Page;
                    p.ForeColor = Tokens.Text;
                    break;
                case TextBox tb when role != "search" && role != "nav-search":
                    StyleInput(tb);
                    break;
                case ComboBox cb when role != "picker":
                    StyleInput(cb);
                    break;
                case DateTimePicker dp:
                    StyleInput(dp);
                    break;
                case NumericUpDown nu:
                    StyleInput(nu);
                    break;
                case Label l when role == null && RoleOf(l.Parent) == "kpi":
                    break;   // the kpi role styles its own caption and value
                case Label l when role == null:
                    l.Font = Body(l);
                    l.ForeColor = IsOnDark(l) ? Tokens.OnDark : Tokens.Text;
                    l.BackColor = Color.Transparent;
                    break;
                case CheckBox sw when role == "switch":
                    StyleSwitch(sw);
                    break;
                case CheckBox ch when ch.Appearance == Appearance.Normal:
                    StyleCheck(ch);
                    break;
                case RadioButton rb when role == null && !(rb.Parent?.Tag is string):
                    StyleCheck(rb);
                    break;
                case Button b when role == null:
                    StyleButton(b, "secondary");
                    break;
                case GroupBox gb:
                    gb.Font = Font(Tokens.Label, gb);
                    gb.ForeColor = Tokens.Muted;
                    break;
            }
        }

        /// <summary>A dialog's footer: the bottom-docked panel that holds its primary (or danger) button.</summary>
        private static Panel FooterOf(Form f) =>
            f.Controls.OfType<Panel>().FirstOrDefault(p => p.Dock == DockStyle.Bottom
                && p.Controls.OfType<ButtonBase>().Any(b => RoleOf(b) == "primary" || RoleOf(b) == "danger"));

        private static void StyleFooter(Panel p)
        {
            if (p == null) return;
            p.BackColor = Tokens.Page;
            if (!FirstTime(p, "footer")) return;
            p.Paint += (s, e) => { using (var pen = new Pen(Tokens.Line)) e.Graphics.DrawLine(pen, 0, 0, p.Width, 0); };
        }

        // =====================================================================================
        // Role rules
        // =====================================================================================
        private static void StyleRole(Control c, string role)
        {
            var context = Context(c);
            switch (role)
            {
                case null: return;
                case "brand": StyleBrand((Panel)c); return;
                case "signin": c.BackColor = Tokens.Surface; c.ForeColor = Tokens.Text; return;
                case "sidebar": StyleSidebar(c); return;
                case "nav-search": StyleNavSearch((TextBox)c); return;
                case "nav-tiles": c.BackColor = Color.Transparent; return;
                case "nav-tile": StyleNavItem((ButtonBase)c, NavKind.Tile); return;
                case "nav-shortcut": StyleNavItem((ButtonBase)c, NavKind.Shortcut); return;
                case "nav-pill": StyleNavItem((ButtonBase)c, NavKind.Pill); return;
                case "nav-row": StyleNavItem((ButtonBase)c, NavKind.Row); return;   // U2 sidebar list
                case "top-search": StyleTopSearch((ButtonBase)c); return;           // U2 top bar: opens the command bar
                case "nav-heading":
                    c.Font = Font(Tokens.Section, c);
                    c.ForeColor = Tokens.Muted;
                    c.BackColor = Color.Transparent;
                    FirstTime(c, "navheading");   // sentence case since U1
                    return;
                case "nav-list": c.BackColor = Color.Transparent; return;
                case "plan-card": StyleCardFace(c, Tokens.Surface, Tokens.Line); return;
                case "plan-bar": StyleBar(c); return;
                case "user-card": StyleCardFace(c, Tokens.Espresso, Color.Empty); return;
                case "avatar": StyleAvatar((Label)c); return;
                case "user-menu": StyleIconButton((ButtonBase)c, Icons.More, onDark: true, framed: false); return;
                case "collapse": StyleIconButton((ButtonBase)c, Icons.Collapse, onDark: false, framed: false); return;
                case "bell": StyleIconButton((ButtonBase)c, Icons.Bell, onDark: false, framed: true); return;
                case "wordmark":
                    c.Font = Font(Context(c) == "brand" ? Tokens.WordmarkLarge : Tokens.Wordmark, c);
                    c.ForeColor = IsOnDark(c) ? Tokens.OnDark : Tokens.Text;
                    c.BackColor = Color.Transparent;
                    return;
                case "lockup-caption": StyleSpacedCaps((Label)c); return;
                case "topbar": StylePanelPart(c, Tokens.Surface, lineAtTop: false); return;
                case "crumb": StyleCrumb((Label)c); return;
                case "updated":
                    c.Font = Font(Tokens.Caption, c);
                    c.ForeColor = Tokens.Good.Fore;
                    c.BackColor = Color.Transparent;
                    return;
                case "sync-issues":   // Revisions R1: the red "2 sync issues" link in the top bar
                    c.Font = Font(Tokens.CaptionStrong, c);
                    c.ForeColor = Tokens.Error;
                    c.BackColor = Color.Transparent;
                    return;
                case "nav": StyleNav((Button)c); return;
                case "group": StyleNavGroup((Label)c); return;
                case "top":
                    // The title sits TopInset under the top edge (Padding re-anchors the designer's labels by exactly
                    // that much); the actions area lines its buttons up with the title.
                    c.BackColor = Tokens.Page;
                    c.Padding = Pad(c, 0, Tokens.TopInset, 0, Tokens.S2);
                    foreach (var flow in c.Controls.OfType<FlowLayoutPanel>()) flow.Padding = Pad(flow, 0, Tokens.S3 - Tokens.TopInset, 0, 0);
                    return;
                case "tools":
                    c.BackColor = Tokens.Page;
                    return;
                case "card": StyleCard(c); return;
                case "surface": c.BackColor = Tokens.Surface; c.ForeColor = Tokens.Text; return;   // plain white area, no frame
                case "kpi": StyleKpi(c); return;
                case "primary":
                case "secondary":
                case "ghost":
                case "danger":
                case "current":   // the current page in a pager
                    if (c is ButtonBase bb) StyleButton(bb, role);
                    return;
                case "reveal": StyleReveal((Button)c); return;
                case "close":   // the ✕ of a side panel: a ghost button with a drawn cross (a text ✕ gets ClearType color fringes)
                    if (c is ButtonBase cross) { StyleButton(cross, "ghost"); CloseButtons.Remove(cross); CloseButtons.Add(cross, Marker); }
                    return;
                case "search": StyleSearch((TextBox)c); return;
                case "pager": StylePager((FlowLayoutPanel)c); return;
                case "picker": StylePicker((ComboBox)c); return;
                case "chips": StyleChipHost((FlowLayoutPanel)c); return;
                case "filter-chips": StyleFilterHost((FlowLayoutPanel)c); return;
                case "segmented": StyleSegmented((FlowLayoutPanel)c); return;
                case "hint":
                    StyleHint((Label)c);
                    if (context == "signin") ((Label)c).TextAlign = ContentAlignment.MiddleCenter;   // under the Sign in button
                    return;
                case "title":
                    // brand side: the headline; sign-in side: "Sign in"; elsewhere: the page title
                    c.Font = Font(context == "brand" ? Tokens.Hero : context == "signin" ? Tokens.Display
                                : context == "panel" ? Tokens.PanelTitle : Tokens.Title, c);
                    c.ForeColor = IsOnDark(c) ? Tokens.OnDark : Tokens.Text;
                    c.BackColor = Color.Transparent;
                    return;
                case "subtitle":
                    c.Font = Font(context == "brand" ? Tokens.Tagline : context == "signin" ? Tokens.Body
                                : IsOnDark(c) || RoleOf(c.Parent) == "plan-card" ? Tokens.Small : Tokens.Caption, c);
                    c.ForeColor = IsOnDark(c) ? Tokens.OnDarkMuted : Tokens.Muted;
                    c.BackColor = Color.Transparent;
                    return;
                case "field":
                    // brand side: the product name by the mark; sign-in side: 9 pt field labels
                    var inCard = c.Parent != null && (UserCards.TryGetValue(c.Parent, out _) || RoleOf(c.Parent) == "user-card"
                                                      || RoleOf(c.Parent) == "plan-card");
                    c.Font = Font(context == "brand" ? Tokens.BrandName : context == "signin" ? Tokens.FieldLabel
                                : inCard ? Tokens.SmallStrong : Tokens.Label, c);
                    c.ForeColor = context == "brand" || (inCard && IsOnDark(c)) ? Tokens.OnDark : IsOnDark(c) ? Tokens.OnDarkMuted : Tokens.Text;
                    c.BackColor = Color.Transparent;
                    return;
                case "message":
                    c.Font = Body(c);
                    c.BackColor = Color.Transparent;
                    if (c.ForeColor != Tokens.Good.Fore) c.ForeColor = Tokens.Danger;
                    return;
                case "badge": StyleBadge((Label)c); return;
                case "section":   // a group heading inside a form: small caps, muted, under a full-width divider
                    c.Font = Font(Tokens.Section, c);
                    c.ForeColor = Tokens.Muted;
                    c.BackColor = Color.Transparent;
                    if (FirstTime(c, "section"))
                    {
                        var parent = c.Parent;   // sentence case since U1
                        if (parent != null && FirstTime(parent, "sectionlines"))
                            parent.Paint += (s, e) =>
                            {
                                foreach (var l in parent.Controls.OfType<Label>().Where(x => RoleOf(x) == "section" && x.Visible))
                                {
                                    var y = l.Top - Px(l, Tokens.S2);
                                    using (var pen = new Pen(Tokens.Line)) e.Graphics.DrawLine(pen, l.Left, y, parent.ClientSize.Width - l.Left, y);
                                }
                            };
                    }
                    return;
                case "mark": StyleMark(c); return;
                case "status-pill": StyleStatusPill((Label)c); return;
                case "hero-title":   // Home: "Good morning, Maria"
                    c.Font = Font(Tokens.HeroTitle, c);
                    c.ForeColor = Tokens.Text;
                    c.BackColor = Color.Transparent;
                    return;
                case "hero-subtitle":
                    c.Font = Body(c);
                    c.ForeColor = Tokens.Muted;
                    c.BackColor = Color.Transparent;
                    return;
                case "card-title":
                    c.Font = Font(Tokens.CardTitle, c);   // U1: the display face
                    c.ForeColor = Tokens.Text;
                    c.BackColor = Color.Transparent;
                    return;
                case "count-chip": StyleCountChip((Label)c); return;
                case "line-head":   // "Item  Qty  Amount" over the sale lines
                    c.Font = Font(Tokens.CaptionStrong, c);
                    c.ForeColor = Tokens.Muted;
                    c.BackColor = Color.Transparent;
                    return;
                case "total-row":   // a thin line above "Total · 2 lines   ₱96,340.00"
                    c.BackColor = Color.Transparent;
                    if (FirstTime(c, "totalrow"))
                        c.Paint += (s, e) => { using (var line = new SolidBrush(Tokens.Line)) e.Graphics.FillRectangle(line, 0, 0, c.Width, 1); };
                    return;
                case "total-caption":
                    c.Font = Body(c);
                    c.ForeColor = Tokens.Muted;
                    c.BackColor = Color.Transparent;
                    return;
                case "total-value":
                    c.Font = Font(Tokens.TotalValue, c);
                    c.ForeColor = Tokens.Text;
                    c.BackColor = Color.Transparent;
                    return;
                case "link": StyleLink((Label)c); return;
                case "callout": StyleCallout(c); return;
                case "callout-info": StyleCalloutInfo(c); return;
                case "insight": StyleInsight((Label)c); return;
                case "chart-type": StyleChartType((Label)c); return;
                case "stars": StyleStars(c); return;
                case "summary": StyleSummary(c); return;
                case "kv": StyleKeyValues(c); return;
                case "field-error": StyleFieldError((Label)c); return;
                case "section-label":   // DETAILS, ITEMS, HISTORY: small gray caps, no divider
                    c.Font = Font(Tokens.Section, c);
                    c.ForeColor = Tokens.Muted;
                    c.BackColor = Color.Transparent;
                    FirstTime(c, "sectionlabel");   // sentence case since U1
                    return;
                case "timeline": StyleTimeline(c); return;
                case "bignums": StyleBigNums(c); return;
                case "sidepanel": StyleSidePanel(c); return;
                case "panel-header": StylePanelPart(c, Tokens.Surface, lineAtTop: false); return;
                case "panel-body": c.BackColor = Tokens.Surface; c.ForeColor = Tokens.Text; return;
                case "panel-footer": StylePanelPart(c, Tokens.Page, lineAtTop: true); return;
                case "filter-chip": return;   // built and painted by ShowFilters
                case "pager-text": return;    // styled by SizePager
            }
        }

        /// <summary>The Aperture mark (an amber aperture ring with a dot), drawn to fit its control.</summary>
        private static void StyleMark(Control c)
        {
            c.BackColor = Color.Transparent;
            if (!FirstTime(c, "mark")) return;
            c.Paint += (s, e) => DrawMark(e.Graphics, new Rectangle(0, 0, c.Width, c.Height), IsOnDark(c) ? Tokens.OnDark : Tokens.Espresso);
        }

        /// <summary>The Aperture mark (01 Documentation\Brand): the open aperture stroke and the amber dot.</summary>
        private static void DrawMark(Graphics g, Rectangle box, Color stroke, Color? dot = null)
        {
            var size = Math.Min(box.Width, box.Height);
            var area = new RectangleF(box.X + (box.Width - size) / 2f, box.Y + (box.Height - size) / 2f, size, size);
            DrawIcon(g, Icons.Mark, area, stroke, dot ?? Tokens.Amber);
        }
    }
}
