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
using Aperture_CRM.Models;

namespace Aperture_CRM.Core
{
    /// <summary>Implemented by ViewBase: the search box, pager and filter chips report to it.</summary>
    public interface IListHost
    {
        /// <summary>The current search text; grids highlight it in their rows.</summary>
        string Query { get; }
        void OnSearch(string query);
        void OnPage(int page);
        void OnPageSize(int size);
        void OnRemoveFilter(string key);
        void OnClearFilters();
    }

    /// <summary>One option in a searchable picker: main text, a second detail line and an optional pill.</summary>
    public sealed class PickItem
    {
        public PickItem(object value, string text, string detail = null, string pill = null)
        {
            Value = value; Text = text; Detail = detail; Pill = pill;
        }

        public object Value { get; }
        public string Text { get; }
        public string Detail { get; }
        public string Pill { get; }

        /// <summary>The last row of a picker that opens an "add new" dialog instead of picking.</summary>
        internal bool IsAddNew { get; set; }

        /// <summary>Shows the initials avatar before the text (people: "BR  Bea Ramos").</summary>
        public bool ShowInitials { get; set; }

        /// <summary>The chosen item shows its detail inline: "Bea Ramos · 0917 555 0142".</summary>
        public override string ToString() => string.IsNullOrEmpty(Detail) ? Text : $"{Text} · {Detail}";
    }

    /// <summary>The dot before a timeline entry: plain grey, amber (a sale) or red (a complaint).</summary>
    public enum TimelineDot { Plain, Amber, Red }

    /// <summary>One timeline entry: a title, a gray detail line, and on the right the date with a status pill.</summary>
    public sealed class TimelineEntry
    {
        public TimelineEntry(string title, string detail, string when, string status = null,
            TimelineDot dot = TimelineDot.Plain, string statusKind = null, object value = null)
        {
            Title = title; Detail = detail; When = when; Status = status; Dot = dot; StatusKind = statusKind; Value = value;
        }

        public string Title { get; }
        public string Detail { get; }
        public string When { get; }
        public string Status { get; }
        /// <summary>The record the status belongs to ("complaint"), when its word means something else elsewhere.</summary>
        public string StatusKind { get; }
        public TimelineDot Dot { get; }
        public object Value { get; }
        /// <summary>Small buttons under the detail line (the item panel's waitlist): clicking one runs the timeline's act.</summary>
        public string[] Actions { get; set; }
    }

    public enum Trend { Flat, Up, Down }

    /// <summary>One number in the Home row: "₱486k", "Sales this month", "▲ 12% vs October".</summary>
    public sealed class BigNum
    {
        public BigNum(string value, string label, string change = null, Trend trend = Trend.Flat)
        {
            Value = value; Label = label; Change = change; Trend = trend;
        }

        public string Value { get; }
        public string Label { get; }
        public string Change { get; }
        public Trend Trend { get; }
    }

    /// <summary>
    /// FILE 3 · the one component styler (UI Guide "Component rules"). Apply(root) walks the plain
    /// designer controls, applies the type rule, then the role rule named by the control's Tag, and
    /// attaches the shared behaviors. It never changes Dock, Anchor, size or Visible of a designer
    /// control. All values come from Models.Tokens.
    ///
    /// Sharp at any scale: the app is Per-Monitor V2 DPI aware (app.manifest + App.config). Every
    /// token is a logical 96-DPI pixel; UiKit multiplies it by the control's DeviceDpi / 96 (Px) and
    /// builds fonts in whole device pixels (Font). When a window moves to a monitor with another
    /// scale, Apply runs again on the whole window.
    /// </summary>
    public static class UiKit
    {
        // =====================================================================================
        // DPI: logical pixels to device pixels
        // =====================================================================================
        /// <summary>The DPI the control is drawn at (96 = 100 %, 144 = 150 %, 168 = 175 %).</summary>
        public static int Dpi(Control c) => c == null ? 96 : Math.Max(96, c.DeviceDpi);

        /// <summary>A token in logical pixels, in this control's device pixels.</summary>
        public static int Px(Control c, float logical) => (int)Math.Round(logical * Dpi(c) / 96f);

        private static Padding Pad(Control c, int left, int top, int right, int bottom) =>
            new Padding(Px(c, left), Px(c, top), Px(c, right), Px(c, bottom));

        /// <summary>High-quality drawing for every custom shape; text goes through TextRenderer (GDI, ClearType).</summary>
        private static void Hq(Graphics g)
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

        private static Font Body(Control c) => Font(Tokens.Body, c);

        // =====================================================================================
        // Apply
        // =====================================================================================
        private static readonly ConditionalWeakTable<Control, object> Attached = new ConditionalWeakTable<Control, object>();
        private static readonly object Marker = new object();

        /// <summary>Styles root and every descendant; attaches behaviors once per control. Safe to call again.</summary>
        public static void Apply(Control root)
        {
            if (root == null) return;
            if (root is Form form) StyleWindow(form);
            StyleOne(root);
            if (SkipChildren(root)) return;
            foreach (Control child in root.Controls) Apply(child);
            if (!(root is ContainerControl) && !(root is Panel) && !(root is GroupBox) && !(root is TabControl) && !(root is TabPage)) return;
            if (FirstTime(root, "added"))
                root.ControlAdded += (s, e) => Apply(e.Control);   // runtime children (chips, field rows) get styled too
        }

        private static bool SkipChildren(Control c) =>
            c is DataGridView || c is NumericUpDown || c is ComboBox || c is DateTimePicker || c is TextBoxBase || c is ButtonBase;

        private static bool FirstTime(Control c, string what)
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
                          DWMWA_WINDOW_CORNER_PREFERENCE = 33, DWMWA_CAPTION_COLOR = 35, DWMWA_TEXT_COLOR = 36,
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
        /// so the minimize/close glyphs stay visible on espresso) and rounded corners.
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
                case "nav-heading":
                    c.Font = Font(Tokens.Section, c);
                    c.ForeColor = Tokens.Muted;
                    c.BackColor = Color.Transparent;
                    if (FirstTime(c, "navheading")) c.Text = c.Text.ToUpperInvariant();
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
                        c.Text = c.Text.ToUpperInvariant();
                        var parent = c.Parent;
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
                    c.Font = Font(Tokens.BodyStrong, c);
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
                    if (FirstTime(c, "sectionlabel")) c.Text = c.Text.ToUpperInvariant();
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

        // =====================================================================================
        // Icons (Models.Icons): SVG path data drawn with GDI+ at any DPI
        // =====================================================================================
        private static readonly Dictionary<string, GraphicsPath> IconPaths = new Dictionary<string, GraphicsPath>();

        /// <summary>Draws an icon into area (its box scaled to fit) in the stroke color; accent parts in accent.</summary>
        public static void DrawIcon(Graphics g, IconToken icon, RectangleF area, Color stroke, Color? accent = null)
        {
            if (icon == null || area.Width <= 0) return;
            Hq(g);
            var scale = Math.Min(area.Width, area.Height) / icon.Box;
            var state = g.Save();
            g.TranslateTransform(area.X + (area.Width - icon.Box * scale) / 2f, area.Y + (area.Height - icon.Box * scale) / 2f);
            g.ScaleTransform(scale, scale);
            foreach (var part in icon.Parts)
            {
                var path = PathOf(part.Path);
                var color = part.Accent ? (accent ?? stroke) : stroke;
                if (part.Filled)
                    using (var fill = new SolidBrush(color)) g.FillPath(fill, path);
                else
                    using (var pen = new Pen(color, part.Stroke) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round })
                        g.DrawPath(pen, path);
            }
            g.Restore(state);
        }

        private static GraphicsPath PathOf(string data)
        {
            if (IconPaths.TryGetValue(data, out var path)) return path;
            path = ParseSvgPath(data);
            IconPaths[data] = path;
            return path;
        }

        /// <summary>SVG path syntax: M L H V C S A Z, absolute and relative, implicit repeats.</summary>
        private static GraphicsPath ParseSvgPath(string d)
        {
            var tokens = System.Text.RegularExpressions.Regex.Matches(d, @"[MmLlHhVvCcSsAaZz]|-?(?:\d+\.?\d*|\.\d+)(?:[eE][-+]?\d+)?")
                .Cast<System.Text.RegularExpressions.Match>().Select(m => m.Value).ToList();
            var path = new GraphicsPath();
            var i = 0;
            char cmd = 'M';
            PointF cur = PointF.Empty, start = PointF.Empty, lastCtrl = PointF.Empty;
            var prevCubic = false;
            float num() => float.Parse(tokens[i++], System.Globalization.CultureInfo.InvariantCulture);
            bool isNum() => i < tokens.Count && !char.IsLetter(tokens[i][0]);
            while (i < tokens.Count)
            {
                if (char.IsLetter(tokens[i][0])) cmd = tokens[i++][0];
                var rel = char.IsLower(cmd);
                var o = rel ? cur : PointF.Empty;
                switch (char.ToUpperInvariant(cmd))
                {
                    case 'M':
                        cur = new PointF(o.X + num(), o.Y + num());
                        start = cur;
                        path.StartFigure();
                        cmd = rel ? 'l' : 'L';   // further pairs are lines
                        prevCubic = false;
                        break;
                    case 'L':
                    {
                        var to = new PointF(o.X + num(), o.Y + num());
                        path.AddLine(cur, to); cur = to; prevCubic = false;
                        break;
                    }
                    case 'H':
                    {
                        var to = new PointF((rel ? cur.X : 0) + num(), cur.Y);
                        path.AddLine(cur, to); cur = to; prevCubic = false;
                        break;
                    }
                    case 'V':
                    {
                        var to = new PointF(cur.X, (rel ? cur.Y : 0) + num());
                        path.AddLine(cur, to); cur = to; prevCubic = false;
                        break;
                    }
                    case 'C':
                    {
                        var c1 = new PointF(o.X + num(), o.Y + num());
                        var c2 = new PointF(o.X + num(), o.Y + num());
                        var to = new PointF(o.X + num(), o.Y + num());
                        path.AddBezier(cur, c1, c2, to); lastCtrl = c2; cur = to; prevCubic = true;
                        break;
                    }
                    case 'S':
                    {
                        var c1 = prevCubic ? new PointF(2 * cur.X - lastCtrl.X, 2 * cur.Y - lastCtrl.Y) : cur;
                        var c2 = new PointF(o.X + num(), o.Y + num());
                        var to = new PointF(o.X + num(), o.Y + num());
                        path.AddBezier(cur, c1, c2, to); lastCtrl = c2; cur = to; prevCubic = true;
                        break;
                    }
                    case 'A':
                    {
                        float rx = num(), ry = num(); num(); var large = num() != 0; var sweep = num() != 0;
                        var to = new PointF(o.X + num(), o.Y + num());
                        AddSvgArc(path, cur, to, rx, ry, large, sweep);
                        cur = to; prevCubic = false;
                        break;
                    }
                    case 'Z':
                        path.CloseFigure(); cur = start; prevCubic = false;
                        break;
                    default:
                        i++;
                        break;
                }
                if (char.ToUpperInvariant(cmd) == 'Z' && isNum()) cmd = 'L';
            }
            return path;
        }

        /// <summary>An SVG arc (no rotation, which is all the icons use) as a GDI+ arc.</summary>
        private static void AddSvgArc(GraphicsPath path, PointF p0, PointF p1, float rx, float ry, bool large, bool sweep)
        {
            if (rx == 0 || ry == 0) { path.AddLine(p0, p1); return; }
            rx = Math.Abs(rx); ry = Math.Abs(ry);
            double dx = (p0.X - p1.X) / 2.0, dy = (p0.Y - p1.Y) / 2.0;
            var lambda = dx * dx / (rx * rx) + dy * dy / (ry * ry);
            if (lambda > 1) { rx *= (float)Math.Sqrt(lambda); ry *= (float)Math.Sqrt(lambda); }
            var num = rx * rx * ry * ry - rx * rx * dy * dy - ry * ry * dx * dx;
            var den = rx * rx * dy * dy + ry * ry * dx * dx;
            var coef = (large == sweep ? -1 : 1) * Math.Sqrt(Math.Max(0, num / den));
            var cxp = coef * rx * dy / ry;
            var cyp = coef * -ry * dx / rx;
            var cx = cxp + (p0.X + p1.X) / 2.0;
            var cy = cyp + (p0.Y + p1.Y) / 2.0;
            double angle(double ux, double uy) => Math.Atan2(uy, ux) * 180 / Math.PI;
            var start = angle((p0.X - cx) / rx, (p0.Y - cy) / ry);
            var end = angle((p1.X - cx) / rx, (p1.Y - cy) / ry);
            var delta = end - start;
            if (sweep && delta < 0) delta += 360;
            if (!sweep && delta > 0) delta -= 360;
            path.AddArc((float)(cx - rx), (float)(cy - ry), rx * 2, ry * 2, (float)start, (float)delta);
        }

        /// <summary>
        /// Spacing between panels laid out in a TableLayoutPanel (KPI rows, entry + history, login split):
        /// a gap after every column but the last, none on the outer edges, so cards line up with the gutter.
        /// </summary>
        private static void SetCellGap(Control c, TableLayoutPanel cells, string role)
        {
            if (c.GetType() != typeof(Panel)) return;   // plain panels only; field rows keep their own spacing
            var gap = role == "kpi" ? Tokens.S3 : role == "card" ? Tokens.S4 : 0;
            var col = cells.GetColumn(c);
            var last = col + cells.GetColumnSpan(c) >= cells.ColumnCount;
            c.Margin = Pad(c, 0, 0, last ? 0 : gap, role == "kpi" ? Tokens.S3 : 0);
        }

        private static bool IsOnDark(Control c)
        {
            for (var p = c.Parent; p != null; p = p.Parent)
            {
                var r = RoleOf(p);
                if (r == "user-card" || r == "brand") return true;
                if (r == "card" || r == "surface" || r == "signin" || p is Form || p is UserControl) return false;
            }
            return false;
        }

        private static void DoubleBuffer(Control c) =>
            typeof(Control).GetProperty("DoubleBuffered", BindingFlags.Instance | BindingFlags.NonPublic)?.SetValue(c, true, null);

        // =====================================================================================
        // Geometry helpers
        // =====================================================================================
        public static GraphicsPath Rounded(Rectangle r, int radius) => Rounded((RectangleF)r, radius);

        /// <summary>
        /// A 1 px outline drawn with PixelOffsetMode.HighQuality must sit on half pixels to stay one pixel
        /// wide (whole-pixel coordinates would smear it over two pixels). Fills keep whole pixels.
        /// </summary>
        private static RectangleF Half(Rectangle r) => new RectangleF(r.X + 0.5f, r.Y + 0.5f, r.Width, r.Height);

        public static GraphicsPath Rounded(RectangleF r, float radius)
        {
            var path = new GraphicsPath();
            var d = Math.Max(1f, Math.Min(radius * 2, Math.Min(r.Width, r.Height)));
            path.AddArc(r.X, r.Y, d, d, 180, 90);
            path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }

        private static Color ParentBack(Control c)
        {
            for (var p = c.Parent; p != null; p = p.Parent)
                if (p.BackColor != Color.Transparent) return p.BackColor;
            return Tokens.Page;
        }

        // =====================================================================================
        // Cards, KPI tiles, brand panel, badge
        // =====================================================================================
        private static void StyleCard(Control c)
        {
            c.BackColor = Tokens.Surface;
            c.ForeColor = Tokens.Text;
            // Inner padding only for docked content (a grid, a pager). Changing Padding makes Windows Forms
            // re-anchor absolutely placed children, which would push a form's labels onto its fields.
            if (c.Controls.Cast<Control>().Any(x => x.Dock != DockStyle.None)) c.Padding = Pad(c, Tokens.S3, Tokens.S3, Tokens.S3, Tokens.S3);
            DoubleBuffer(c);
            if (!FirstTime(c, "card")) return;
            c.Paint += (s, e) => PaintRoundedFrame(c, e.Graphics, Px(c, Tokens.RCard), Tokens.Line);
            c.Resize += (s, e) => c.Invalidate();
        }

        private static void PaintRoundedFrame(Control c, Graphics g, int radius, Color border)
        {
            Hq(g);
            var rect = new Rectangle(0, 0, c.Width - 1, c.Height - 1);
            using (var path = Rounded(Half(rect), radius))
            using (var outside = new Region(new Rectangle(0, 0, c.Width, c.Height)))
            using (var parent = new SolidBrush(ParentBack(c)))
            using (var pen = new Pen(border))
            {
                outside.Exclude(path);
                g.FillRegion(parent, outside);   // corners show the page behind the card
                g.DrawPath(pen, path);
            }
        }

        private static void StyleKpi(Control c)
        {
            StyleCard(c);
            foreach (var l in c.Controls.OfType<Label>())
            {
                var isValue = l.Name.EndsWith("Value", StringComparison.OrdinalIgnoreCase);
                l.Font = isValue ? Font(Tokens.Kpi, l) : Font(Tokens.Caption, l);   // "Customers" over "45"
                l.ForeColor = isValue ? Tokens.Text : Tokens.Muted;
                l.BackColor = Color.Transparent;
            }
        }

        /// <summary>
        /// Login brand panel: espresso, and ONE ring (220 px, 22 px EspressoRaised stroke) partly off the
        /// bottom-right corner with the 16 px amber dot sitting on the ring's stroke. The mark and the
        /// texts are designer controls (picMark "mark", lblProduct "field", headline "title", tagline "subtitle").
        /// </summary>
        private static void StyleBrand(Panel p)
        {
            p.BackColor = Tokens.Espresso;
            p.ForeColor = Tokens.OnDark;
            // no Padding here: it would re-anchor the designer's labels (see StyleCard)
            DoubleBuffer(p);
            if (!FirstTime(p, "brand")) return;
            p.Resize += (s, e) => p.Invalidate();
            p.Paint += (s, e) =>
            {
                var g = e.Graphics;
                Hq(g);
                // the large faint mark, partly off the bottom-right corner (UI Guide .bigmark)
                var size = Px(p, Tokens.BigMark);
                var box = new Rectangle(p.Width - size + Px(p, Tokens.BigMarkOffsetX), p.Height - size + Px(p, Tokens.BigMarkOffsetY), size, size);
                DrawMark(g, box, Tokens.BigMarkStroke, Tokens.BigMarkDot);
            };
        }

        private static readonly ConditionalWeakTable<Control, object> UserCards = new ConditionalWeakTable<Control, object>();

        /// <summary>
        /// The sidebar footer (name, store and branch, role · plan badge) on a raised rounded card.
        /// It is the bottom-docked panel of the sidebar that holds the badge.
        /// </summary>
        private static void StyleUserCard(Panel p)
        {
            if (p == null) return;
            p.BackColor = Tokens.Espresso;
            DoubleBuffer(p);
            if (!FirstTime(p, "usercard")) return;
            UserCards.Add(p, Marker);
            p.Paint += (s, e) =>
            {
                var labels = p.Controls.OfType<Label>().Where(l => l.Visible).ToList();
                if (labels.Count == 0) return;
                var g = e.Graphics;
                Hq(g);
                var pad = Px(p, Tokens.S3);
                var top = labels.Min(l => l.Top) - pad;
                var bottom = labels.Max(l => l.Bottom) + pad;
                var card = new Rectangle(Px(p, Tokens.S2), Math.Max(0, top), p.Width - Px(p, Tokens.S2) * 2, bottom - Math.Max(0, top));
                using (var path = Rounded(card, Px(p, Tokens.RCard)))
                using (var fill = new SolidBrush(Tokens.EspressoRaised)) g.FillPath(fill, path);
            };
        }

        private static void StyleBadge(Label l)
        {
            l.Font = Font(Tokens.Caption, l);
            l.ForeColor = Tokens.Espresso;
            l.BackColor = Tokens.Amber;
            l.Padding = Pad(l, Tokens.S2, 2, Tokens.S2, 2);
            if (!FirstTime(l, "badge")) return;
            l.Paint += (s, e) =>   // a rounded pill instead of the label's square background
            {
                var g = e.Graphics;
                g.Clear(ParentBack(l));
                Hq(g);
                using (var path = Rounded(new Rectangle(0, 0, l.Width - 1, l.Height - 1), l.Height / 2))
                using (var fill = new SolidBrush(l.BackColor)) g.FillPath(fill, path);
                TextRenderer.DrawText(g, l.Text, l.Font, l.ClientRectangle, l.ForeColor,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
            };
        }

        // =====================================================================================
        // Buttons (primary / secondary / ghost / danger), nav, chips — one painter
        // =====================================================================================
        private sealed class ButtonLook
        {
            public Color Back, Fore, Border, HoverBack, PressedBack;
            public int Radius = Tokens.RControl;   // logical px
            public bool Hover, Pressed;
        }

        private static readonly ConditionalWeakTable<ButtonBase, ButtonLook> Looks = new ConditionalWeakTable<ButtonBase, ButtonLook>();

        private static ButtonLook LookFor(string role)
        {
            switch (role)
            {
                case "primary": return new ButtonLook { Back = Tokens.Amber, Fore = Tokens.Espresso, Border = Tokens.Amber, HoverBack = Tokens.AmberHover, PressedBack = Tokens.AmberPressed };
                case "ghost": return new ButtonLook { Back = Color.Empty, Fore = Tokens.Text, Border = Color.Empty, HoverBack = Tokens.Tile, PressedBack = Tokens.Line };
                case "current": return new ButtonLook { Back = Tokens.Espresso, Fore = Tokens.OnDark, Border = Tokens.Espresso, HoverBack = Tokens.EspressoRaised, PressedBack = Tokens.EspressoRaised };
                case "danger": return new ButtonLook { Back = Tokens.Surface, Fore = Tokens.Danger, Border = Tokens.Danger, HoverBack = Tokens.Bad.Back, PressedBack = Tokens.Bad.Back };
                default: return new ButtonLook { Back = Tokens.Surface, Fore = Tokens.Text, Border = Tokens.Line, HoverBack = Tokens.Tile, PressedBack = Tokens.Line };
            }
        }

        private static void StyleButton(ButtonBase b, string role)
        {
            var look = LookFor(role);
            var signin = Context(b) == "signin";
            if (signin) look.Radius = Tokens.RInputLarge;
            if (Looks.TryGetValue(b, out var old)) { look.Hover = old.Hover; look.Pressed = old.Pressed; }
            Looks.Remove(b);
            Looks.Add(b, look);
            b.FlatStyle = FlatStyle.Flat;
            b.FlatAppearance.BorderSize = 0;
            b.Font = signin && role == "primary" ? Font(Tokens.ButtonLarge, b)
                   : role == "primary" || role == "danger" || role == "current" ? Font(Tokens.BodyStrong, b) : Body(b);
            b.ForeColor = look.Fore;
            b.Cursor = Cursors.Hand;
            if (b is Button btn) btn.UseVisualStyleBackColor = false;
            AttachButtonPainter(b);
        }

        private static void AttachButtonPainter(ButtonBase b)
        {
            DoubleBuffer(b);
            if (!FirstTime(b, "paint")) return;
            b.MouseEnter += (s, e) => { if (Looks.TryGetValue(b, out var l)) { l.Hover = true; b.Invalidate(); } };
            b.MouseLeave += (s, e) => { if (Looks.TryGetValue(b, out var l)) { l.Hover = l.Pressed = false; b.Invalidate(); } };
            b.MouseDown += (s, e) => { if (Looks.TryGetValue(b, out var l)) { l.Pressed = true; b.Invalidate(); } };
            b.MouseUp += (s, e) => { if (Looks.TryGetValue(b, out var l)) { l.Pressed = false; b.Invalidate(); } };
            b.EnabledChanged += (s, e) => b.Invalidate();
            b.GotFocus += (s, e) => b.Invalidate();
            b.LostFocus += (s, e) => b.Invalidate();
            b.Paint += (s, e) => PaintButton(b, e.Graphics);
        }

        private static void PaintButton(ButtonBase b, Graphics g)
        {
            if (!Looks.TryGetValue(b, out var look)) return;
            var parentBack = ParentBack(b);
            g.Clear(parentBack);
            Hq(g);
            var rect = new Rectangle(0, 0, b.Width - 1, b.Height - 1);
            var radius = Px(b, look.Radius);
            var back = look.Back.IsEmpty ? parentBack : look.Back;
            if (b.Enabled && look.Pressed) back = look.PressedBack.IsEmpty ? look.HoverBack : look.PressedBack;
            else if (b.Enabled && look.Hover) back = look.HoverBack;
            var fore = b.Enabled ? look.Fore : Tokens.Muted;
            if (!b.Enabled && look.Back == Tokens.Amber) back = Tokens.Tile;
            using (var path = Rounded(Half(rect), radius))
            {
                using (var brush = new SolidBrush(back)) g.FillPath(brush, path);
                if (!look.Border.IsEmpty)
                    using (var pen = new Pen(b.Enabled ? look.Border : Tokens.Line)) g.DrawPath(pen, path);
                if (b.Focused && b.ShowFocusCuesSafe())
                {
                    var inset = Px(b, 2);
                    using (var pen = new Pen(Tokens.AmberSoft, Px(b, 2)))
                    using (var inner = Rounded(Half(Rectangle.Inflate(rect, -inset, -inset)), Math.Max(1, radius - inset))) g.DrawPath(pen, inner);
                }
            }
            if (CloseButtons.TryGetValue(b, out _))
            {
                var arm = Px(b, 5);
                float cx = rect.X + rect.Width / 2f, cy = rect.Y + rect.Height / 2f;
                using (var pen = new Pen(b.Enabled ? Tokens.Muted : Tokens.Line, Math.Max(1.5f, Px(b, 1.5f))) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                {
                    g.DrawLine(pen, cx - arm, cy - arm, cx + arm, cy + arm);
                    g.DrawLine(pen, cx - arm, cy + arm, cx + arm, cy - arm);
                }
                return;
            }
            TextRenderer.DrawText(g, b.Text, b.Font, rect, fore,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
        }

        private static readonly ConditionalWeakTable<ButtonBase, object> CloseButtons = new ConditionalWeakTable<ButtonBase, object>();

        /// <summary>Keyboard focus cues only (a mouse click does not draw the ring).</summary>
        private static bool ShowFocusCuesSafe(this Control c)
        {
            var p = typeof(Control).GetProperty("ShowFocusCues", BindingFlags.Instance | BindingFlags.NonPublic);
            return p == null || (bool)p.GetValue(c, null);
        }

        // ---------------- Sidebar nav ----------------
        private static readonly ConditionalWeakTable<Button, object> CurrentNav = new ConditionalWeakTable<Button, object>();

        private static void StyleNav(Button b)
        {
            b.FlatStyle = FlatStyle.Flat;
            b.FlatAppearance.BorderSize = 0;
            b.FlatAppearance.MouseOverBackColor = Tokens.Espresso;
            b.FlatAppearance.MouseDownBackColor = Tokens.Espresso;
            b.BackColor = Tokens.Espresso;
            b.ForeColor = Tokens.OnDark;
            b.Font = Body(b);
            b.TextAlign = ContentAlignment.MiddleLeft;
            b.Height = Px(b, Tokens.HRow);   // nav rows are created in code; the shell sets their width
            b.Margin = Padding.Empty;
            b.Cursor = Cursors.Hand;
            b.UseVisualStyleBackColor = false;
            if (!FirstTime(b, "nav")) return;
            b.MouseEnter += (s, e) => b.Invalidate();
            b.MouseLeave += (s, e) => b.Invalidate();
            b.Paint += (s, e) => PaintNav(b, e.Graphics);
        }

        /// <summary>A sidebar row: the current one is a raised rounded pill inset from the edges with an amber edge.</summary>
        private static void PaintNav(Button b, Graphics g)
        {
            g.Clear(Tokens.Espresso);
            Hq(g);
            var current = CurrentNav.TryGetValue(b, out _);
            var hover = b.ClientRectangle.Contains(b.PointToClient(Cursor.Position));
            var inset = Px(b, Tokens.S3);
            var pill = new Rectangle(inset, Px(b, 2), b.Width - inset * 2, b.Height - Px(b, 4));
            if (current || hover)
                using (var path = Rounded(pill, Px(b, Tokens.RControl + 2)))
                using (var fill = new SolidBrush(Tokens.EspressoRaised)) g.FillPath(fill, path);
            if (current)
                using (var amber = new SolidBrush(Tokens.Amber))
                using (var path = Rounded(new Rectangle(pill.X, pill.Y + Px(b, 6), Px(b, Tokens.AccentBar), pill.Height - Px(b, 12)), Px(b, 1)))
                    g.FillPath(amber, path);
            var textX = inset + Px(b, Tokens.S3);
            var right = b.Width - inset - Px(b, Tokens.S3);
            if (NavBadges.TryGetValue(b, out var badge) && !string.IsNullOrEmpty(badge.Text))
            {
                var font = Font(Tokens.Caption, b);
                var w = TextRenderer.MeasureText(badge.Text, font).Width;
                TextRenderer.DrawText(g, badge.Text, font, new Rectangle(right - w, 0, w, b.Height), Tokens.OnDarkMuted,
                    TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
                right -= w + Px(b, Tokens.S2);
            }
            TextRenderer.DrawText(g, b.Text, b.Font, new Rectangle(textX, 0, Math.Max(0, right - textX), b.Height), Tokens.OnDark,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);
        }

        /// <summary>A sidebar group heading ("CUSTOMERS"): small caps on espresso.</summary>
        private static void StyleNavGroup(Label l)
        {
            l.Font = Font(Tokens.Section, l);
            l.ForeColor = Tokens.OnDarkMuted;
            l.BackColor = Color.Transparent;
            l.TextAlign = ContentAlignment.BottomLeft;
            l.Height = Px(l, Tokens.HNavGroup);
            l.Margin = Pad(l, Tokens.S3 * 2, Tokens.S2, 0, Tokens.S1);   // lines up with the nav text
            if (FirstTime(l, "group")) l.Text = l.Text.ToUpperInvariant();
        }

        private sealed class NavBadge { public string Text; }
        private static readonly ConditionalWeakTable<Button, NavBadge> NavBadges = new ConditionalWeakTable<Button, NavBadge>();

        /// <summary>A small count on a sidebar item, e.g. "Customers 45". Null or empty hides it.</summary>
        public static void SetNavBadge(Button nav, string text)
        {
            if (nav == null) return;
            NavBadges.GetOrCreateValue(nav).Text = text;
            nav.Invalidate();
        }

        /// <summary>Marks the current sidebar button: raised fill and amber left bar.</summary>
        public static void SetCurrentNav(Button current)
        {
            if (current == null) return;
            var root = current.FindForm() ?? (Control)current.Parent;
            if (root == null) return;
            foreach (var b in AllUnder(root).OfType<Button>().Where(x => RoleOf(x) == "nav" || RoleOf(x) == "nav-tile" || RoleOf(x) == "nav-pill"))
            {
                CurrentNav.Remove(b);
                b.Invalidate();
            }
            CurrentNav.Add(current, Marker);
            current.Invalidate();
        }

        // =====================================================================================
        // Check boxes and plain radio buttons: painted (rounded box, amber check), never the classic glyph
        // =====================================================================================
        private static void StyleCheck(ButtonBase b)
        {
            b.Font = Body(b);
            b.ForeColor = IsOnDark(b) ? Tokens.OnDarkMuted : Tokens.Text;
            b.BackColor = Color.Transparent;
            b.Cursor = Cursors.Hand;
            // room for the painted 16 px box (the native glyph is 13 px), so AutoSize stays right
            b.Padding = Pad(b, 0, 0, Tokens.S3, 0);
            DoubleBuffer(b);
            if (!FirstTime(b, "check")) return;
            b.MouseEnter += (s, e) => b.Invalidate();
            b.MouseLeave += (s, e) => b.Invalidate();
            b.Paint += (s, e) => PaintCheck(b, e.Graphics);
        }

        private static void PaintCheck(ButtonBase b, Graphics g)
        {
            g.Clear(ParentBack(b));
            Hq(g);
            var on = b is CheckBox cb ? cb.Checked : b is RadioButton rb && rb.Checked;
            var size = Px(b, Tokens.Check);
            var box = new Rectangle(0, (b.Height - size) / 2, size - 1, size - 1);
            var hover = b.ClientRectangle.Contains(b.PointToClient(Cursor.Position));
            if (b is RadioButton)
            {
                using (var fill = new SolidBrush(Tokens.Surface)) g.FillEllipse(fill, box);
                using (var pen = new Pen(on || hover ? Tokens.Amber : Tokens.Line, Math.Max(1, Px(b, 1)))) g.DrawEllipse(pen, Half(box));
                if (on)
                {
                    var dot = Rectangle.Inflate(box, -size / 4, -size / 4);
                    using (var amber = new SolidBrush(Tokens.Amber)) g.FillEllipse(amber, dot);
                }
            }
            else
            {
                using (var path = Rounded(Half(box), Px(b, 4)))
                {
                    using (var fill = new SolidBrush(on ? Tokens.Amber : Tokens.Surface)) g.FillPath(fill, path);
                    using (var pen = new Pen(on ? Tokens.Amber : hover ? Tokens.Muted : Tokens.Line, Math.Max(1, Px(b, 1)))) g.DrawPath(pen, path);
                }
                if (on)
                    using (var pen = new Pen(Tokens.Espresso, Math.Max(1.5f, size / 8f)) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round })
                        g.DrawLines(pen, new[]
                        {
                            new PointF(box.X + size * 0.25f, box.Y + size * 0.52f),
                            new PointF(box.X + size * 0.43f, box.Y + size * 0.70f),
                            new PointF(box.X + size * 0.76f, box.Y + size * 0.32f)
                        });
            }
            if (b.Focused && b.ShowFocusCuesSafe())
                using (var ring = new Pen(Tokens.AmberSoft, Px(b, 2))) g.DrawRectangle(ring, Rectangle.Inflate(box, Px(b, 2), Px(b, 2)));
            var textRect = new Rectangle(size + Px(b, Tokens.S2), 0, Math.Max(0, b.Width - size - Px(b, Tokens.S2)), b.Height);
            TextRenderer.DrawText(g, b.Text, b.Font, textRect, b.Enabled ? b.ForeColor : Tokens.Muted,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
        }

        // =====================================================================================
        // Reveal (Tag "reveal"): an eye button inside a password box that shows or hides it
        // =====================================================================================
        private static readonly ConditionalWeakTable<Button, TextBox> RevealTargets = new ConditionalWeakTable<Button, TextBox>();

        private static void StyleReveal(Button b)
        {
            b.FlatStyle = FlatStyle.Flat;
            b.FlatAppearance.BorderSize = 0;
            b.FlatAppearance.MouseOverBackColor = Tokens.Surface;
            b.FlatAppearance.MouseDownBackColor = Tokens.Surface;
            b.UseVisualStyleBackColor = false;
            b.BackColor = Tokens.Surface;
            b.Text = "";
            b.Cursor = Cursors.Hand;
            DoubleBuffer(b);
            if (!FirstTime(b, "reveal")) return;
            b.MouseEnter += (s, e) => b.Invalidate();
            b.MouseLeave += (s, e) => b.Invalidate();
            b.Paint += (s, e) => PaintEye(b, e.Graphics);
            b.Click += (s, e) =>
            {
                var tb = RevealTarget(b);
                if (tb == null) return;
                tb.UseSystemPasswordChar = !tb.UseSystemPasswordChar;
                b.AccessibleName = tb.UseSystemPasswordChar ? "Show password" : "Hide password";
                b.Invalidate();
                tb.Focus();
                tb.SelectionStart = tb.TextLength;
            };
        }

        /// <summary>The password box this eye belongs to: the text box beside it on the same row.</summary>
        private static TextBox RevealTarget(Button b)
        {
            if (RevealTargets.TryGetValue(b, out var known)) return known;
            var mid = b.Top + b.Height / 2;
            var tb = b.Parent?.Controls.OfType<TextBox>()
                .Where(t => mid >= t.Top - b.Height && mid <= t.Bottom + b.Height)
                .OrderByDescending(t => t.UseSystemPasswordChar || t.PasswordChar != '\0')
                .ThenBy(t => Math.Abs(t.Top + t.Height / 2 - mid)).FirstOrDefault();
            if (tb != null) RevealTargets.Add(b, tb);
            return tb;
        }

        private static void PaintEye(Button b, Graphics g)
        {
            g.Clear(Tokens.Surface);
            Hq(g);
            var tb = RevealTarget(b);
            var hidden = tb == null || tb.UseSystemPasswordChar;
            var hover = b.ClientRectangle.Contains(b.PointToClient(Cursor.Position));
            var w = Px(b, 18f); var h = Px(b, 12f);
            var x = (b.Width - w) / 2f; var y = (b.Height - h) / 2f;
            using (var pen = new Pen(hover ? Tokens.Text : Tokens.Muted, Math.Max(1.4f, Px(b, 1.6f))) { LineJoin = LineJoin.Round, StartCap = LineCap.Round, EndCap = LineCap.Round })
            using (var eye = new GraphicsPath())
            {
                eye.AddBezier(x, y + h / 2f, x + w * 0.25f, y - h * 0.15f, x + w * 0.75f, y - h * 0.15f, x + w, y + h / 2f);
                eye.AddBezier(x + w, y + h / 2f, x + w * 0.75f, y + h * 1.15f, x + w * 0.25f, y + h * 1.15f, x, y + h / 2f);
                g.DrawPath(pen, eye);
                var pupil = h * 0.42f;
                g.DrawEllipse(pen, x + w / 2f - pupil / 2f, y + h / 2f - pupil / 2f, pupil, pupil);
                if (!hidden) g.DrawLine(pen, x + w * 0.1f, y + h * 1.05f, x + w * 0.9f, y - h * 0.05f);   // slashed: text is visible
            }
        }

        // =====================================================================================
        // Inputs: painted rounded border, placeholder, focus ring
        // =====================================================================================
        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, string lParam);
        [DllImport("user32.dll")]
        private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);
        [DllImport("user32.dll")]
        private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, ref RECT lParam);

        [StructLayout(LayoutKind.Sequential)]
        private struct RECT { public int Left, Top, Right, Bottom; }

        private const int EM_SETRECT = 0x00B3, TCM_ADJUSTRECT = 0x1328;
        private const int EM_SETCUEBANNER = 0x1501, CB_SETCUEBANNER = 0x1703, EM_SETMARGINS = 0xD3, EC_LEFTMARGIN = 0x1;

        private static readonly ConditionalWeakTable<Control, object> Borderless = new ConditionalWeakTable<Control, object>();

        /// <summary>Frame height, corner radius and text inset (device px): 40/8/12 on the sign-in form, 30/6/8 elsewhere.</summary>
        private static (int Height, int Radius, int Pad) InputMetrics(Control c) =>
            Context(c) == "signin"
                ? (Px(c, Tokens.HInputLarge), Px(c, Tokens.RInputLarge), Px(c, Tokens.PadInputLarge))
                : (Px(c, Tokens.HInput), Px(c, Tokens.RControl), Px(c, Tokens.PadInput));

        private static void StyleInput(Control input)
        {
            input.Font = Body(input);
            input.ForeColor = Tokens.Text;
            input.BackColor = Tokens.Surface;
            if (input is TextBox tb && !tb.Multiline)
            {
                // Borderless text inside a painted rounded border (keeps its place in the layout).
                if (FirstTime(tb, "borderless"))
                {
                    var before = tb.Height;
                    tb.BorderStyle = BorderStyle.None;
                    tb.Top += Math.Max(0, (before - tb.Height) / 2);
                    Borderless.Add(tb, Marker);
                }
            }
            else if (input is TextBox mtb)
            {
                // Multi-line: borderless too; the frame is drawn 4 px outside it and the text is inset.
                if (FirstTime(mtb, "borderless"))
                {
                    mtb.BorderStyle = BorderStyle.None;
                    Borderless.Add(mtb, Marker);
                    void inset()
                    {
                        var r = new RECT
                        {
                            Left = Px(mtb, 4), Top = Px(mtb, 3),
                            Right = Math.Max(Px(mtb, 5), mtb.ClientSize.Width - Px(mtb, 4)),
                            Bottom = Math.Max(Px(mtb, 4), mtb.ClientSize.Height - Px(mtb, 3))
                        };
                        SendMessage(mtb.Handle, EM_SETRECT, IntPtr.Zero, ref r);
                    }
                    if (mtb.IsHandleCreated) inset();
                    mtb.HandleCreated += (s, e) => inset();
                    mtb.Resize += (s, e) => { if (mtb.IsHandleCreated) inset(); };
                }
            }
            else RoundEdges(input);   // ComboBox, DateTimePicker, NumericUpDown keep their native box
            if (input is ComboBox list && list.DropDownStyle == ComboBoxStyle.DropDownList) StyleDropDownList(list);
            SetPlaceholder(input);
            AttachFocusRing(input);
            input.Parent?.Invalidate();
        }

        /// <summary>
        /// A plain dropdown: UiKit draws its items, so the closed box is the field's height and its text starts
        /// where a text box's text starts; the list rows are the grid's row height.
        /// </summary>
        private static void StyleDropDownList(ComboBox cb)
        {
            cb.DrawMode = DrawMode.OwnerDrawFixed;
            cb.ItemHeight = Math.Max(cb.Font.Height + Px(cb, 2), Px(cb, Tokens.HInput) - Px(cb, 8));
            if (!FirstTime(cb, "listdraw")) return;
            cb.DrawItem += (s, e) =>
            {
                if (e.Index < 0) return;
                var edit = (e.State & DrawItemState.ComboBoxEdit) != 0;
                var selected = (e.State & DrawItemState.Selected) != 0 && !edit;
                using (var back = new SolidBrush(selected ? Tokens.Selected : cb.Enabled ? Tokens.Surface : Tokens.Page)) e.Graphics.FillRectangle(back, e.Bounds);
                var text = cb.GetItemText(cb.Items[e.Index]);
                var r = new Rectangle(e.Bounds.X + Px(cb, Tokens.PadInput) - 2, e.Bounds.Y, e.Bounds.Width - Px(cb, Tokens.PadInput), e.Bounds.Height);
                TextRenderer.DrawText(e.Graphics, text, cb.Font, r, cb.Enabled ? Tokens.Text : Tokens.Muted,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);
            };
        }

        [DllImport("user32.dll")] private static extern bool GetComboBoxInfo(IntPtr hwnd, ref COMBOBOXINFO info);

        [StructLayout(LayoutKind.Sequential)]
        private struct COMBOBOXINFO
        {
            public int cbSize;
            public RECT rcItem, rcButton;
            public int stateButton;
            public IntPtr hwndCombo, hwndItem, hwndList;
        }

        /// <summary>A picker's typing box starts its text where a text box's text starts.</summary>
        private static void InsetComboEdit(ComboBox cb)
        {
            void inset()
            {
                var info = new COMBOBOXINFO { cbSize = Marshal.SizeOf(typeof(COMBOBOXINFO)) };
                if (GetComboBoxInfo(cb.Handle, ref info) && info.hwndItem != IntPtr.Zero)
                    SendMessage(info.hwndItem, EM_SETMARGINS, (IntPtr)EC_LEFTMARGIN, (IntPtr)Px(cb, Tokens.PadInput - 3));
            }
            if (cb.IsHandleCreated) inset();
            if (FirstTime(cb, "editinset")) cb.HandleCreated += (s, e) => inset();
        }

        // ---------------- Rounded edges for controls Windows draws itself ----------------
        [DllImport("user32.dll")] private static extern IntPtr GetWindowDC(IntPtr hWnd);
        [DllImport("user32.dll")] private static extern int ReleaseDC(IntPtr hWnd, IntPtr hDC);
        private const int WM_PAINT = 0x000F, WM_NCPAINT = 0x0085, WM_SETFOCUS = 0x0007, WM_KILLFOCUS = 0x0008,
                          WM_MOUSEMOVE = 0x0200, WM_MOUSELEAVE = 0x02A3, WM_TIMER = 0x0113, WM_ENABLE = 0x000A, WM_PRINT = 0x0317;

        /// <summary>
        /// ComboBox, DateTimePicker and NumericUpDown are painted by Windows, at a height set by their font.
        /// After Windows paints, this listener hides their square border in the field color, so the control
        /// sits flush inside the H.Input-tall rounded frame its parent paints (like a text box); the date
        /// picker's calendar button becomes the same chevron as a dropdown.
        /// </summary>
        private sealed class RoundEdge : NativeWindow
        {
            private readonly Control _c;

            public RoundEdge(Control c)
            {
                _c = c;
                if (c.IsHandleCreated) AssignHandle(c.Handle);
                c.HandleCreated += (s, e) => AssignHandle(c.Handle);
                c.HandleDestroyed += (s, e) => ReleaseHandle();
            }

            protected override void WndProc(ref Message m)
            {
                base.WndProc(ref m);
                switch (m.Msg)
                {
                    case WM_PAINT: case WM_NCPAINT: case WM_SETFOCUS: case WM_KILLFOCUS:
                    case WM_MOUSEMOVE: case WM_MOUSELEAVE: case WM_TIMER: case WM_ENABLE:
                        Draw();
                        break;
                    case WM_PRINT:   // DrawToBitmap and printing ask the control to paint into a given DC
                        if (m.WParam != IntPtr.Zero)
                            using (var g = Graphics.FromHdc(m.WParam)) PaintRoundEdge(_c, g);
                        break;
                }
            }

            private void Draw()
            {
                if (Handle == IntPtr.Zero || _c.Width < 4 || _c.Height < 4) return;
                var dc = GetWindowDC(Handle);
                if (dc == IntPtr.Zero) return;
                try
                {
                    using (var g = Graphics.FromHdc(dc)) PaintRoundEdge(_c, g);
                }
                finally { ReleaseDC(Handle, dc); }
            }
        }

        private static readonly ConditionalWeakTable<Control, RoundEdge> RoundEdgeHooks = new ConditionalWeakTable<Control, RoundEdge>();

        private static void RoundEdges(Control c)
        {
            if (FirstTime(c, "roundedge")) RoundEdgeHooks.Add(c, new RoundEdge(c));
        }

        private static void PaintRoundEdge(Control c, Graphics g)
        {
            int w = c.Width, h = c.Height;
            var field = c.Enabled ? Tokens.Surface : Tokens.Page;
            var band = Math.Max(2, Px(c, 2));
            using (var pen = new Pen(field, band))
                g.DrawRectangle(pen, band / 2, band / 2, w - band, h - band);   // hides the square native line
            if (!(c is DateTimePicker)) return;
            var bw = Px(c, Tokens.HInput - 2);
            using (var fill = new SolidBrush(field)) g.FillRectangle(fill, w - bw - band, band, bw, h - band * 2);
            DrawChevron(g, new Rectangle(w - bw - band, 0, bw, h), c);
        }

        private static void DrawChevron(Graphics g, Rectangle area, Control c)
        {
            Hq(g);
            var half = Px(c, 4);
            var cx = area.X + area.Width / 2f; var cy = area.Y + area.Height / 2f;
            using (var pen = new Pen(Tokens.Muted, Math.Max(1.4f, Px(c, 1.5f))) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round })
                g.DrawLines(pen, new[] { new PointF(cx - half, cy - half / 2f), new PointF(cx, cy + half / 2f), new PointF(cx + half, cy - half / 2f) });
        }

        /// <summary>Changes a box's placeholder (cue banner) after the designer set it.</summary>
        public static void SetPlaceholder(Control c, string text)
        {
            c.AccessibleDescription = text;
            SetPlaceholder(c);
        }

        /// <summary>
        /// A yes/no setting drawn as a switch (Tag "switch" on a CheckBox; plan 5.12 Required): a pill track, amber when on,
        /// with a white knob, and the label after it.
        /// </summary>
        private static void StyleSwitch(CheckBox cb)
        {
            cb.AutoSize = false;
            cb.Font = Body(cb);
            cb.ForeColor = Tokens.Text;
            cb.Cursor = Cursors.Hand;
            cb.Height = Math.Max(cb.Height, Px(cb, 28));
            if (!FirstTime(cb, "switch")) return;
            cb.CheckedChanged += (s, e) => cb.Invalidate();
            cb.EnabledChanged += (s, e) => cb.Invalidate();
            cb.Paint += (s, e) =>
            {
                var g = e.Graphics;
                Color back = Tokens.Surface;
                for (var p = cb.Parent; p != null; p = p.Parent) if (p.BackColor.A == 255) { back = p.BackColor; break; }
                g.Clear(back);
                Hq(g);
                int w = Px(cb, 36), h = Px(cb, 20), y = (cb.Height - h) / 2;
                var track = new Rectangle(0, y, w, h);
                using (var path = Rounded(Half(track), h / 2f))
                using (var fill = new SolidBrush(cb.Checked ? Tokens.Amber : Tokens.LineStrong))
                    g.FillPath(fill, path);
                var d = h - Px(cb, 4);
                var knob = new RectangleF(cb.Checked ? w - d - Px(cb, 2) : Px(cb, 2), y + Px(cb, 2), d, d);
                using (var white = new SolidBrush(Tokens.Surface)) g.FillEllipse(white, knob);
                var text = new Rectangle(w + Px(cb, 10), 0, Math.Max(0, cb.Width - w - Px(cb, 10)), cb.Height);
                TextRenderer.DrawText(g, cb.Text, cb.Font, text, cb.Enabled ? Tokens.Text : Tokens.Muted,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
                if (cb.Focused)
                    using (var ring = new Pen(Tokens.Amber)) using (var path = Rounded(Half(new Rectangle(0, y, w - 1, h - 1)), h / 2f)) g.DrawPath(ring, path);
            };
        }

        /// <summary>Placeholder text comes from the control's AccessibleDescription (a cue banner).</summary>
        private static void SetPlaceholder(Control c)
        {
            var text = c.AccessibleDescription;
            if (string.IsNullOrEmpty(text)) return;
            void set()
            {
                if (c is TextBox) SendMessage(c.Handle, EM_SETCUEBANNER, (IntPtr)1, text);
                else if (c is ComboBox) SendMessage(c.Handle, CB_SETCUEBANNER, IntPtr.Zero, text);
            }
            if (c.IsHandleCreated) set();
            if (FirstTime(c, "cue")) c.HandleCreated += (s, e) => set();   // e.g. a password box recreated by "reveal"
        }

        private static void AttachFocusRing(Control input)
        {
            if (!FirstTime(input, "ring")) return;
            void hook(Control parent)
            {
                if (parent == null || !FirstTime(parent, "inputpaint")) return;
                parent.Paint += (s, e) => PaintInputFrames(parent, e.Graphics);
            }
            hook(input.Parent);
            input.ParentChanged += (s, e) => hook(input.Parent);
            input.Enter += (s, e) => input.Parent?.Invalidate();
            input.Leave += (s, e) => input.Parent?.Invalidate();
            input.VisibleChanged += (s, e) => input.Parent?.Invalidate();
        }

        /// <summary>The parent paints a rounded border round each borderless box and a soft amber ring round the focused input.</summary>
        private static void PaintInputFrames(Control parent, Graphics g)
        {
            Hq(g);
            foreach (Control c in parent.Controls)
            {
                if (!c.Visible || !(c is TextBox || c is ComboBox || c is DateTimePicker || c is NumericUpDown)) continue;
                var bounds = FrameBounds(c);
                var radius = InputMetrics(c).Radius;
                var bad = FieldErrors.TryGetValue(c, out _);   // a field with an error: red border and a soft red ring
                if (Borderless.TryGetValue(c, out _) || RoundEdgeHooks.TryGetValue(c, out _))
                {
                    using (var path = Rounded(Half(new Rectangle(bounds.X, bounds.Y, bounds.Width - 1, bounds.Height - 1)), radius))
                    using (var fill = new SolidBrush(c.Enabled ? Tokens.Surface : Tokens.Page))
                    using (var pen = new Pen(bad ? Tokens.ErrorLine : c.ContainsFocus ? Tokens.Amber : Tokens.Line))
                    {
                        g.FillPath(fill, path);
                        g.DrawPath(pen, path);
                    }
                }
                if (bad || c.ContainsFocus)
                {
                    var ring = Px(c, Tokens.FocusRing);
                    var grow = ring / 2 + 1;
                    var ringRect = Rectangle.Inflate(bounds, grow, grow);
                    using (var path = Rounded(Half(new Rectangle(ringRect.X, ringRect.Y, ringRect.Width - 1, ringRect.Height - 1)), radius + grow))
                    using (var pen = new Pen(bad ? Tokens.Bad.Back : Tokens.AmberSoft, ring))
                        g.DrawPath(pen, path);
                }
            }
        }

        private static Rectangle FrameBounds(Control c)
        {
            var r = c.Bounds;
            if (c is TextBox multi && multi.Multiline && Borderless.TryGetValue(c, out _))
                return Rectangle.Inflate(r, Px(c, 4), Px(c, 4));
            var m = InputMetrics(c);
            if (Borderless.TryGetValue(c, out _))
            {
                var h = Math.Max(m.Height, r.Height + m.Pad);
                var frame = new Rectangle(r.X - m.Pad, r.Y + r.Height / 2 - h / 2, r.Width + m.Pad * 2, h);
                if (RoleOf(c) == "nav-search")   // search icon on the left, Ctrl K on the right
                    frame = new Rectangle(r.X - Px(c, 30), frame.Y, r.Width + Px(c, 30) + Px(c, 62), h);
                // a password box with an eye button: the frame runs on round the button
                var reveal = c.Parent?.Controls.OfType<Button>().FirstOrDefault(b => RoleOf(b) == "reveal" && RevealTarget(b) == c);
                if (reveal != null) frame.Width = Math.Max(frame.Width, reveal.Right + m.Pad - Px(c, Tokens.S1) - frame.X);
                return frame;
            }
            // ComboBox, DateTimePicker, NumericUpDown: the same field height, the control flush inside it
            var fh = Math.Max(m.Height, r.Height + Px(c, 2));
            return new Rectangle(r.X - 1, r.Y + r.Height / 2 - fh / 2, r.Width + 2, fh);
        }

        // =====================================================================================
        // Live search (Tag "search")
        // =====================================================================================
        private static void StyleSearch(TextBox tb)
        {
            if (string.IsNullOrEmpty(tb.AccessibleDescription)) tb.AccessibleDescription = "Search";
            StyleInput(tb);
            void margin() => SendMessage(tb.Handle, EM_SETMARGINS, (IntPtr)EC_LEFTMARGIN, (IntPtr)Px(tb, 22));
            if (tb.IsHandleCreated) margin();
            var existing = tb.Controls.OfType<MagnifierGlyph>().FirstOrDefault();
            if (existing != null) existing.Size = new Size(Px(tb, 18), tb.Height);
            if (!FirstTime(tb, "search")) return;

            // Magnifier inside the box, text starts after it.
            var glyph = new MagnifierGlyph { Size = new Size(Px(tb, 18), tb.Height), Location = new Point(0, 0) };
            tb.Controls.Add(glyph);
            tb.HandleCreated += (s, e) => margin();

            var timer = new System.Windows.Forms.Timer { Interval = Tokens.SearchDebounceMs };
            SearchTimers.Add(tb, timer);
            tb.Disposed += (s, e) => timer.Dispose();
            timer.Tick += (s, e) =>
            {
                timer.Stop();
                FindHost(tb)?.OnSearch(tb.Text.Trim());
            };
            tb.TextChanged += (s, e) => { timer.Stop(); timer.Start(); };   // every key restarts 250 ms
            tb.KeyDown += (s, e) =>
            {
                if (e.KeyCode != Keys.Escape) return;
                e.SuppressKeyPress = true;
                timer.Stop();
                tb.Clear();
                FindHost(tb)?.OnSearch("");
            };
        }

        private static readonly ConditionalWeakTable<TextBox, System.Windows.Forms.Timer> SearchTimers =
            new ConditionalWeakTable<TextBox, System.Windows.Forms.Timer>();

        /// <summary>Empties a search box without starting another search (the caller reloads).</summary>
        public static void ClearSearch(TextBox tb)
        {
            if (tb == null) return;
            tb.Clear();
            if (SearchTimers.TryGetValue(tb, out var timer)) timer.Stop();
        }

        private sealed class MagnifierGlyph : Control
        {
            public MagnifierGlyph()
            {
                SetStyle(ControlStyles.SupportsTransparentBackColor | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint, true);
                BackColor = Tokens.Surface;
                Cursor = Cursors.IBeam;
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                Hq(e.Graphics);
                var s = Dpi(this) / 96f;
                var cy = Height / 2f;
                using (var pen = new Pen(Tokens.Muted, 1.6f * s) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                {
                    e.Graphics.DrawEllipse(pen, 3 * s, cy - 6 * s, 9 * s, 9 * s);
                    e.Graphics.DrawLine(pen, 11 * s, cy + 2 * s, 15 * s, cy + 6 * s);
                }
            }

            protected override void OnClick(EventArgs e) => Parent?.Focus();
        }

        private static IListHost FindHost(Control c)
        {
            for (var p = c.Parent; p != null; p = p.Parent)
                if (p is IListHost host) return host;
            return null;
        }

        // =====================================================================================
        // Pager (Tag "pager")
        // =====================================================================================
        private const string PagerInfo = "pagerInfo", PagerSize = "pagerSize", PagerPrev = "pagerPrev", PagerNext = "pagerNext",
                             PagerRows = "pagerRows", PagerSpacer = "pagerSpacer";

        private static void StylePager(FlowLayoutPanel flp)
        {
            flp.BackColor = Tokens.Surface;
            flp.FlowDirection = FlowDirection.LeftToRight;
            flp.WrapContents = false;
            flp.Padding = Pad(flp, Tokens.S2, Tokens.S2, Tokens.S2, 0);
            if (FirstTime(flp, "pager"))
            {
                flp.Paint += (s, e) =>
                {
                    using (var pen = new Pen(Tokens.Line)) e.Graphics.DrawLine(pen, 0, 0, flp.Width, 0);
                };
                BuildPager(flp);
                flp.Visible = false;   // shown by UpdatePager once there are rows
                var lastWidth = 0;
                flp.SizeChanged += (s, e) => { if (flp.Width != lastWidth) { lastWidth = flp.Width; FitPager(flp); } };
            }
            SizePager(flp);
            FitPager(flp);
        }

        private static void BuildPager(FlowLayoutPanel flp)
        {
            // The designer may put a hint label in the pager ("Double-click a row to see who is waiting");
            // it sits after the page info, and a spacer pushes the page controls to the right edge.
            var hints = flp.Controls.Cast<Control>().ToList();
            flp.Controls.Clear();
            var info = new Label { Name = PagerInfo, AutoSize = true, Text = "", Tag = "pager-text" };
            var rows = new Label { Name = PagerRows, AutoSize = true, Text = "Rows per page", Tag = "pager-text" };
            var size = new ComboBox { Name = PagerSize, DropDownStyle = ComboBoxStyle.DropDownList };
            size.Items.AddRange(Tokens.PageSizes.Cast<object>().ToArray());
            size.SelectedItem = Tokens.PageSizeDefault;
            var spacer = new Panel { Name = PagerSpacer, Width = 0, Height = 1, Margin = Padding.Empty, BackColor = Color.Transparent };
            var prev = new Button { Name = PagerPrev, Text = "Previous", Tag = "secondary" };
            var next = new Button { Name = PagerNext, Text = "Next", Tag = "secondary" };

            size.SelectionChangeCommitted += (s, e) => FindHost(flp)?.OnPageSize((int)size.SelectedItem);
            prev.Click += (s, e) => { if (flp.Tag2() is PagerState st && st.Page > 1) FindHost(flp)?.OnPage(st.Page - 1); };
            next.Click += (s, e) => { if (flp.Tag2() is PagerState st && st.Page < st.Pages) FindHost(flp)?.OnPage(st.Page + 1); };

            flp.Controls.Add(info);
            flp.Controls.AddRange(hints.ToArray());
            flp.Controls.AddRange(new Control[] { spacer, rows, size, prev, next });
        }

        /// <summary>Sizes of the controls the pager built, at the current DPI.</summary>
        private static void SizePager(FlowLayoutPanel flp)
        {
            foreach (Control c in flp.Controls)
            {
                switch (c.Name)
                {
                    case PagerInfo: c.Margin = Pad(c, 0, 8, Tokens.S4, 0); c.Padding = Pad(c, 0, 0, Tokens.S2, 0); break;
                    case PagerRows: c.Margin = Pad(c, Tokens.S2, 8, Tokens.S1, 0); break;
                    case PagerSize: c.Width = Px(c, Tokens.WPagerSize); c.Margin = Pad(c, 0, 2, Tokens.S4, 0); break;
                    case PagerPrev: c.Size = new Size(Px(c, Tokens.WPagerPrev), Px(c, Tokens.HPagerButton)); c.Margin = Pad(c, 0, 0, Tokens.S1, 0); break;
                    case PagerNext: c.Size = new Size(Px(c, Tokens.WPagerNext), Px(c, Tokens.HPagerButton)); c.Margin = Pad(c, Tokens.S1, 0, 0, 0); break;
                    case PagerSpacer: break;
                    case "pagerPill": break;
                    default: c.Margin = Pad(c, 0, 8, Tokens.S4, 0); break;   // the designer's hint
                }
                if (c is Label l && (c.Name == PagerInfo || c.Name == PagerRows)) { l.Font = Font(Tokens.Caption, l); l.ForeColor = Tokens.Muted; }
                if (c.Name == PagerInfo && FirstTime(c, "pagerinfo")) c.Paint += (s, e) => PaintPagerInfo((Label)c, e.Graphics);
            }
        }

        /// <summary>"Showing 1–25 of 214": the range in SemiBold text color, the rest muted.</summary>
        private static void PaintPagerInfo(Label l, Graphics g)
        {
            var m = System.Text.RegularExpressions.Regex.Match(l.Text, @"^(Showing )(\S+)( of .*)$");
            if (!m.Success) return;
            g.Clear(ParentBack(l));
            var regular = l.Font;
            var strong = Font(Tokens.CaptionStrong, l);
            const TextFormatFlags flags = TextFormatFlags.NoPadding | TextFormatFlags.Left | TextFormatFlags.VerticalCenter;
            var x = l.Padding.Left;
            foreach (var (text, font, color) in new[] { (m.Groups[1].Value, regular, Tokens.Muted), (m.Groups[2].Value, strong, Tokens.Text), (m.Groups[3].Value, regular, Tokens.Muted) })
            {
                var w = TextRenderer.MeasureText(g, text, font, Size.Empty, flags).Width;
                TextRenderer.DrawText(g, text, font, new Rectangle(x, 0, w + 2, l.Height), color, flags);
                x += w;
            }
        }

        private sealed class PagerState
        {
            public int Page, Size, Total, Pages;
        }

        private static readonly ConditionalWeakTable<Control, PagerState> PagerStates = new ConditionalWeakTable<Control, PagerState>();
        private static PagerState Tag2(this Control c) => PagerStates.TryGetValue(c, out var s) ? s : null;

        /// <summary>
        /// "Showing 1–25 of 214", numbered pills with gaps, Previous/Next disabled at the ends,
        /// hidden when there are no rows. While loading the info reads "Loading…".
        /// </summary>
        public static void UpdatePager(FlowLayoutPanel flp, int page, int size, int total, bool loading)
        {
            if (flp == null) return;
            var info = (Label)flp.Controls[PagerInfo];
            if (loading) { if (info != null) info.Text = "Loading…"; return; }

            var pages = Math.Max(1, (int)Math.Ceiling(total / (double)size));
            PagerStates.Remove(flp);
            PagerStates.Add(flp, new PagerState { Page = page, Size = size, Total = total, Pages = pages });
            flp.Visible = total > 0;
            if (total == 0) return;

            info.Text = $"Showing {(page - 1) * size + 1:N0}–{Math.Min(page * size, total):N0} of {total:N0}";
            ((ComboBox)flp.Controls[PagerSize]).SelectedItem = size;
            ((Button)flp.Controls[PagerPrev]).Enabled = page > 1;
            ((Button)flp.Controls[PagerNext]).Enabled = page < pages;
            FitPager(flp);
        }

        /// <summary>
        /// Keeps the pager on one line: the page controls sit at the right edge, and when the card is
        /// narrow it drops, in order, the hint, the "Rows per page" label, the size picker and finally
        /// the neighbouring page numbers (1 … 4 … 9). Previous and Next always stay.
        /// </summary>
        private static void FitPager(FlowLayoutPanel flp)
        {
            if (!(flp.Tag2() is PagerState st) || st.Total == 0) return;
            var hints = flp.Controls.OfType<Label>().Where(l => RoleOf(l) == "hint").ToList();
            var rows = flp.Controls[PagerRows];
            var size = flp.Controls[PagerSize];
            var spacer = flp.Controls[PagerSpacer];
            int width(Control c) => (c.AutoSize ? c.PreferredSize.Width : c.Width) + c.Margin.Horizontal;
            for (var level = 0; level <= 4; level++)
            {
                bool showHint = level < 1, showRows = level < 2, showSize = level < 3, compact = level >= 4;
                flp.SuspendLayout();
                foreach (var h in hints) h.Visible = showHint;
                rows.Visible = showRows;
                size.Visible = showSize;
                BuildPills(flp, st.Page, st.Pages, compact);
                // Visible reads false while the view is hidden, so count what we chose to show.
                var shown = flp.Controls.Cast<Control>().Where(c => c != spacer
                    && !(c == rows && !showRows) && !(c == size && !showSize) && !(hints.Contains(c) && !showHint));
                var needed = flp.Padding.Horizontal + shown.Sum(width) + 2;
                var fits = needed <= flp.ClientSize.Width || level == 4;
                if (fits) spacer.Width = Math.Max(0, flp.ClientSize.Width - needed);
                flp.ResumeLayout(true);
                if (fits) return;
            }
        }

        private static void BuildPills(FlowLayoutPanel flp, int page, int pages, bool compact)
        {
            var next = flp.Controls[PagerNext];
            foreach (var old in flp.Controls.OfType<Control>().Where(c => c.Name == "pagerPill").ToList())
            {
                flp.Controls.Remove(old);
                old.Dispose();
            }
            var at = flp.Controls.GetChildIndex(next);
            foreach (var n in compact ? CompactPageNumbers(page, pages) : PageNumbers(page, pages))
            {
                Control pill;
                if (n == 0)
                    pill = new Label { Name = "pagerPill", Text = "…", AutoSize = true, Margin = Pad(flp, 2, 6, 2, 0), ForeColor = Tokens.Muted,
                                       Tag = "pager-text", Font = Font(Tokens.Caption, flp) };
                else
                {
                    var target = n;
                    // the role goes in Tag so the ControlAdded hook keeps it instead of restyling as secondary
                    var b = new Button
                    {
                        Name = "pagerPill", Text = n.ToString(), Size = new Size(Px(flp, Tokens.WPagerPill), Px(flp, Tokens.HPagerButton)),
                        Margin = Pad(flp, 2, 0, 2, 0), Tag = n == page ? "current" : "ghost"
                    };
                    b.Click += (s, e) => FindHost(flp)?.OnPage(target);
                    pill = b;
                }
                flp.Controls.Add(pill);
                flp.Controls.SetChildIndex(pill, at++);
                if (pill is Button pb) StyleButton(pb, (string)pb.Tag);
            }
        }

        /// <summary>Narrow cards: 1 … 4 … 9 (only the first, current and last page).</summary>
        private static IEnumerable<int> CompactPageNumbers(int page, int pages)
        {
            var list = new List<int> { 1 };
            if (page > 2) list.Add(0);
            if (page != 1 && page != pages) list.Add(page);
            if (page < pages - 1) list.Add(0);
            if (pages > 1) list.Add(pages);
            return list;
        }

        /// <summary>1 2 3 … 9 / 1 … 4 5 6 … 9 / 1 … 7 8 9 (0 = gap).</summary>
        private static IEnumerable<int> PageNumbers(int page, int pages)
        {
            if (pages <= 7) return Enumerable.Range(1, pages);
            var set = new SortedSet<int> { 1, pages, page, page - 1, page + 1 };
            if (page <= 3) { set.Add(2); set.Add(3); }
            if (page >= pages - 2) { set.Add(pages - 1); set.Add(pages - 2); }
            var list = new List<int>();
            var last = 0;
            foreach (var n in set.Where(n => n >= 1 && n <= pages))
            {
                if (last != 0 && n - last > 1) list.Add(0);
                list.Add(n);
                last = n;
            }
            return list;
        }

        // =====================================================================================
        // Searchable picker (Tag "picker")
        // =====================================================================================
        private sealed class PickerSource
        {
            public Func<string, CancellationToken, Task<IList<PickItem>>> Load;
            public CancellationTokenSource Cts;
            public System.Windows.Forms.Timer Timer;
            public bool Updating;
            public string AddText;
            public Func<Task<PickItem>> AddNew;
        }

        private static readonly ConditionalWeakTable<ComboBox, PickerSource> Pickers = new ConditionalWeakTable<ComboBox, PickerSource>();

        private static void StylePicker(ComboBox cb)
        {
            cb.Font = Body(cb);
            cb.ForeColor = Tokens.Text;
            cb.BackColor = Tokens.Surface;
            cb.DropDownStyle = ComboBoxStyle.DropDown;
            cb.DrawMode = DrawMode.OwnerDrawVariable;
            cb.IntegralHeight = false;
            cb.MaxDropDownItems = Tokens.PickerSize;
            cb.DropDownHeight = Px(cb, Tokens.HRow) * Tokens.PickerSize + 2;
            if (string.IsNullOrEmpty(cb.AccessibleDescription)) cb.AccessibleDescription = "Type to search";
            SetPlaceholder(cb);
            AttachFocusRing(cb);
            RoundEdges(cb);
            InsetComboEdit(cb);
            if (!FirstTime(cb, "picker")) return;

            cb.MeasureItem += (s, e) => e.ItemHeight = e.Index >= 0 && e.Index < cb.Items.Count && cb.Items[e.Index] is PickItem p && p.Detail != null
                ? Px(cb, Tokens.HRow + 6) : Px(cb, Tokens.HRow);
            cb.DrawItem += (s, e) => DrawPickItem(cb, e);
            // focus puts the caret after the text instead of selecting it (no system-blue selection)
            cb.Enter += (s, e) => cb.BeginInvoke(new Action(() =>
            {
                if (cb.IsDisposed || cb.DroppedDown) return;
                cb.SelectionStart = cb.Text.Length;
                cb.SelectionLength = 0;
            }));
        }

        private static void DrawPickItem(ComboBox cb, DrawItemEventArgs e)
        {
            if (e.Index < 0) return;
            var item = cb.Items[e.Index];
            var selected = (e.State & DrawItemState.Selected) != 0;
            var inEdit = (e.State & DrawItemState.ComboBoxEdit) != 0;
            var g = e.Graphics;
            using (var back = new SolidBrush(selected && !inEdit ? Tokens.Selected : Tokens.Surface)) g.FillRectangle(back, e.Bounds);
            if (selected && !inEdit && !(item is PickItem add && add.IsAddNew))   // the highlighted row gets the amber edge, like a grid row
                using (var amber = new SolidBrush(Tokens.Amber)) g.FillRectangle(amber, e.Bounds.X, e.Bounds.Y, Px(cb, Tokens.AccentBar), e.Bounds.Height);
            if (!(item is PickItem p) || inEdit)
            {
                TextRenderer.DrawText(g, item?.ToString() ?? "", Body(cb), e.Bounds, Tokens.Text,
                    TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis);
                return;
            }
            var b = e.Bounds;
            int s2 = Px(cb, Tokens.S2), s3 = Px(cb, Tokens.S3), s4 = Px(cb, Tokens.S4), top = Px(cb, 3);
            if (p.IsAddNew)
            {
                using (var pen = new Pen(Tokens.Line)) g.DrawLine(pen, b.Left, b.Top, b.Right, b.Top);
                var upper = new Rectangle(b.X + s2, b.Y + top, b.Width - s4, b.Height / 2);
                TextRenderer.DrawText(g, "+  " + p.Text, Font(Tokens.BodyStrong, cb), upper, Tokens.Text, TextFormatFlags.Left | TextFormatFlags.EndEllipsis);
                var lower = new Rectangle(upper.X, b.Y + b.Height / 2, upper.Width, b.Height / 2 - 2);
                TextRenderer.DrawText(g, p.Detail ?? "", Font(Tokens.Caption, cb), lower, Tokens.Muted, TextFormatFlags.Left | TextFormatFlags.EndEllipsis);
                return;
            }
            var pillWidth = 0;
            if (!string.IsNullOrEmpty(p.Pill))
            {
                var sz = TextRenderer.MeasureText(p.Pill, Font(Tokens.CaptionStrong, cb));
                pillWidth = sz.Width + s3;
                var ph = Px(cb, Tokens.HPill - 2);
                var pr = new Rectangle(b.Right - pillWidth - s2, b.Top + (b.Height - ph) / 2, pillWidth, ph);
                DrawPill(g, pr, p.Pill, PillFor(p.Pill), cb);
            }
            var left = b.X + s2 + Px(cb, Tokens.AccentBar);
            if (p.ShowInitials)
            {
                var d = Px(cb, Tokens.Avatar);
                var circle = new Rectangle(left, b.Y + (b.Height - d) / 2, d, d);
                Hq(g);
                using (var tile = new SolidBrush(Tokens.Tile)) g.FillEllipse(tile, circle);
                TextRenderer.DrawText(g, Initials(p.Text), Font(Tokens.Section, cb), circle, Tokens.TextLabel,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
                left += d + s2;
            }
            var textRect = new Rectangle(left, b.Y + top, Math.Max(0, b.Right - pillWidth - s2 - left), b.Height / 2);
            TextRenderer.DrawText(g, p.Text, Font(Tokens.BodyStrong, cb), textRect, Tokens.Text, TextFormatFlags.Left | TextFormatFlags.EndEllipsis);
            if (!string.IsNullOrEmpty(p.Detail))
            {
                var detailRect = new Rectangle(textRect.X, b.Y + b.Height / 2, textRect.Width, b.Height / 2 - 2);
                TextRenderer.DrawText(g, p.Detail, Font(Tokens.Caption, cb), detailRect, Tokens.Muted, TextFormatFlags.Left | TextFormatFlags.EndEllipsis);
            }
        }

        /// <summary>
        /// Connects a picker to its data: typing filters (250 ms debounce, cancels the previous
        /// request) and the list shows two-line items. The source usually calls a list endpoint with size=8.
        /// </summary>
        public static void BindPicker(ComboBox cb, Func<string, CancellationToken, Task<IList<PickItem>>> load,
            string addText = null, Func<Task<PickItem>> addNew = null)
        {
            var src = new PickerSource
            {
                Load = load, Timer = new System.Windows.Forms.Timer { Interval = Tokens.SearchDebounceMs },
                AddText = addText, AddNew = addNew
            };
            Pickers.Remove(cb);
            Pickers.Add(cb, src);
            cb.Disposed += (s, e) => src.Timer.Dispose();
            src.Timer.Tick += async (s, e) =>
            {
                src.Timer.Stop();
                await RefreshPickerAsync(cb, src, cb.Text, openList: true);
            };
            cb.TextUpdate += (s, e) => { if (!src.Updating) { src.Timer.Stop(); src.Timer.Start(); } };
            cb.DropDown += async (s, e) =>
            {
                var real = cb.Items.Cast<object>().Count(i => !(i is PickItem p && p.IsAddNew));
                if (real <= 1 && !src.Updating) await RefreshPickerAsync(cb, src, "", openList: false);
            };
            // "+ Add new customer": open the dialog, then pick what it created (or go back to empty).
            cb.SelectionChangeCommitted += (s, e) =>
            {
                if (!(cb.SelectedItem is PickItem p) || !p.IsAddNew || src.AddNew == null) return;
                cb.BeginInvoke(new Action(async () =>
                {
                    cb.DroppedDown = false;
                    PickItem created = null;
                    try { created = await src.AddNew(); }
                    catch (Exception) { created = null; }
                    SetPicked(cb, created);
                }));
            };
            cb.KeyDown += (s, e) =>
            {
                if (e.KeyCode == Keys.Escape) { cb.DroppedDown = false; e.SuppressKeyPress = true; }
            };
        }

        private static async Task RefreshPickerAsync(ComboBox cb, PickerSource src, string text, bool openList)
        {
            src.Cts?.Cancel();
            var cts = src.Cts = new CancellationTokenSource();
            IList<PickItem> items;
            try { items = await src.Load(text.Contains(" · ") ? "" : text.Trim(), cts.Token); }
            catch (OperationCanceledException) { return; }
            catch (Exception) { return; }   // the form shows API errors on save; a failed suggestion list just stays empty
            if (cts.IsCancellationRequested || cb.IsDisposed) return;

            src.Updating = true;
            try
            {
                var caret = cb.SelectionStart;
                cb.BeginUpdate();
                cb.Items.Clear();
                foreach (var i in items) cb.Items.Add(i);
                if (src.AddNew != null)
                    cb.Items.Add(new PickItem(null, src.AddText ?? "Add new", items.Count == 0 ? "No match · Enter adds it" : "↑ ↓ choose · Enter select") { IsAddNew = true });
                cb.EndUpdate();
                if (openList && cb.Items.Count > 0)
                {
                    cb.DroppedDown = true;
                    Cursor.Current = Cursors.Default;
                }
                cb.Text = text;
                cb.SelectionStart = Math.Min(caret, cb.Text.Length);
                cb.SelectionLength = 0;
            }
            finally { src.Updating = false; }
        }

        /// <summary>The picked item, or null when the text does not match a chosen item.</summary>
        public static PickItem Picked(ComboBox cb) => cb.SelectedItem is PickItem p && !p.IsAddNew ? p : null;

        /// <summary>Preselects one item (e.g. a customer opened from another screen).</summary>
        public static void SetPicked(ComboBox cb, PickItem item)
        {
            Pickers.TryGetValue(cb, out var src);
            if (src != null) src.Updating = true;
            cb.Items.Clear();
            if (item != null) { cb.Items.Add(item); cb.SelectedIndex = 0; }
            else cb.Text = "";
            if (src != null) src.Updating = false;
        }

        // =====================================================================================
        // Quick-select chips (Tag "chips") and segmented controls (Tag "segmented")
        // =====================================================================================
        private static void StyleChipHost(FlowLayoutPanel flp)
        {
            flp.BackColor = Color.Transparent;
            flp.WrapContents = true;
            foreach (var rb in flp.Controls.OfType<RadioButton>()) StyleChip(rb);
        }

        private static void StyleChip(RadioButton rb)
        {
            rb.Appearance = Appearance.Button;
            rb.AutoSize = true;
            rb.MinimumSize = new Size(0, Px(rb, Tokens.HChip));
            rb.Margin = Pad(rb, 0, 0, Tokens.ChipGap, Tokens.ChipGap);
            rb.Padding = Pad(rb, Tokens.S2, 0, Tokens.S2, 0);
            rb.TextAlign = ContentAlignment.MiddleCenter;
            if (!Looks.TryGetValue(rb, out var look))
            {
                look = new ButtonLook { Radius = Tokens.HChip / 2 };
                Looks.Add(rb, look);
            }
            void refresh()
            {
                rb.Font = Font(rb.Checked ? Tokens.ChipStrong : Tokens.Chip, rb);
                look.Back = rb.Checked ? Tokens.Espresso : Tokens.Surface;
                look.Fore = rb.Checked ? Tokens.OnDark : Tokens.TextLabel;
                look.Border = rb.Checked ? Tokens.Espresso : Tokens.LineStrong;
                look.HoverBack = rb.Checked ? Tokens.EspressoRaised : Tokens.Tile;
                look.PressedBack = rb.Checked ? Tokens.EspressoRaised : Tokens.Line;
                rb.Invalidate();
            }
            rb.FlatStyle = FlatStyle.Flat;
            rb.FlatAppearance.BorderSize = 0;
            rb.Cursor = Cursors.Hand;
            refresh();
            if (FirstTime(rb, "chip")) rb.CheckedChanged += (s, e) => refresh();
            AttachButtonPainter(rb);
        }

        /// <summary>Fills a chips panel from a store list; the default option starts selected.</summary>
        public static void SetChips(FlowLayoutPanel flp, IEnumerable<string> options, string selected = null)
        {
            flp.SuspendLayout();
            foreach (var old in flp.Controls.OfType<RadioButton>().ToList()) { flp.Controls.Remove(old); old.Dispose(); }
            var first = true;
            foreach (var option in options)
            {
                var rb = new RadioButton { Text = option, Name = "chip" + option.Replace(" ", "") };
                flp.Controls.Add(rb);
                StyleChip(rb);
                rb.Checked = selected != null ? option == selected : first;
                first = false;
            }
            flp.ResumeLayout(true);
        }

        /// <summary>The text of the selected chip, or null.</summary>
        public static string SelectedChip(FlowLayoutPanel flp) =>
            flp.Controls.OfType<RadioButton>().FirstOrDefault(r => r.Checked)?.Text;

        public static void SelectChip(FlowLayoutPanel flp, string text)
        {
            foreach (var rb in flp.Controls.OfType<RadioButton>()) rb.Checked = rb.Text == text;
        }

        private static void StyleSegmented(FlowLayoutPanel flp)
        {
            flp.BackColor = Tokens.Tile;
            flp.Padding = Pad(flp, Tokens.S1, Tokens.S1, Tokens.S1, Tokens.S1);
            flp.WrapContents = false;
            if (FirstTime(flp, "segpaint"))
                flp.Paint += (s, e) => PaintRoundedFrame(flp, e.Graphics, Px(flp, Tokens.RControl + 2), Tokens.Tile);
            foreach (var rb in flp.Controls.OfType<RadioButton>())
            {
                rb.Appearance = Appearance.Button;
                rb.FlatStyle = FlatStyle.Flat;
                rb.FlatAppearance.BorderSize = 0;
                rb.TextAlign = ContentAlignment.MiddleCenter;
                rb.Cursor = Cursors.Hand;
                if (!Looks.TryGetValue(rb, out var look))
                {
                    look = new ButtonLook { Radius = Tokens.RControl };
                    Looks.Add(rb, look);
                }
                var current = look;
                void refresh()
                {
                    rb.Font = rb.Checked ? Font(Tokens.BodyStrong, rb) : Body(rb);
                    current.Back = rb.Checked ? Tokens.Surface : Tokens.Tile;
                    current.Fore = rb.Checked ? Tokens.Text : Tokens.Muted;
                    current.Border = rb.Checked ? Tokens.Line : Tokens.Tile;
                    current.HoverBack = rb.Checked ? Tokens.Surface : Tokens.Line;
                    current.PressedBack = Tokens.Surface;
                    rb.Invalidate();
                }
                refresh();
                if (FirstTime(rb, "seg")) rb.CheckedChanged += (s, e) => refresh();
                AttachButtonPainter(rb);
            }
        }

        // =====================================================================================
        // Active filter chips (Tag "filter-chips")
        // =====================================================================================
        private static void StyleFilterHost(FlowLayoutPanel flp)
        {
            flp.BackColor = Color.Transparent;
            flp.WrapContents = true;
            if (FirstTime(flp, "filters")) flp.Visible = false;
        }

        /// <summary>One removable chip per active filter plus "Clear all"; hidden when none.</summary>
        public static void ShowFilters(FlowLayoutPanel flp, IEnumerable<KeyValuePair<string, string>> filters)
        {
            if (flp == null) return;
            flp.SuspendLayout();
            foreach (var old in flp.Controls.Cast<Control>().ToList()) { flp.Controls.Remove(old); old.Dispose(); }
            var list = filters.ToList();
            var h = Px(flp, Tokens.HFilterChip);
            foreach (var f in list)
            {
                var key = f.Key;
                var chip = new Button { Text = f.Value + "  ×", AutoSize = true, Height = h, Margin = Pad(flp, 0, 0, Tokens.S2, Tokens.S1), Tag = "filter-chip" };
                var look = new ButtonLook { Back = Tokens.AmberSoft, Fore = Tokens.Warn.Fore, Border = Tokens.AmberSoft, HoverBack = Tokens.Selected, PressedBack = Tokens.Selected, Radius = Tokens.HFilterChip / 2 };
                chip.FlatStyle = FlatStyle.Flat; chip.FlatAppearance.BorderSize = 0; chip.Font = Font(Tokens.Caption, flp); chip.Cursor = Cursors.Hand;
                Looks.Add(chip, look);
                AttachButtonPainter(chip);
                chip.Click += (s, e) => FindHost(flp)?.OnRemoveFilter(key);
                flp.Controls.Add(chip);
            }
            if (list.Count > 0)
            {
                var clear = new Button { Text = "Clear all", AutoSize = true, Height = h, Margin = Pad(flp, 0, 0, 0, Tokens.S1), Tag = "ghost" };
                clear.Click += (s, e) => FindHost(flp)?.OnClearFilters();
                flp.Controls.Add(clear);
                StyleButton(clear, "ghost");
                clear.Font = Font(Tokens.Caption, flp);
            }
            flp.Visible = list.Count > 0;
            flp.ResumeLayout(true);
        }

        // =====================================================================================
        // Hints with key caps (Tag "hint"): "Double-click a row · [Esc] to clear"
        // =====================================================================================
        private static void StyleHint(Label l)
        {
            l.Font = Font(Tokens.Caption, l);
            l.BackColor = Color.Transparent;
            l.ForeColor = Tokens.Muted;
            if (l.Text.Contains("[")) l.Padding = Pad(l, 0, Tokens.S1, Tokens.S2, Tokens.S1);   // room for the key cap
            if (!FirstTime(l, "hint") || !l.Text.Contains("[")) return;
            l.Paint += (s, e) =>
            {
                var g = e.Graphics;
                // erase the label's own text first, then draw it again with key caps
                var under = l.Parent?.BackColor ?? Tokens.Page;
                for (var p = l.Parent; p != null && under.A == 0; p = p.Parent) under = p.BackColor;
                using (var erase = new SolidBrush(under)) g.FillRectangle(erase, l.ClientRectangle);
                Hq(g);
                var x = 0;
                var font = l.Font;
                int pad = Px(l, 4), gap = Px(l, 2);
                foreach (var part in System.Text.RegularExpressions.Regex.Split(l.Text, @"(\[[^\]]+\])"))
                {
                    if (part.Length == 0) continue;
                    var isKey = part.StartsWith("[") && part.EndsWith("]");
                    var text = isKey ? part.Substring(1, part.Length - 2) : part;
                    var size = TextRenderer.MeasureText(g, text, font, Size.Empty, TextFormatFlags.NoPadding);
                    if (isKey)
                    {
                        var capH = Math.Min(l.Height - 1, size.Height + pad * 2);
                        var cap = new Rectangle(x, (l.Height - capH) / 2, size.Width + pad * 2, capH);
                        using (var path = Rounded(Half(cap), pad))
                        using (var fill = new SolidBrush(Tokens.Surface))
                        using (var pen = new Pen(Tokens.Line))
                        { g.FillPath(fill, path); g.DrawPath(pen, path); }
                        TextRenderer.DrawText(g, text, font, cap, Tokens.Text, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
                        x += cap.Width + gap;
                    }
                    else
                    {
                        TextRenderer.DrawText(g, text, font, new Point(x, (l.Height - size.Height) / 2), Tokens.Muted, TextFormatFlags.NoPadding);
                        x += size.Width;
                    }
                }
            };
        }

        /// <summary>Shows a success or error line in a "message" label.</summary>
        public static void ShowMessage(Label label, string text, bool isError)
        {
            if (label == null) return;
            label.Text = text ?? "";
            label.ForeColor = isError ? Tokens.Danger : Tokens.Good.Fore;
            label.Visible = !string.IsNullOrEmpty(text);
        }

        // =====================================================================================
        // Grids: modern rows, status pills, amber-edged selection, empty state, loading dim
        // =====================================================================================
        private static readonly string[] PillColumnSuffixes = { "Status", "Availability", "Segment", "Outcome" };

        private static void StyleGrid(DataGridView g)
        {
            g.BorderStyle = BorderStyle.None;
            g.BackgroundColor = Tokens.Surface;
            g.GridColor = Tokens.Line;
            g.CellBorderStyle = DataGridViewCellBorderStyle.None;   // rows get one exact 1 px divider in RowPostPaint
            g.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None;
            g.EnableHeadersVisualStyles = false;
            g.RowHeadersVisible = false;
            g.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            g.ColumnHeadersHeight = Px(g, Tokens.HRow);
            g.ColumnHeadersDefaultCellStyle.BackColor = Tokens.Surface;
            g.ColumnHeadersDefaultCellStyle.ForeColor = Tokens.Muted;
            g.ColumnHeadersDefaultCellStyle.SelectionBackColor = Tokens.Surface;
            g.ColumnHeadersDefaultCellStyle.SelectionForeColor = Tokens.Muted;
            g.ColumnHeadersDefaultCellStyle.Font = Font(Tokens.Section, g);
            g.ColumnHeadersDefaultCellStyle.Padding = Pad(g, Tokens.S2, 0, 0, 0);
            g.DefaultCellStyle.BackColor = Tokens.Surface;
            g.DefaultCellStyle.ForeColor = Tokens.Text;
            g.DefaultCellStyle.Font = Body(g);
            g.DefaultCellStyle.SelectionBackColor = Tokens.Selected;
            g.DefaultCellStyle.SelectionForeColor = Tokens.Text;
            g.DefaultCellStyle.Padding = Pad(g, Tokens.S2, 0, Tokens.S1, 0);
            g.RowTemplate.Height = Px(g, Tokens.HRow);
            foreach (DataGridViewRow r in g.Rows) r.Height = Px(g, Tokens.HRow);   // rows already shown (DPI change)
            g.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            g.MultiSelect = false;
            g.ReadOnly = true;
            g.AllowUserToAddRows = false;
            g.AllowUserToDeleteRows = false;
            g.AllowUserToResizeRows = false;
            g.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            DoubleBuffer(g);
            foreach (DataGridViewColumn c in g.Columns) CapsHeader(c);
            if (!FirstTime(g, "grid")) return;

            // columns arrive with minimum widths in logical px (UiBinding); scale them once
            g.ColumnAdded += (s, e) =>
            {
                CapsHeader(e.Column);
                e.Column.MinimumWidth = Math.Max(2, Px(g, e.Column.MinimumWidth));
                if (e.Column.DefaultCellStyle.Alignment == DataGridViewContentAlignment.MiddleRight)   // amounts: header over the digits
                {
                    e.Column.HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleRight;
                    e.Column.HeaderCell.Style.Padding = Pad(g, 0, 0, Tokens.S2, 0);
                }
            };
            var hover = -1;
            g.CellMouseEnter += (s, e) =>
            {
                if (e.RowIndex == hover) return;
                if (hover >= 0 && hover < g.RowCount) g.InvalidateRow(hover);
                hover = e.RowIndex;
                if (hover >= 0) g.InvalidateRow(hover);
                g.Cursor = e.RowIndex >= 0 && g.Columns[e.ColumnIndex] is DataGridViewButtonColumn ? Cursors.Hand : Cursors.Default;
            };
            g.MouseLeave += (s, e) => { if (hover >= 0 && hover < g.RowCount) g.InvalidateRow(hover); hover = -1; };
            g.CellPainting += (s, e) =>
            {
                // a light tint on the row under the mouse (plan 8, item 4)
                if (e.RowIndex >= 0 && e.RowIndex == hover && (e.State & DataGridViewElementStates.Selected) == 0)
                    e.CellStyle.BackColor = Tokens.Page;
                if (PaintButtonCell(g, e)) return;
                if (PaintPillCell(g, e)) return;
                PaintTextCell(g, e);
                if (e.Handled || e.RowIndex < 0 || e.ColumnIndex < 0) return;
                e.Paint(e.ClipBounds, DataGridViewPaintParts.All & ~DataGridViewPaintParts.Focus);   // the amber bar marks the current row
                e.Handled = true;
            };
            g.RowPostPaint += (s, e) =>
            {
                var gr = e.Graphics;
                gr.SmoothingMode = SmoothingMode.None;
                gr.PixelOffsetMode = PixelOffsetMode.None;
                using (var line = new SolidBrush(Tokens.Line))
                    gr.FillRectangle(line, e.RowBounds.X, e.RowBounds.Bottom - 1, e.RowBounds.Width, 1);
                if (!g.Rows[e.RowIndex].Selected) return;
                using (var amber = new SolidBrush(Tokens.Amber))
                    gr.FillRectangle(amber, e.RowBounds.X, e.RowBounds.Y + 1, Px(g, Tokens.AccentBar), e.RowBounds.Height - 2);
            };
            g.Paint += (s, e) =>   // the line under the column headers
            {
                using (var line = new SolidBrush(Tokens.Line))
                    e.Graphics.FillRectangle(line, 0, g.ColumnHeadersHeight - 1, g.Width, 1);
            };
            g.Paint += (s, e) =>
            {
                if (g.Rows.Count > 0) return;
                var text = string.IsNullOrEmpty(g.AccessibleDescription) ? "Nothing to show yet." : g.AccessibleDescription;
                var area = new Rectangle(0, g.ColumnHeadersHeight, g.Width, Math.Max(Px(g, 60), g.Height - g.ColumnHeadersHeight));
                TextRenderer.DrawText(e.Graphics, text, Body(g), area, Tokens.Muted,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.WordBreak);
            };
            g.DataBindingComplete += (s, e) => { FitPillColumns(g); g.Invalidate(); };
        }

        /// <summary>A status column is at least as wide as its longest pill, so "Waiting for Stock" never ends in "…".</summary>
        private static void FitPillColumns(DataGridView g)
        {
            var font = Font(Tokens.CaptionStrong, g);
            foreach (DataGridViewColumn c in g.Columns)
            {
                if (!IsPillColumn(c)) continue;
                var widest = g.Rows.Cast<DataGridViewRow>()
                    .Select(r => Convert.ToString(r.Cells[c.Index].FormattedValue))
                    .Where(t => !string.IsNullOrEmpty(t)).Distinct()
                    .Select(t => TextRenderer.MeasureText(t, font).Width).DefaultIfEmpty(0).Max();
                var header = TextRenderer.MeasureText(c.HeaderText ?? "", Font(Tokens.Section, g)).Width + Px(g, Tokens.S4);
                c.MinimumWidth = Math.Max(Math.Max(header, widest + Px(g, Tokens.S3 + Tokens.S4)), Px(g, 60));
            }
        }

        private static void CapsHeader(DataGridViewColumn c)
        {
            if (c.HeaderText != null) c.HeaderText = c.HeaderText.ToUpperInvariant();
            c.SortMode = DataGridViewColumnSortMode.NotSortable;
        }

        private static bool IsPillColumn(DataGridViewColumn c)
        {
            var name = string.IsNullOrEmpty(c.DataPropertyName) ? c.Name : c.DataPropertyName;
            return PillColumnSuffixes.Any(sfx => name.EndsWith(sfx, StringComparison.OrdinalIgnoreCase));
        }

        private static bool PaintPillCell(DataGridView g, DataGridViewCellPaintingEventArgs e)
        {
            if (e.RowIndex < 0 || e.ColumnIndex < 0 || !IsPillColumn(g.Columns[e.ColumnIndex])) return false;
            var text = Convert.ToString(e.FormattedValue);
            PaintCellBase(g, e);
            if (!string.IsNullOrEmpty(text))
            {
                var size = TextRenderer.MeasureText(text, Font(Tokens.CaptionStrong, g));
                var h = Px(g, Tokens.HPill);
                var w = Math.Min(e.CellBounds.Width - Px(g, Tokens.S3), size.Width + Px(g, Tokens.S3));
                var rect = new Rectangle(e.CellBounds.X + Px(g, Tokens.S2), e.CellBounds.Y + (e.CellBounds.Height - h) / 2, w, h);
                DrawPill(e.Graphics, rect, text, PillFor(text, PillKindOf(g, e.RowIndex, e.ColumnIndex)), g);
            }
            e.Handled = true;
            return true;
        }

        /// <summary>
        /// The record a status cell belongs to: the column's Tag ("complaint") or, in a list of mixed records
        /// (the interaction log), the row's own Kind column.
        /// </summary>
        private static string PillKindOf(DataGridView g, int row, int col)
        {
            if (g.Columns[col].Tag is string kind) return kind;
            var kindCol = g.Columns.Cast<DataGridViewColumn>().FirstOrDefault(c => c.DataPropertyName == "Kind");
            return kindCol == null ? null : Convert.ToString(g.Rows[row].Cells[kindCol.Index].Value);
        }

        /// <summary>One action per row ("Resolve", "Mark contacted"): a small outlined button, never the grey system button.</summary>
        private static bool PaintButtonCell(DataGridView g, DataGridViewCellPaintingEventArgs e)
        {
            if (e.RowIndex < 0 || e.ColumnIndex < 0 || !(g.Columns[e.ColumnIndex] is DataGridViewButtonColumn)) return false;
            PaintCellBase(g, e);
            var text = Convert.ToString(e.FormattedValue);
            if (!string.IsNullOrEmpty(text))
            {
                var font = Font(Tokens.Chip, g);
                var size = TextRenderer.MeasureText(e.Graphics, text, font, Size.Empty, TextFormatFlags.NoPadding);
                var h = Px(g, Tokens.HSmallButton);
                var w = Math.Min(e.CellBounds.Width - Px(g, Tokens.S3), size.Width + Px(g, 20));
                var rect = new Rectangle(e.CellBounds.X + Px(g, Tokens.S2), e.CellBounds.Y + (e.CellBounds.Height - h) / 2, w, h);
                Hq(e.Graphics);
                using (var path = Rounded(Half(rect), Px(g, Tokens.RControl)))
                using (var fill = new SolidBrush(Tokens.Surface))
                using (var pen = new Pen(Tokens.LineStrong))
                { e.Graphics.FillPath(fill, path); e.Graphics.DrawPath(pen, path); }
                TextRenderer.DrawText(e.Graphics, text, font, rect, Tokens.Text,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);
            }
            e.Handled = true;
            return true;
        }

        /// <summary>Background (selected or not) for a cell UiKit paints itself; RowPostPaint adds the divider.</summary>
        private static void PaintCellBase(DataGridView g, DataGridViewCellPaintingEventArgs e)
        {
            e.PaintBackground(e.CellBounds, (e.State & DataGridViewElementStates.Selected) != 0);
        }

        // Columns that hold a person's name get an initials avatar ("BR  Bea Ramos").
        private static readonly string[] PersonColumns = { "CustomerName", "FullName", "Customer" };

        private static bool IsPersonColumn(DataGridViewColumn c) =>
            PersonColumns.Contains(string.IsNullOrEmpty(c.DataPropertyName) ? c.Name : c.DataPropertyName);

        private static string Initials(string name)
        {
            var words = (name ?? "").Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries)
                .Where(w => char.IsLetter(w[0])).ToList();
            if (words.Count == 0) return "";
            return words.Count == 1 ? words[0].Substring(0, 1).ToUpperInvariant()
                                    : (words[0].Substring(0, 1) + words[words.Count - 1].Substring(0, 1)).ToUpperInvariant();
        }

        /// <summary>
        /// Text cells: an initials avatar in person columns, and the live-search text highlighted in
        /// amber-soft wherever it appears in the row. Other cells keep the grid's own painting.
        /// </summary>
        private static void PaintTextCell(DataGridView g, DataGridViewCellPaintingEventArgs e)
        {
            if (e.RowIndex < 0 || e.ColumnIndex < 0) return;
            var col = g.Columns[e.ColumnIndex];
            var text = Convert.ToString(e.FormattedValue) ?? "";
            var person = IsPersonColumn(col) && text.Length > 0;
            var query = (FindHost(g)?.Query ?? "").Trim();
            var leftAligned = (e.CellStyle.Alignment & (DataGridViewContentAlignment.TopLeft | DataGridViewContentAlignment.MiddleLeft
                                                       | DataGridViewContentAlignment.BottomLeft)) != 0
                              || e.CellStyle.Alignment == DataGridViewContentAlignment.NotSet;
            var match = query.Length > 0 && leftAligned ? text.IndexOf(query, StringComparison.OrdinalIgnoreCase) : -1;
            var rightAligned = (e.CellStyle.Alignment & (DataGridViewContentAlignment.TopRight | DataGridViewContentAlignment.MiddleRight
                                                        | DataGridViewContentAlignment.BottomRight)) != 0;
            if (rightAligned && text.Any(char.IsDigit))   // amounts: tabular digits, so the column lines up
            {
                PaintCellBase(g, e);
                var sel = (e.State & DataGridViewElementStates.Selected) != 0;
                var cell = new Rectangle(e.CellBounds.X + e.CellStyle.Padding.Left, e.CellBounds.Y,
                    Math.Max(0, e.CellBounds.Width - e.CellStyle.Padding.Left - Px(g, Tokens.S2)), e.CellBounds.Height);
                DrawTabular(e.Graphics, text, e.CellStyle.Font ?? Body(g), cell, sel ? e.CellStyle.SelectionForeColor : e.CellStyle.ForeColor, alignRight: true);
                e.Handled = true;
                return;
            }
            if (!person && match < 0) return;

            var gr = e.Graphics;
            PaintCellBase(g, e);
            var font = e.CellStyle.Font ?? Body(g);
            var x = e.CellBounds.X + e.CellStyle.Padding.Left;
            if (person)
            {
                var d = Px(g, Tokens.Avatar);
                var circle = new Rectangle(x, e.CellBounds.Y + (e.CellBounds.Height - d) / 2, d, d);
                Hq(gr);
                using (var tile = new SolidBrush(Tokens.Tile)) gr.FillEllipse(tile, circle);
                TextRenderer.DrawText(gr, Initials(text), Font(Tokens.Section, g), circle, Tokens.Muted,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
                x += d + Px(g, Tokens.S2);
            }
            var area = new Rectangle(x, e.CellBounds.Y, Math.Max(0, e.CellBounds.Right - x - e.CellStyle.Padding.Right), e.CellBounds.Height);
            const TextFormatFlags flags = TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis
                                          | TextFormatFlags.NoPadding | TextFormatFlags.SingleLine;
            if (match >= 0)
            {
                var before = match == 0 ? 0 : TextRenderer.MeasureText(gr, text.Substring(0, match), font, Size.Empty, flags).Width;
                var width = TextRenderer.MeasureText(gr, text.Substring(match, query.Length), font, Size.Empty, flags).Width;
                var h = font.Height + Px(g, 2);
                var mark = new Rectangle(area.X + before - 1, e.CellBounds.Y + (e.CellBounds.Height - h) / 2, width + 2, h);
                mark.Intersect(area);
                if (mark.Width > 6)
                {
                    Hq(gr);
                    using (var path = Rounded(mark, Px(g, 3)))
                    using (var soft = new SolidBrush(Tokens.AmberSoft)) gr.FillPath(soft, path);
                }
            }
            var selected = (e.State & DataGridViewElementStates.Selected) != 0;
            var fore = selected ? e.CellStyle.SelectionForeColor : e.CellStyle.ForeColor;
            TextRenderer.DrawText(gr, text, font, area, fore, flags);
            e.Handled = true;
        }

        /// <summary>
        /// The same color for the same word everywhere (plan section 6): green done or fine, amber waiting on
        /// someone, red a problem, grey neutral or inactive. "Open" is the one word whose color depends on the
        /// record: red for a complaint (kind "complaint"), grey for an inquiry.
        /// </summary>
        public static PillToken PillFor(string status, string kind = null)
        {
            var word = (status ?? "").Trim().ToLowerInvariant();
            if (word == "open")
                return string.Equals((kind ?? "").Trim(), "complaint", StringComparison.OrdinalIgnoreCase) ? Tokens.Bad : Tokens.Neutral;
            if (word.StartsWith("offline")) return Tokens.Warn;   // Revisions R1: "Offline · 3 waiting to sync" (Not synced stays grey)
            switch (word)
            {
                case "customer": case "active": case "converted": case "resolved": case "recorded": case "sold":
                case "in stock": case "retained":
                    return Tokens.Good;
                case "waiting for stock": case "in progress": case "low stock": case "waiting": case "pending":
                case "at risk": case "ready to call":
                    return Tokens.Warn;
                case "high": case "out of stock": case "lost": case "overdue": case "disabled": case "suspended":
                case "dormant":   // the current segment word (not in section 6); Lab 2 replaces it with At risk / Lost
                    return Tokens.Bad;
                default:          // Contact, Inactive, New, Closed, Low, Medium, Voided, Contacted, Not interested, No response, Service
                    return Tokens.Neutral;
            }
        }

        /// <summary>"Voided" is struck through (plan section 6); every other pill uses the plain pill font.</summary>
        private static Font PillFont(string text, Control at) =>
            Font(string.Equals((text ?? "").Trim(), "Voided", StringComparison.OrdinalIgnoreCase) ? Tokens.PillStruck : Tokens.CaptionStrong, at);

        /// <summary>A pill's width for its word: the text plus 9 px either side (UI Guide .pill).</summary>
        private static int PillWidth(string text, Control at) =>
            TextRenderer.MeasureText(text ?? "", PillFont(text, at), Size.Empty, TextFormatFlags.NoPadding).Width + Px(at, 18);

        private static void DrawPill(Graphics g, Rectangle rect, string text, PillToken token, Control at)
        {
            Hq(g);
            using (var path = Rounded(rect, rect.Height / 2))
            using (var fill = new SolidBrush(token.Back)) g.FillPath(fill, path);
            TextRenderer.DrawText(g, text, PillFont(text, at), rect, token.Fore,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);
        }

        /// <summary>Keeps the current rows visible but dimmed while a new page loads.</summary>
        public static void SetLoading(DataGridView g, bool loading)
        {
            if (g == null) return;
            g.DefaultCellStyle.ForeColor = loading ? Tokens.Line : Tokens.Text;
            g.DefaultCellStyle.SelectionForeColor = loading ? Tokens.Line : Tokens.Text;
            g.Invalidate();
        }

        // =====================================================================================
        // Phase 4 pieces: count chip, link, callout, the panel's summary row and Details rows
        // =====================================================================================
        /// <summary>"Needs you today [9]": a small grey count pill.</summary>
        private static void StyleCountChip(Label l)
        {
            l.AutoSize = false;
            l.Font = Font(Tokens.CaptionStrong, l);
            l.BackColor = Color.Transparent;
            void size() => l.Size = new Size(string.IsNullOrEmpty(l.Text) ? 0
                : TextRenderer.MeasureText(l.Text, l.Font, Size.Empty, TextFormatFlags.NoPadding).Width + Px(l, 16), Px(l, 18));
            size();
            if (!FirstTime(l, "countchip")) return;
            l.TextChanged += (s, e) => { size(); l.Invalidate(); };
            l.Paint += (s, e) =>
            {
                var g = e.Graphics;
                g.Clear(ParentBack(l));
                if (string.IsNullOrEmpty(l.Text)) return;
                Hq(g);
                var r = new Rectangle(0, 0, l.Width - 1, l.Height - 1);
                using (var path = Rounded(r, r.Height / 2))
                using (var fill = new SolidBrush(Tokens.Tile)) g.FillPath(fill, path);
                TextRenderer.DrawText(g, l.Text, l.Font, r, Tokens.TextLabel, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
            };
        }

        /// <summary>"Open Follow-ups", "Open profile": underlined text that acts on a click.</summary>
        private static void StyleLink(Label l)
        {
            l.Font = Font(Tokens.Link, l);
            l.ForeColor = IsInCallout(l) ? Tokens.Warn.Fore : Tokens.TextLabel;
            l.BackColor = Color.Transparent;
            l.Cursor = Cursors.Hand;
        }

        private static bool IsInCallout(Control c) => RoleOf(c.Parent) == "callout";

        /// <summary>A soft amber note inside a form ("This number belongs to Bea Ramos." Open profile).</summary>
        private static void StyleCallout(Control c)
        {
            c.BackColor = Tokens.Warn.Back;
            c.ForeColor = Tokens.Warn.Fore;
            foreach (var l in c.Controls.OfType<Label>().Where(x => RoleOf(x) == null))
            {
                l.Font = Body(l);
                l.ForeColor = Tokens.Warn.Fore;
                l.BackColor = Color.Transparent;
            }
            DoubleBuffer(c);
            if (!FirstTime(c, "callout")) return;
            c.Paint += (s, e) =>
            {
                var g = e.Graphics;
                Hq(g);
                using (var path = Rounded(Half(new Rectangle(0, 0, c.Width - 1, c.Height - 1)), Px(c, Tokens.S2)))
                using (var outside = new Region(new Rectangle(0, 0, c.Width, c.Height)))
                using (var parent = new SolidBrush(ParentBack(c)))
                {
                    outside.Exclude(path);
                    g.FillRegion(parent, outside);
                }
            };
        }

        /// <summary>A quiet note in a form (UI Guide .callout.info): the page color, a thin border, label-colored text.</summary>
        private static void StyleCalloutInfo(Control c)
        {
            c.BackColor = Tokens.Page;
            foreach (var l in c.Controls.OfType<Label>().Where(x => RoleOf(x) == null))
            {
                l.Font = Body(l);
                l.ForeColor = Tokens.TextLabel;
                l.BackColor = Color.Transparent;
            }
            DoubleBuffer(c);
            if (!FirstTime(c, "calloutinfo")) return;
            c.Paint += (s, e) =>
            {
                var g = e.Graphics;
                Hq(g);
                using (var path = Rounded(Half(new Rectangle(0, 0, c.Width - 1, c.Height - 1)), Px(c, Tokens.S2)))
                using (var outside = new Region(new Rectangle(0, 0, c.Width, c.Height)))
                using (var parent = new SolidBrush(ParentBack(c)))
                using (var pen = new Pen(Tokens.Line))
                {
                    outside.Exclude(path);
                    g.FillRegion(parent, outside);
                    g.DrawPath(pen, path);
                }
            };
        }

        /// <summary>
        /// The Insight line under a graph card (Revisions R3): ivory strip, amber bar on its left, rounded corners, caption text.
        /// The view sets its height to fit the text.
        /// </summary>
        private static void StyleInsight(Label l)
        {
            l.BackColor = Tokens.Selected;
            l.ForeColor = Tokens.TextLabel;
            l.Font = Font(Tokens.Caption, l);
            l.Padding = Pad(l, Tokens.S3, Tokens.S1 + 2, Tokens.S2, Tokens.S1 + 2);
            l.TextAlign = ContentAlignment.MiddleLeft;
            DoubleBuffer(l);
            if (!FirstTime(l, "insight")) return;
            l.Paint += (s, e) =>
            {
                var g = e.Graphics;
                Hq(g);
                using (var path = Rounded(Half(new Rectangle(0, 0, l.Width - 1, l.Height - 1)), Px(l, Tokens.S2)))
                using (var outside = new Region(new Rectangle(0, 0, l.Width, l.Height)))
                using (var parent = new SolidBrush(ParentBack(l)))
                using (var amber = new SolidBrush(Tokens.Amber))
                {
                    g.FillRectangle(amber, Px(l, Tokens.S1), Px(l, Tokens.S2), Px(l, Tokens.AccentBar), Math.Max(0, l.Height - Px(l, Tokens.S2) * 2));
                    outside.Exclude(path);
                    g.FillRegion(parent, outside);
                }
            };
        }

        /// <summary>
        /// A graph card's chart-type label (Revisions R5, UI Guide S7 .ty): small muted text in a white pill with a light border,
        /// at the card's top right. The view sets its text; it sizes itself to it and stays right-aligned.
        /// </summary>
        private static void StyleChartType(Label l)
        {
            l.AutoSize = false;
            l.Font = Font(Tokens.Small, l);
            l.ForeColor = Tokens.Muted;
            l.BackColor = Tokens.Surface;
            l.TextAlign = ContentAlignment.MiddleCenter;
            DoubleBuffer(l);
            if (!FirstTime(l, "charttype")) return;
            void Fit()
            {
                var right = l.Right;
                var width = string.IsNullOrEmpty(l.Text) ? 0 : TextRenderer.MeasureText(l.Text, l.Font).Width + Px(l, Tokens.S3);
                l.Size = new Size(width, Px(l, Tokens.HPill - 4));
                l.Left = right - width;
            }
            l.TextChanged += (s, e) => Fit();
            Fit();
            l.Paint += (s, e) =>
            {
                var g = e.Graphics;
                Hq(g);
                using (var path = Rounded(Half(new Rectangle(0, 0, l.Width - 1, l.Height - 1)), Math.Max(1, l.Height / 2)))
                using (var outside = new Region(new Rectangle(0, 0, l.Width, l.Height)))
                using (var parent = new SolidBrush(ParentBack(l)))
                using (var pen = new Pen(Tokens.Line))
                {
                    outside.Exclude(path);
                    g.FillRegion(parent, outside);
                    g.DrawPath(pen, path);
                }
            };
        }

        // ---------------- Rating: five stars (Tag "stars" on a Panel) ----------------
        private sealed class StarState { public int Value; public int Hover; public event Action Changed; public void Raise() => Changed?.Invoke(); }
        private static readonly ConditionalWeakTable<Control, StarState> Stars = new ConditionalWeakTable<Control, StarState>();

        private static void StyleStars(Control c)
        {
            c.BackColor = Color.Transparent;
            c.Height = Px(c, Tokens.Star + 4);
            c.Cursor = Cursors.Hand;
            DoubleBuffer(c);
            if (!FirstTime(c, "stars")) return;
            var st = Stars.GetOrCreateValue(c);
            int starAt(int x) => Math.Max(0, Math.Min(5, x / Math.Max(1, Px(c, Tokens.Star + Tokens.StarGap)) + 1));
            c.MouseMove += (s, e) => { var v = e.X <= Px(c, 5 * (Tokens.Star + Tokens.StarGap)) ? starAt(e.X) : 0; if (v != st.Hover) { st.Hover = v; c.Invalidate(); } };
            c.MouseLeave += (s, e) => { st.Hover = 0; c.Invalidate(); };
            c.MouseClick += (s, e) => { var v = starAt(e.X); if (e.X <= Px(c, 5 * (Tokens.Star + Tokens.StarGap))) { st.Value = v; st.Raise(); c.Invalidate(); } };
            c.Paint += (s, e) =>
            {
                var g = e.Graphics;
                Hq(g);
                var shown = st.Hover > 0 ? st.Hover : st.Value;
                int size = Px(c, Tokens.Star), gap = Px(c, Tokens.StarGap);
                for (var i = 0; i < 5; i++)
                    using (var path = StarPath(new RectangleF(i * (size + gap) + 1, 1, size, size)))
                    {
                        if (i < shown) using (var fill = new SolidBrush(Tokens.Amber)) g.FillPath(fill, path);
                        using (var pen = new Pen(i < shown ? Tokens.Amber : Tokens.LineStrong, Math.Max(1.2f, Px(c, 1.4f))) { LineJoin = LineJoin.Round })
                            g.DrawPath(pen, path);
                    }
            };
        }

        private static GraphicsPath StarPath(RectangleF r)
        {
            var points = new PointF[10];
            float cx = r.X + r.Width / 2, cy = r.Y + r.Height / 2 + r.Height * 0.04f, outer = r.Width / 2, inner = outer * 0.45f;
            for (var i = 0; i < 10; i++)
            {
                var angle = -Math.PI / 2 + i * Math.PI / 5;
                var rad = i % 2 == 0 ? outer : inner;
                points[i] = new PointF(cx + (float)(Math.Cos(angle) * rad), cy + (float)(Math.Sin(angle) * rad));
            }
            var path = new GraphicsPath();
            path.AddPolygon(points);
            return path;
        }

        /// <summary>The rating chosen in a stars control (0 = none yet).</summary>
        public static int GetStars(Control c) => Stars.TryGetValue(c, out var st) ? st.Value : 0;

        public static void SetStars(Control c, int value)
        {
            Stars.GetOrCreateValue(c).Value = Math.Max(0, Math.Min(5, value));
            c.Invalidate();
        }

        /// <summary>Runs when the person clicks a star.</summary>
        public static void OnStarsChanged(Control c, Action changed) => Stars.GetOrCreateValue(c).Changed += changed;

        private static readonly ConditionalWeakTable<Control, List<KeyValuePair<string, string>>> Pairs =
            new ConditionalWeakTable<Control, List<KeyValuePair<string, string>>>();

        private static List<KeyValuePair<string, string>> PairsOf(Control c)
        {
            if (!Pairs.TryGetValue(c, out var list)) { list = new List<KeyValuePair<string, string>>(); Pairs.Add(c, list); }
            return list;
        }

        /// <summary>The panel's summary row: a bordered strip of cells, a small label over a bold value (UI Guide .sum).</summary>
        private static void StyleSummary(Control c)
        {
            c.BackColor = Color.Transparent;
            DoubleBuffer(c);
            c.Height = Px(c, Tokens.HSummary);
            if (!FirstTime(c, "summary")) return;
            c.Resize += (s, e) => c.Invalidate();
            c.Paint += (s, e) =>
            {
                var g = e.Graphics;
                var items = PairsOf(c);
                Hq(g);
                var rect = new Rectangle(0, 0, c.Width - 1, c.Height - 1);
                using (var path = Rounded(Half(rect), Px(c, Tokens.S2)))
                using (var pen = new Pen(Tokens.Line)) g.DrawPath(pen, path);
                if (items.Count == 0) return;
                var w = c.Width / (float)items.Count;
                Font small = Font(Tokens.Small, c), value = Font(Tokens.SummaryValue, c);
                int padX = Px(c, 10), padY = Px(c, 8);
                for (var i = 0; i < items.Count; i++)
                {
                    var x = (int)Math.Round(i * w);
                    if (i > 0) using (var line = new SolidBrush(Tokens.Line)) g.FillRectangle(line, x, 1, 1, c.Height - 2);
                    var cell = new Rectangle(x + padX, padY, (int)w - padX * 2, c.Height - padY * 2);
                    const TextFormatFlags one = TextFormatFlags.Left | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis | TextFormatFlags.SingleLine;
                    TextRenderer.DrawText(g, items[i].Key, small, new Rectangle(cell.X, cell.Y, cell.Width, small.Height), Tokens.Muted, one);
                    TextRenderer.DrawText(g, items[i].Value ?? "", value, new Rectangle(cell.X, cell.Y + small.Height + Px(c, 2), cell.Width, value.Height), Tokens.Text, one);
                }
            };
        }

        /// <summary>Sets the summary row's cells: label and value ("Lifetime value", "₱184,370").</summary>
        public static void SetSummary(Control summary, IEnumerable<KeyValuePair<string, string>> cells)
        {
            var list = PairsOf(summary);
            list.Clear();
            list.AddRange(cells);
            summary.Invalidate();
        }

        /// <summary>Details rows: a muted label column (118 px) and the value (UI Guide .kv). Grows with its rows.</summary>
        private static void StyleKeyValues(Control c)
        {
            c.BackColor = Color.Transparent;
            DoubleBuffer(c);
            FitKeyValues(c);
            if (!FirstTime(c, "kv")) return;
            c.Resize += (s, e) => c.Invalidate();
            c.Paint += (s, e) =>
            {
                var g = e.Graphics;
                var rows = PairsOf(c);
                var h = Px(c, Tokens.HKeyValue);
                var key = Px(c, Tokens.WKey);
                const TextFormatFlags one = TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis | TextFormatFlags.SingleLine;
                for (var i = 0; i < rows.Count; i++)
                {
                    TextRenderer.DrawText(g, rows[i].Key, Body(c), new Rectangle(0, i * h, key - Px(c, 10), h), Tokens.Muted, one);
                    TextRenderer.DrawText(g, string.IsNullOrEmpty(rows[i].Value) ? "—" : rows[i].Value, Body(c),
                        new Rectangle(key, i * h, Math.Max(0, c.Width - key), h), Tokens.Text, one);
                }
            };
        }

        private static void FitKeyValues(Control c)
        {
            if (c.Dock != DockStyle.None) return;
            c.Height = Math.Max(1, PairsOf(c).Count) * Px(c, Tokens.HKeyValue);
        }

        public static void SetKeyValues(Control kv, IEnumerable<KeyValuePair<string, string>> rows)
        {
            var list = PairsOf(kv);
            list.Clear();
            list.AddRange(rows);
            FitKeyValues(kv);
            kv.Invalidate();
        }

        // =====================================================================================
        // Light sidebar shell (UI Guide "Shell"): sidebar, search, tiles, shortcuts, pills, cards, top bar
        // =====================================================================================
        private enum NavKind { Tile, Shortcut, Pill }

        private sealed class NavLook
        {
            public NavKind Kind;
            public IconToken Icon;
            public string Dot;      // shortcut dot: "bad", "warn" or null (grey)
            public string Count;    // shortcut count
            public bool Hover;
            public bool Compact;    // collapsed sidebar: the icon only
        }

        private static readonly ConditionalWeakTable<ButtonBase, NavLook> NavLooks = new ConditionalWeakTable<ButtonBase, NavLook>();

        private static NavLook NavLookOf(ButtonBase b)
        {
            if (!NavLooks.TryGetValue(b, out var look)) { look = new NavLook(); NavLooks.Add(b, look); }
            return look;
        }

        private static void StyleSidebar(Control c)
        {
            c.BackColor = Tokens.SidebarLight;
            c.ForeColor = Tokens.Text;
            DoubleBuffer(c);
            if (!FirstTime(c, "lightsidebar")) return;
            c.Paint += (s, e) => { using (var line = new SolidBrush(Tokens.Line)) e.Graphics.FillRectangle(line, c.Width - 1, 0, 1, c.Height); };
            c.Resize += (s, e) => c.Invalidate();
        }

        /// <summary>Sets a tile's or pill's icon (Models.Icons).</summary>
        public static void SetNavIcon(ButtonBase b, IconToken icon)
        {
            NavLookOf(b).Icon = icon;
            b.Invalidate();
        }

        /// <summary>Collapsed sidebar: a tile shows only its icon.</summary>
        public static void SetNavCompact(ButtonBase b, bool compact)
        {
            NavLookOf(b).Compact = compact;
            b.Invalidate();
        }

        /// <summary>
        /// A drop-down menu (the user card's Change password / Sign out) in the app's look: white, a thin
        /// border, Inter, and the hovered item in the tile color instead of the system blue.
        /// </summary>
        public static void StyleMenu(ToolStripDropDown menu, Control at)
        {
            menu.Font = Body(at);
            menu.BackColor = Tokens.Surface;
            menu.ForeColor = Tokens.Text;
            menu.Renderer = new ToolStripProfessionalRenderer(new MenuColors()) { RoundedEdges = false };
            menu.Padding = Pad(at, 0, Tokens.S1, 0, Tokens.S1);
            foreach (ToolStripItem item in menu.Items)
            {
                item.Padding = Pad(at, Tokens.S1, Tokens.S1, Tokens.S2, Tokens.S1);
                item.ForeColor = Tokens.Text;
            }
        }

        private sealed class MenuColors : ProfessionalColorTable
        {
            public override Color MenuBorder => Tokens.Line;
            public override Color MenuItemBorder => Tokens.Tile;
            public override Color MenuItemSelected => Tokens.Tile;
            public override Color MenuItemSelectedGradientBegin => Tokens.Tile;
            public override Color MenuItemSelectedGradientEnd => Tokens.Tile;
            public override Color ToolStripDropDownBackground => Tokens.Surface;
            public override Color ImageMarginGradientBegin => Tokens.Surface;
            public override Color ImageMarginGradientMiddle => Tokens.Surface;
            public override Color ImageMarginGradientEnd => Tokens.Surface;
            public override Color SeparatorDark => Tokens.Line;
            public override Color SeparatorLight => Tokens.Surface;
        }

        /// <summary>A shortcut row: its dot ("bad" red, "warn" amber, null grey) and its count.</summary>
        public static void SetShortcut(ButtonBase b, string dot, string count)
        {
            var look = NavLookOf(b);
            look.Dot = dot;
            look.Count = count;
            b.Invalidate();
        }

        private static void StyleNavItem(ButtonBase b, NavKind kind)
        {
            NavLookOf(b).Kind = kind;
            b.FlatStyle = FlatStyle.Flat;
            b.FlatAppearance.BorderSize = 0;
            b.Cursor = Cursors.Hand;
            b.Font = Font(kind == NavKind.Tile ? Tokens.NavTile : Tokens.Body, b);
            if (b is Button btn) btn.UseVisualStyleBackColor = false;
            DoubleBuffer(b);
            if (!FirstTime(b, "navitem")) return;
            b.MouseEnter += (s, e) => { NavLookOf(b).Hover = true; b.Invalidate(); };
            b.MouseLeave += (s, e) => { NavLookOf(b).Hover = false; b.Invalidate(); };
            b.TextChanged += (s, e) => b.Invalidate();
            b.Paint += (s, e) => PaintNavItem(b, e.Graphics);
        }

        private static void PaintNavItem(ButtonBase b, Graphics g)
        {
            var look = NavLookOf(b);
            var current = b is Button cb && CurrentNav.TryGetValue(cb, out _);
            g.Clear(ParentBack(b));
            Hq(g);
            var rect = new Rectangle(0, 0, b.Width - 1, b.Height - 1);
            var focus = b.Focused && b.ShowFocusCuesSafe();
            switch (look.Kind)
            {
                case NavKind.Tile:
                {
                    var back = current ? Tokens.Espresso : look.Hover ? Tokens.Page : Tokens.Surface;
                    using (var path = Rounded(Half(rect), Px(b, Tokens.RCard)))
                    {
                        using (var fill = new SolidBrush(back)) g.FillPath(fill, path);
                        using (var pen = new Pen(current ? Tokens.Espresso : focus ? Tokens.Amber : Tokens.Line)) g.DrawPath(pen, path);
                    }
                    var icon = Px(b, Tokens.TileIcon);
                    if (look.Compact)   // collapsed sidebar: just the icon, centered
                    {
                        DrawIcon(g, look.Icon, new RectangleF((b.Width - icon) / 2f, (b.Height - icon) / 2f, icon, icon), current ? Tokens.Amber : Tokens.TextLabel);
                        break;
                    }
                    var top = Px(b, 11);
                    DrawIcon(g, look.Icon, new RectangleF((b.Width - icon) / 2f, top, icon, icon), current ? Tokens.Amber : Tokens.TextLabel);
                    var font = Font(current ? Tokens.ChipStrong : Tokens.NavTile, b);
                    var textTop = top + icon + Px(b, 5);
                    TextRenderer.DrawText(g, b.Text, font, new Rectangle(Px(b, 4), textTop, b.Width - Px(b, 8), b.Height - textTop - Px(b, 4)),
                        current ? Tokens.OnDark : Tokens.TextLabel, TextFormatFlags.HorizontalCenter | TextFormatFlags.Top | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);
                    if (NavBadges.TryGetValue((Button)b, out var badge) && !string.IsNullOrEmpty(badge.Text))
                    {
                        var bf = Font(Tokens.CaptionStrong, b);
                        var size = TextRenderer.MeasureText(g, badge.Text, bf, Size.Empty, TextFormatFlags.NoPadding);
                        var h = Px(b, 17);
                        var w = Math.Max(h, size.Width + Px(b, 12));
                        var r = new Rectangle(b.Width - w - Px(b, 6), Px(b, 6), w, h);
                        using (var path = Rounded(r, h / 2))
                        using (var fill = new SolidBrush(Tokens.Amber)) g.FillPath(fill, path);
                        TextRenderer.DrawText(g, badge.Text, bf, r, Tokens.Espresso, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
                    }
                    break;
                }
                case NavKind.Shortcut:
                {
                    if (look.Hover || focus)
                        using (var path = Rounded(rect, Px(b, Tokens.RControl)))
                        using (var fill = new SolidBrush(Tokens.Tile)) g.FillPath(fill, path);
                    var dot = Px(b, Tokens.Dot);
                    var pad = Px(b, 6);
                    var color = look.Dot == "bad" ? Tokens.ErrorLine : look.Dot == "warn" ? Tokens.Amber : Tokens.LineStrong;
                    using (var fill = new SolidBrush(color)) g.FillEllipse(fill, pad, (b.Height - dot) / 2f, dot, dot);
                    var countW = 0;
                    if (!string.IsNullOrEmpty(look.Count))
                    {
                        var cf = Font(Tokens.Caption, b);
                        countW = TextRenderer.MeasureText(g, look.Count, cf, Size.Empty, TextFormatFlags.NoPadding).Width;
                        TextRenderer.DrawText(g, look.Count, cf, new Rectangle(b.Width - pad - countW, 0, countW, b.Height), Tokens.Muted,
                            TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
                    }
                    var x = pad + dot + Px(b, 8);
                    TextRenderer.DrawText(g, b.Text, Body(b), new Rectangle(x, 0, Math.Max(0, b.Width - x - countW - pad * 2), b.Height), Tokens.TextLabel,
                        TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);
                    break;
                }
                case NavKind.Pill:
                {
                    var back = current ? Tokens.Espresso : look.Hover ? Tokens.Page : Tokens.Surface;
                    using (var path = Rounded(Half(rect), Px(b, Tokens.RCard - 2)))
                    {
                        using (var fill = new SolidBrush(back)) g.FillPath(fill, path);
                        using (var pen = new Pen(current ? Tokens.Espresso : focus ? Tokens.Amber : Tokens.Line)) g.DrawPath(pen, path);
                    }
                    var icon = Px(b, 14);
                    var pad = Px(b, 9);
                    DrawIcon(g, look.Icon, new RectangleF(pad, (b.Height - icon) / 2f, icon, icon), current ? Tokens.Amber : Tokens.TextLabel);
                    var x = pad + icon + Px(b, 8);
                    TextRenderer.DrawText(g, b.Text, current ? Font(Tokens.BodyStrong, b) : Body(b), new Rectangle(x, 0, b.Width - x - pad, b.Height),
                        current ? Tokens.OnDark : Tokens.TextLabel, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);
                    break;
                }
            }
        }

        /// <summary>A rounded card face painted on a panel (the plan card in white, the user card in espresso).</summary>
        private static void StyleCardFace(Control c, Color face, Color border)
        {
            c.BackColor = face;
            c.ForeColor = face == Tokens.Espresso ? Tokens.OnDark : Tokens.Text;
            DoubleBuffer(c);
            if (!FirstTime(c, "cardface")) return;
            c.Paint += (s, e) =>
            {
                var g = e.Graphics;
                Hq(g);
                var rect = new Rectangle(0, 0, c.Width - 1, c.Height - 1);
                using (var path = Rounded(Half(rect), Px(c, Tokens.RCard)))
                using (var outside = new Region(new Rectangle(0, 0, c.Width, c.Height)))
                using (var parent = new SolidBrush(ParentBack(c)))
                {
                    outside.Exclude(path);
                    g.FillRegion(parent, outside);
                    if (!border.IsEmpty) using (var pen = new Pen(border)) g.DrawPath(pen, path);
                }
            };
            c.Resize += (s, e) => c.Invalidate();
        }

        private static readonly ConditionalWeakTable<Control, object> BarValues = new ConditionalWeakTable<Control, object>();

        private static void StyleBar(Control c)
        {
            c.BackColor = ParentBack(c);
            c.Height = Px(c, Tokens.BarHeight);
            DoubleBuffer(c);
            if (!FirstTime(c, "bar")) return;
            c.Paint += (s, e) =>
            {
                var g = e.Graphics;
                g.Clear(ParentBack(c));
                Hq(g);
                var rect = new Rectangle(0, 0, c.Width, c.Height);
                using (var path = Rounded(rect, c.Height / 2))
                using (var track = new SolidBrush(Tokens.Tile)) g.FillPath(track, path);
                var value = BarValues.TryGetValue(c, out var v) ? (double)v : 0;
                var w = (int)Math.Round(c.Width * Math.Max(0, Math.Min(1, value)));
                if (w <= 0) return;
                using (var path = Rounded(new Rectangle(0, 0, Math.Max(w, c.Height), c.Height), c.Height / 2))
                using (var fill = new SolidBrush(Tokens.Amber)) g.FillPath(fill, path);
            };
        }

        /// <summary>The plan card's bar: 0 to 1.</summary>
        public static void SetBar(Control bar, double value)
        {
            BarValues.Remove(bar);
            BarValues.Add(bar, value);
            bar.Invalidate();
        }

        private static void StyleAvatar(Label l)
        {
            l.AutoSize = false;
            l.BackColor = Color.Transparent;
            l.Font = Font(l.Height >= Px(l, 32) ? Tokens.SmallStrong : Tokens.Section, l);
            if (!FirstTime(l, "avatar")) return;
            l.Paint += (s, e) =>
            {
                var g = e.Graphics;
                g.Clear(ParentBack(l));
                Hq(g);
                var d = Math.Min(l.Width, l.Height) - 1;
                var circle = new Rectangle((l.Width - d) / 2, (l.Height - d) / 2, d, d);
                var onDark = IsOnDark(l);
                using (var fill = new SolidBrush(onDark ? Tokens.Amber : Tokens.AmberSoft)) g.FillEllipse(fill, circle);
                TextRenderer.DrawText(g, Initials(l.Text), l.Font, circle, onDark ? Tokens.Espresso : Tokens.Warn.Fore,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
            };
        }

        private static readonly ConditionalWeakTable<ButtonBase, IconToken> ButtonIcons = new ConditionalWeakTable<ButtonBase, IconToken>();
        private static readonly ConditionalWeakTable<ButtonBase, object> BellDots = new ConditionalWeakTable<ButtonBase, object>();

        /// <summary>A small icon-only button: the sidebar's collapse, the user card's menu, the top bar's bell.</summary>
        private static void StyleIconButton(ButtonBase b, IconToken icon, bool onDark, bool framed)
        {
            if (!ButtonIcons.TryGetValue(b, out _)) ButtonIcons.Add(b, icon);
            b.FlatStyle = FlatStyle.Flat;
            b.FlatAppearance.BorderSize = 0;
            b.Cursor = Cursors.Hand;
            if (b is Button btn) btn.UseVisualStyleBackColor = false;
            DoubleBuffer(b);
            if (!FirstTime(b, "iconbutton")) return;
            var hover = false;
            b.MouseEnter += (s, e) => { hover = true; b.Invalidate(); };
            b.MouseLeave += (s, e) => { hover = false; b.Invalidate(); };
            b.Paint += (s, e) =>
            {
                var g = e.Graphics;
                g.Clear(ParentBack(b));
                Hq(g);
                var rect = new Rectangle(0, 0, b.Width - 1, b.Height - 1);
                using (var path = Rounded(Half(rect), Px(b, Tokens.RCard - 2)))
                {
                    if (hover) using (var fill = new SolidBrush(onDark ? Tokens.EspressoRaised : Tokens.Tile)) g.FillPath(fill, path);
                    if (framed) using (var pen = new Pen(Tokens.Line)) g.DrawPath(pen, path);
                }
                ButtonIcons.TryGetValue(b, out var current);
                var size = Px(b, 14);
                DrawIcon(g, current, new RectangleF((b.Width - size) / 2f, (b.Height - size) / 2f, size, size), onDark ? Tokens.OnDarkMuted : Tokens.TextLabel);
                if (BellDots.TryGetValue(b, out _))
                {
                    var dot = Px(b, Tokens.BellDot);
                    using (var red = new SolidBrush(Tokens.ErrorLine)) g.FillEllipse(red, b.Width - dot - Px(b, 6), Px(b, 5), dot, dot);
                }
            };
        }

        /// <summary>Swaps an icon button's icon (collapse ⇄ expand).</summary>
        public static void SetButtonIcon(ButtonBase b, IconToken icon)
        {
            ButtonIcons.Remove(b);
            ButtonIcons.Add(b, icon);
            b.Invalidate();
        }

        /// <summary>The bell's red dot: something needs someone to act.</summary>
        public static void SetBellDot(ButtonBase bell, bool on)
        {
            BellDots.Remove(bell);
            if (on) BellDots.Add(bell, Marker);
            bell.Invalidate();
        }

        /// <summary>"CRM FOR CAMERA STORES": small amber capitals spaced wide (UI Guide .lockup small, letter-spacing .32em).</summary>
        private static void StyleSpacedCaps(Label l)
        {
            l.Font = Font(Tokens.LockupCaption, l);
            l.ForeColor = Tokens.Amber;
            l.BackColor = Color.Transparent;
            if (!FirstTime(l, "spacedcaps")) return;
            l.Text = l.Text.ToUpperInvariant();
            l.Paint += (s, e) =>
            {
                var g = e.Graphics;
                g.Clear(ParentBack(l));
                var spacing = l.Font.Size * 0.32f;
                float x = 0;
                foreach (var ch in l.Text)
                {
                    var w = TextRenderer.MeasureText(g, ch.ToString(), l.Font, Size.Empty, GlyphFlags).Width;
                    if (ch == ' ') w = Math.Max(w, (int)(l.Font.Size * 0.3f));
                    TextRenderer.DrawText(g, ch.ToString(), l.Font, new Point((int)Math.Round(x), 0), l.ForeColor, GlyphFlags);
                    x += w + spacing;
                }
            };
        }

        /// <summary>"Work / Customers": the groups muted, the current screen bold.</summary>
        private static void StyleCrumb(Label l)
        {
            l.Font = Font(Tokens.Caption, l);
            l.BackColor = Color.Transparent;
            l.ForeColor = Tokens.Muted;
            if (!FirstTime(l, "crumb")) return;
            l.TextChanged += (s, e) => l.Invalidate();
            l.Paint += (s, e) =>
            {
                var g = e.Graphics;
                g.Clear(ParentBack(l));
                var parts = (l.Text ?? "").Split(new[] { " / " }, StringSplitOptions.None);
                var x = 0;
                Font plain = Font(Tokens.Caption, l), bold = Font(Tokens.CaptionStrong, l);
                for (var i = 0; i < parts.Length; i++)
                {
                    var last = i == parts.Length - 1;
                    var f = last ? bold : plain;
                    var size = TextRenderer.MeasureText(g, parts[i], f, Size.Empty, GlyphFlags);
                    TextRenderer.DrawText(g, parts[i], f, new Point(x, (l.Height - size.Height) / 2), last ? Tokens.Text : Tokens.Muted, GlyphFlags);
                    x += size.Width;
                    if (last) break;
                    var sep = "  /  ";
                    var ss = TextRenderer.MeasureText(g, sep, plain, Size.Empty, GlyphFlags);
                    TextRenderer.DrawText(g, sep, plain, new Point(x, (l.Height - ss.Height) / 2), Tokens.LineStrong, GlyphFlags);
                    x += ss.Width;
                }
            };
        }

        /// <summary>The sidebar search: a search icon on the left and a Ctrl K key cap on the right, inside the field.</summary>
        private static void StyleNavSearch(TextBox tb)
        {
            StyleInput(tb);
            if (!FirstTime(tb, "navsearch")) return;
            void hook(Control parent)
            {
                if (parent == null || !FirstTime(parent, "navsearchpaint")) return;
                parent.Paint += (s, e) =>
                {
                    if (!tb.Visible) return;
                    var g = e.Graphics;
                    var frame = FrameBounds(tb);
                    var icon = Px(tb, 13);
                    DrawIcon(g, Icons.Search, new RectangleF(frame.X + Px(tb, 9), frame.Y + (frame.Height - icon) / 2f, icon, icon), Tokens.Muted);
                    var font = Font(Tokens.CaptionStrong, tb);
                    const string key = "Ctrl K";
                    var size = TextRenderer.MeasureText(g, key, font, Size.Empty, GlyphFlags);
                    var cap = new Rectangle(frame.Right - size.Width - Px(tb, 10 + 8), frame.Y + (frame.Height - size.Height - Px(tb, 6)) / 2,
                        size.Width + Px(tb, 10), size.Height + Px(tb, 6));
                    Hq(g);
                    using (var path = Rounded(Half(cap), Px(tb, 4)))
                    using (var fill = new SolidBrush(Tokens.Surface))
                    using (var pen = new Pen(Tokens.LineStrong))
                    { g.FillPath(fill, path); g.DrawPath(pen, path); }
                    TextRenderer.DrawText(g, key, font, cap, Tokens.TextLabel, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
                };
            }
            hook(tb.Parent);
        }

        // =====================================================================================
        // Tabular digits: GDI cannot switch on Inter's "tnum", so each digit gets the widest digit's width
        // =====================================================================================
        private const TextFormatFlags GlyphFlags = TextFormatFlags.NoPadding | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix;
        private static readonly Dictionary<Font, int> DigitWidths = new Dictionary<Font, int>();

        // Measured with the Graphics being drawn on: without it, TextRenderer adds about 10 px to a single glyph.
        private static int DigitWidth(Graphics g, Font f)
        {
            if (DigitWidths.TryGetValue(f, out var w)) return w;
            w = 0;
            for (var d = '0'; d <= '9'; d++) w = Math.Max(w, TextRenderer.MeasureText(g, d.ToString(), f, Size.Empty, GlyphFlags).Width);
            DigitWidths[f] = w;
            return w;
        }

        /// <summary>Draws a number so its digits line up with the numbers above and below it (amounts, Home numbers).</summary>
        private static void DrawTabular(Graphics g, string text, Font f, Rectangle area, Color color, bool alignRight)
        {
            if (string.IsNullOrEmpty(text)) return;
            var dw = DigitWidth(g, f);
            var widths = text.Select(ch => char.IsDigit(ch) ? dw : TextRenderer.MeasureText(g, ch.ToString(), f, Size.Empty, GlyphFlags).Width).ToArray();
            var total = widths.Sum();
            if (total > area.Width)
            {
                TextRenderer.DrawText(g, text, f, area, color, (alignRight ? TextFormatFlags.Right : TextFormatFlags.Left)
                    | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);
                return;
            }
            var x = alignRight ? area.Right - total : area.X;
            var h = TextRenderer.MeasureText(g, "0", f, Size.Empty, GlyphFlags).Height;
            var y = area.Y + (area.Height - h) / 2;
            for (var i = 0; i < text.Length; i++)
            {
                var ch = text[i].ToString();
                var offset = char.IsDigit(text[i]) ? (dw - TextRenderer.MeasureText(g, ch, f, Size.Empty, GlyphFlags).Width) / 2 : 0;
                TextRenderer.DrawText(g, ch, f, new Point(x + offset, y), color, GlyphFlags);
                x += widths[i];
            }
        }

        // =====================================================================================
        // Status pill (Tag "status-pill"): a Label that shows its word as a pill, colored by plan section 6
        // =====================================================================================
        private static readonly ConditionalWeakTable<Control, string> PillKinds = new ConditionalWeakTable<Control, string>();

        private static void StyleStatusPill(Label l)
        {
            l.AutoSize = false;
            l.BackColor = Color.Transparent;
            l.Font = Font(Tokens.CaptionStrong, l);
            SizeStatusPill(l);
            if (!FirstTime(l, "statuspill")) return;
            l.TextChanged += (s, e) => { SizeStatusPill(l); l.Invalidate(); };
            l.Paint += (s, e) =>
            {
                e.Graphics.Clear(ParentBack(l));
                if (string.IsNullOrEmpty(l.Text)) return;
                PillKinds.TryGetValue(l, out var kind);
                DrawPill(e.Graphics, new Rectangle(0, 0, l.Width - 1, l.Height - 1), l.Text, PillFor(l.Text, kind), l);
            };
        }

        private static void SizeStatusPill(Label l) =>
            l.Size = new Size(string.IsNullOrEmpty(l.Text) ? 0 : PillWidth(l.Text, l), Px(l, Tokens.HPill - 2));

        /// <summary>Sets a status pill's word. kind names the record when the word's color depends on it ("complaint").</summary>
        public static void SetStatus(Label pill, string status, string kind = null)
        {
            if (pill == null) return;
            PillKinds.Remove(pill);
            if (!string.IsNullOrEmpty(kind)) PillKinds.Add(pill, kind);
            pill.Text = status ?? "";
            pill.Visible = !string.IsNullOrEmpty(status);
            pill.Invalidate();
        }

        // =====================================================================================
        // Field errors (Tag "field-error"): red text under the field; the field gets a red border and a soft red ring.
        // An error label belongs to the field with the same name after its prefix: txtMobile -> errMobile.
        // =====================================================================================
        private static readonly ConditionalWeakTable<Control, object> FieldErrors = new ConditionalWeakTable<Control, object>();

        private static void StyleFieldError(Label l)
        {
            l.Font = Font(Tokens.FieldError, l);
            l.ForeColor = Tokens.Error;
            l.BackColor = Color.Transparent;
        }

        /// <summary>Shows message under the field (plan section 7 wording) and marks the field; null clears it.</summary>
        public static void SetFieldError(Control field, string message)
        {
            if (field == null) return;
            MarkField(field, !string.IsNullOrEmpty(message));
            var label = ErrorLabelFor(field);
            if (label != null) label.Text = message ?? "";
        }

        /// <summary>One message for several fields, in an error label of its own (e.g. under the lines of a sale).</summary>
        public static void ShowFieldError(Label errorLabel, string message, params Control[] fields)
        {
            if (errorLabel != null) errorLabel.Text = message ?? "";
            foreach (var f in fields ?? new Control[0]) MarkField(f, !string.IsNullOrEmpty(message));
        }

        /// <summary>Clears every field error under root (before saving again).</summary>
        public static void ClearFieldErrors(Control root)
        {
            foreach (var c in AllUnder(root).ToList())
            {
                if (FieldErrors.TryGetValue(c, out _)) MarkField(c, false);
                if (c is Label l && RoleOf(l) == "field-error") l.Text = "";
            }
        }

        /// <summary>True when the field shows an error.</summary>
        public static bool HasFieldError(Control field) => field != null && FieldErrors.TryGetValue(field, out _);

        private static void MarkField(Control field, bool on)
        {
            if (field == null) return;
            FieldErrors.Remove(field);
            if (on) FieldErrors.Add(field, Marker);
            if (FirstTime(field, "errorclear"))   // typing a fix clears the red
                field.TextChanged += (s, e) =>
                {
                    if (!FieldErrors.TryGetValue(field, out _) || !field.ContainsFocus) return;
                    SetFieldError(field, null);
                };
            field.Parent?.Invalidate();
            field.Invalidate();
        }

        private static Label ErrorLabelFor(Control field)
        {
            var name = field.Name ?? "";
            var i = 0;
            while (i < name.Length && char.IsLower(name[i])) i++;
            if (i == name.Length) return null;
            var wanted = "err" + name.Substring(i);
            for (var p = field.Parent; p != null; p = p.Parent)
            {
                var hit = p.Controls.Find(wanted, true).OfType<Label>().FirstOrDefault(l => RoleOf(l) == "field-error");
                if (hit != null) return hit;
                if (p is Form || p is UserControl) break;
            }
            return null;
        }

        private static IEnumerable<Control> AllUnder(Control root)
        {
            foreach (Control c in root.Controls)
            {
                yield return c;
                foreach (var d in AllUnder(c)) yield return d;
            }
        }

        // =====================================================================================
        // Timeline (Tag "timeline" on a Panel): dot · title over a gray detail line · date with a pill on the right
        // =====================================================================================
        private sealed class TimelineState
        {
            public List<TimelineEntry> Entries = new List<TimelineEntry>();
            public Action<TimelineEntry> Open;
            public Action<TimelineEntry, string> Act;
            public string Empty = "Nothing here yet.";
            public int Hover = -1;
            public readonly List<Tuple<Rectangle, TimelineEntry, string>> Buttons = new List<Tuple<Rectangle, TimelineEntry, string>>();
            public bool HasActions => Entries.Any(x => x.Actions != null && x.Actions.Length > 0);
        }

        /// <summary>One entry's height: taller when entries carry buttons, so the buttons sit on their own line.</summary>
        private static int TimelineRowHeight(Control host) =>
            Px(host, Tokens.HTimelineRow + (TimelineOf(host).HasActions ? Tokens.HSmallButton + Tokens.S2 : 0));

        private static Tuple<Rectangle, TimelineEntry, string> TimelineButtonAt(Control host, Point at) =>
            TimelineOf(host).Buttons.FirstOrDefault(b => b.Item1.Contains(at));

        private static readonly ConditionalWeakTable<Control, TimelineState> Timelines = new ConditionalWeakTable<Control, TimelineState>();

        private static TimelineState TimelineOf(Control host)
        {
            if (!Timelines.TryGetValue(host, out var st)) { st = new TimelineState(); Timelines.Add(host, st); }
            return st;
        }

        private static void StyleTimeline(Control host)
        {
            host.BackColor = Color.Transparent;
            DoubleBuffer(host);
            FitTimeline(host);
            if (!FirstTime(host, "timeline")) return;
            host.Paint += (s, e) => PaintTimeline(host, e.Graphics);
            host.Resize += (s, e) => host.Invalidate();
            int rowAt(int y) => y / Math.Max(1, TimelineRowHeight(host));
            host.MouseMove += (s, e) =>
            {
                var st = TimelineOf(host);
                var onButton = TimelineButtonAt(host, e.Location) != null;
                var row = st.Open == null || rowAt(e.Y) >= st.Entries.Count ? -1 : rowAt(e.Y);
                host.Cursor = row >= 0 || onButton ? Cursors.Hand : Cursors.Default;
                if (row == st.Hover) return;
                st.Hover = row;
                host.Invalidate();
            };
            host.MouseLeave += (s, e) =>
            {
                var st = TimelineOf(host);
                if (st.Hover < 0) return;
                st.Hover = -1;
                host.Invalidate();
            };
            host.MouseClick += (s, e) =>
            {
                var st = TimelineOf(host);
                if (TimelineButtonAt(host, e.Location) is Tuple<Rectangle, TimelineEntry, string> button)
                {
                    st.Act?.Invoke(button.Item2, button.Item3);
                    return;
                }
                var row = rowAt(e.Y);
                if (st.Open != null && row >= 0 && row < st.Entries.Count) st.Open(st.Entries[row]);
            };
        }

        /// <summary>Shows entries, newest first as given. open runs when an entry is clicked (each opens its own panel).</summary>
        public static void SetTimeline(Control host, IEnumerable<TimelineEntry> entries, Action<TimelineEntry> open = null, string emptyText = null,
            Action<TimelineEntry, string> act = null)
        {
            var st = TimelineOf(host);
            st.Entries = entries?.ToList() ?? new List<TimelineEntry>();
            st.Open = open;
            st.Act = act;
            st.Buttons.Clear();
            st.Hover = -1;
            if (emptyText != null) st.Empty = emptyText;
            FitTimeline(host);
            host.Invalidate();
        }

        /// <summary>A timeline that is not docked or stretched grows with its entries, like an auto-sized label.</summary>
        private static void FitTimeline(Control host)
        {
            var stretched = (host.Anchor & (AnchorStyles.Top | AnchorStyles.Bottom)) == (AnchorStyles.Top | AnchorStyles.Bottom);
            if (host.Dock != DockStyle.None || stretched) return;
            host.Height = TimelineRowHeight(host) * Math.Max(1, TimelineOf(host).Entries.Count) + 1;
        }

        private static void PaintTimeline(Control host, Graphics g)
        {
            var st = TimelineOf(host);
            var rowH = TimelineRowHeight(host);
            var w = host.ClientSize.Width;
            st.Buttons.Clear();
            if (st.Entries.Count == 0)
            {
                TextRenderer.DrawText(g, st.Empty, Body(host), new Rectangle(0, 0, w, rowH), Tokens.Muted,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.WordBreak | TextFormatFlags.NoPadding);
                return;
            }
            Font title = Font(Tokens.BodyStrong, host), small = Font(Tokens.Caption, host);
            int pad = Px(host, Tokens.S2), dot = Px(host, Tokens.TimelineDot), textX = Px(host, 20), gap = Px(host, 10);
            int pillH = Px(host, Tokens.HPill - 2), between = Px(host, 3);
            const TextFormatFlags one = TextFormatFlags.Left | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis | TextFormatFlags.SingleLine;
            for (var i = 0; i < st.Entries.Count; i++)
            {
                var e = st.Entries[i];
                var top = i * rowH;
                if (i == st.Hover)
                    using (var sel = new SolidBrush(Tokens.Selected)) g.FillRectangle(sel, 0, top, w, rowH);
                using (var line = new SolidBrush(Tokens.Line)) g.FillRectangle(line, 0, top, w, 1);
                var y = top + pad;

                // right: the date, and the pill under it
                var whenSize = string.IsNullOrEmpty(e.When) ? Size.Empty : TextRenderer.MeasureText(g, e.When, small, Size.Empty, TextFormatFlags.NoPadding);
                var pillW = string.IsNullOrEmpty(e.Status) ? 0 : PillWidth(e.Status, host);
                var rightW = Math.Max(whenSize.Width, pillW);
                if (whenSize.Width > 0)
                    TextRenderer.DrawText(g, e.When, small, new Point(w - whenSize.Width, y + Px(host, 1)), Tokens.Muted, TextFormatFlags.NoPadding);
                if (pillW > 0)
                    DrawPill(g, new Rectangle(w - pillW, y + whenSize.Height + between, pillW, pillH), e.Status, PillFor(e.Status, e.StatusKind), host);

                // left: the dot, the title, the gray detail line
                Hq(g);
                var dotColor = e.Dot == TimelineDot.Amber ? Tokens.Amber : e.Dot == TimelineDot.Red ? Tokens.Bad.Fore : Tokens.LineStrong;
                using (var b = new SolidBrush(dotColor)) g.FillEllipse(b, 0, y + (title.Height - dot) / 2f, dot, dot);
                var textW = Math.Max(0, w - textX - rightW - gap);
                TextRenderer.DrawText(g, e.Title ?? "", title, new Rectangle(textX, y, textW, title.Height), Tokens.Text, one);
                if (!string.IsNullOrEmpty(e.Detail))
                    TextRenderer.DrawText(g, e.Detail, small, new Rectangle(textX, y + title.Height + Px(host, 2), textW, small.Height), Tokens.Muted, one);

                // the row's buttons, on their own line under the text (outlined like the grid's row actions)
                if (e.Actions == null || e.Actions.Length == 0) continue;
                var font = Font(Tokens.Chip, host);
                int bh = Px(host, Tokens.HSmallButton), bx = textX, by = top + Px(host, Tokens.HTimelineRow) - Px(host, 4);
                foreach (var a in e.Actions)
                {
                    var bw = TextRenderer.MeasureText(g, a, font, Size.Empty, TextFormatFlags.NoPadding).Width + Px(host, 20);
                    var rect = new Rectangle(bx, by, bw, bh);
                    Hq(g);
                    using (var path = Rounded(Half(rect), Px(host, Tokens.RControl)))
                    using (var fill = new SolidBrush(Tokens.Surface))
                    using (var pen = new Pen(Tokens.LineStrong))
                    { g.FillPath(fill, path); g.DrawPath(pen, path); }
                    TextRenderer.DrawText(g, a, font, rect, Tokens.Text,
                        TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
                    st.Buttons.Add(Tuple.Create(rect, e, a));
                    bx = rect.Right + Px(host, Tokens.S2);
                }
            }
        }

        // =====================================================================================
        // Home numbers (Tag "bignums" on a Panel): no boxes, thin dividers, a large number, its label, a change line
        // =====================================================================================
        private static readonly ConditionalWeakTable<Control, List<BigNum>> BigNumRows = new ConditionalWeakTable<Control, List<BigNum>>();

        private static void StyleBigNums(Control host)
        {
            host.BackColor = Color.Transparent;
            DoubleBuffer(host);
            if (host.Dock == DockStyle.None || host.Dock == DockStyle.Top) host.Height = Px(host, Tokens.HBigNums);
            if (!FirstTime(host, "bignums")) return;
            host.Paint += (s, e) => PaintBigNums(host, e.Graphics);
            host.Resize += (s, e) => host.Invalidate();
        }

        public static void SetBigNums(Control host, IEnumerable<BigNum> numbers)
        {
            BigNumRows.Remove(host);
            BigNumRows.Add(host, numbers?.ToList() ?? new List<BigNum>());
            host.Invalidate();
        }

        private static void PaintBigNums(Control host, Graphics g)
        {
            if (!BigNumRows.TryGetValue(host, out var items) || items.Count == 0) return;
            Font value = Font(Tokens.BigNum, host), label = Font(Tokens.BigNumLabel, host), change = Font(Tokens.BigNumChange, host);
            int gap = Px(host, Tokens.BigNumGap), top = Px(host, Tokens.S1), bottom = Px(host, Tokens.S2), two = Px(host, 2);
            var colW = host.ClientSize.Width / (float)items.Count;
            const TextFormatFlags one = TextFormatFlags.Left | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis | TextFormatFlags.SingleLine;
            for (var i = 0; i < items.Count; i++)
            {
                var n = items[i];
                int x0 = (int)Math.Round(i * colW), x1 = (int)Math.Round((i + 1) * colW);
                if (i > 0)
                    using (var line = new SolidBrush(Tokens.Line)) g.FillRectangle(line, x0, top, 1, host.ClientSize.Height - top - bottom);
                var x = i == 0 ? 0 : x0 + gap;
                var width = Math.Max(0, x1 - x - gap);
                var valueH = (int)Math.Round(value.Size * 1.1);   // line height 1.1 (UI Guide .bignums b)
                TextRenderer.DrawText(g, n.Value ?? "", value, new Rectangle(x, top, width, valueH), Tokens.Text, one | TextFormatFlags.VerticalCenter);
                var y = top + valueH + two;
                TextRenderer.DrawText(g, n.Label ?? "", label, new Rectangle(x, y, width, label.Height), Tokens.TextLabel, one);
                if (string.IsNullOrEmpty(n.Change)) continue;
                y += label.Height + two;
                var color = n.Trend == Trend.Up ? Tokens.Good.Fore : n.Trend == Trend.Down ? Tokens.Error : Tokens.Muted;
                TextRenderer.DrawText(g, n.Change, change, new Rectangle(x, y, width, change.Height), color, one);
            }
        }

        // =====================================================================================
        // Side panel (SidePanelBase): Tag "sidepanel" with "panel-header", "panel-body" and "panel-footer";
        // the veil behind it and the slide-in
        // =====================================================================================
        private static void StyleSidePanel(Control c)
        {
            c.BackColor = Tokens.Surface;
            c.ForeColor = Tokens.Text;
            c.Padding = new Padding(Math.Max(1, Px(c, 1)), 0, 0, 0);   // room for the 1 px left edge (its parts are docked)
            DoubleBuffer(c);
            if (!FirstTime(c, "sidepanel")) return;
            c.Paint += (s, e) => { using (var line = new SolidBrush(Tokens.Line)) e.Graphics.FillRectangle(line, 0, 0, Math.Max(1, Px(c, 1)), c.Height); };
        }

        private static void StylePanelPart(Control c, Color back, bool lineAtTop)
        {
            c.BackColor = back;
            c.ForeColor = Tokens.Text;
            DoubleBuffer(c);
            if (!FirstTime(c, "panelpart")) return;
            c.Paint += (s, e) =>
            {
                using (var line = new SolidBrush(Tokens.Line)) e.Graphics.FillRectangle(line, 0, lineAtTop ? 0 : c.Height - 1, c.Width, 1);
            };
            c.Resize += (s, e) => c.Invalidate();
        }

        /// <summary>
        /// The 30 % espresso veil over the list behind a side panel. Child controls cannot be see-through in
        /// Windows Forms, so the veil shows a picture of the host taken as it opens, dimmed, with the panel's
        /// soft shadow on its right edge.
        /// </summary>
        private sealed class Veil : Control
        {
            private Bitmap _shot;
            private int _panelWidth;

            /// <summary>A wider or narrower panel took the place of the first one: the shadow moves to its edge.</summary>
            public int PanelWidth
            {
                get => _panelWidth;
                set { if (_panelWidth == value) return; _panelWidth = value; Invalidate(); }
            }

            public Veil(Control host, int panelWidth)
            {
                _panelWidth = panelWidth;
                SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint
                         | ControlStyles.ResizeRedraw, true);
                var size = host.ClientSize;
                Bounds = new Rectangle(Point.Empty, size);
                Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
                if (size.Width > 0 && size.Height > 0)
                {
                    _shot = new Bitmap(size.Width, size.Height);
                    try { host.DrawToBitmap(_shot, new Rectangle(Point.Empty, size)); }
                    catch (Exception) { _shot.Dispose(); _shot = null; }
                }
                // after a resize the picture no longer fits: show the plain page under the veil instead
                Resize += (s, e) => { if (_shot != null && _shot.Size != ClientSize) { _shot.Dispose(); _shot = null; } };
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                var g = e.Graphics;
                if (_shot != null) g.DrawImageUnscaled(_shot, 0, 0);
                else g.Clear(Tokens.Page);
                using (var veil = new SolidBrush(Tokens.Veil)) g.FillRectangle(veil, ClientRectangle);
                var shadow = Px(this, Tokens.PanelShadow);
                var r = new Rectangle(Width - _panelWidth - shadow, 0, shadow, Height);
                if (r.Width <= 0 || r.Height <= 0) return;
                using (var brush = new LinearGradientBrush(new Rectangle(r.X - 1, 0, r.Width + 2, r.Height),
                           Color.FromArgb(0, Tokens.Espresso), Color.FromArgb(46, Tokens.Espresso), LinearGradientMode.Horizontal))
                    g.FillRectangle(brush, r);   // rgba(26,20,16,.18), UI Guide .sp box-shadow
            }

            protected override void Dispose(bool disposing)
            {
                if (disposing) _shot?.Dispose();
                base.Dispose(disposing);
            }
        }

        /// <summary>Covers host with the veil; a side panel panelWidth wide then opens on top of it.</summary>
        public static Control ShowVeil(Control host, int panelWidth)
        {
            var veil = new Veil(host, panelWidth);
            host.Controls.Add(veil);
            veil.BringToFront();
            return veil;
        }

        /// <summary>Moves the veil's shadow to the edge of a panel of the given width (a 560 px panel switching to a 440 px one).</summary>
        public static void SetVeilPanelWidth(Control veil, int panelWidth)
        {
            if (veil is Veil v) v.PanelWidth = panelWidth;
        }

        /// <summary>Slides a control in from the right to targetLeft (ease-out, Tokens.SlideMs). No animation when Windows effects are off.</summary>
        public static void SlideIn(Control panel, int targetLeft, Action done = null)
        {
            if (!SystemInformation.UIEffectsEnabled) { panel.Left = targetLeft; done?.Invoke(); return; }
            var start = panel.Left;
            var clock = System.Diagnostics.Stopwatch.StartNew();
            var timer = new System.Windows.Forms.Timer { Interval = 10 };
            timer.Tick += (s, e) =>
            {
                if (panel.IsDisposed) { timer.Stop(); timer.Dispose(); return; }
                var t = Math.Min(1.0, clock.ElapsedMilliseconds / (double)Tokens.SlideMs);
                var eased = 1 - Math.Pow(1 - t, 3);
                panel.Left = start + (int)Math.Round((targetLeft - start) * eased);
                panel.Update();
                if (t < 1) return;
                timer.Stop();
                timer.Dispose();
                done?.Invoke();
            };
            timer.Start();
        }

        // =====================================================================================
        // Tabs: flat text tabs with an amber underline
        // =====================================================================================
        private static void StyleTabs(TabControl t)
        {
            t.Font = Font(Tokens.BodyStrong, t);       // tabs are measured in the selected (wider) weight
            t.DrawMode = TabDrawMode.OwnerDrawFixed;   // Windows draws nothing themed; TabStrip paints the rest
            t.SizeMode = TabSizeMode.Normal;
            t.ItemSize = new Size(0, Px(t, Tokens.HTab));
            t.Padding = new Point(Px(t, Tokens.S4), Px(t, Tokens.S1));
            if (!FirstTime(t, "tabs")) return;
            t.DrawItem += (s, e) => { using (var back = new SolidBrush(Tokens.Page)) e.Graphics.FillRectangle(back, e.Bounds); };
            t.SelectedIndexChanged += (s, e) => t.Invalidate();
            TabStrips.Add(t, new TabStrip(t));
        }

        private static readonly ConditionalWeakTable<TabControl, TabStrip> TabStrips = new ConditionalWeakTable<TabControl, TabStrip>();

        /// <summary>
        /// Flat text tabs with an amber underline (UI Guide, Component rules). A TabControl always draws
        /// 3D tab edges and a frame round its pages; this listener removes the frame (TCM_ADJUSTRECT lets
        /// the pages fill the control) and, after Windows paints, repaints the whole strip flat.
        /// </summary>
        private sealed class TabStrip : NativeWindow
        {
            private readonly TabControl _t;

            public TabStrip(TabControl t)
            {
                _t = t;
                if (t.IsHandleCreated) AssignHandle(t.Handle);
                t.HandleCreated += (s, e) => AssignHandle(t.Handle);
                t.HandleDestroyed += (s, e) => ReleaseHandle();
            }

            protected override void WndProc(ref Message m)
            {
                if (m.Msg == TCM_ADJUSTRECT)
                {
                    base.WndProc(ref m);
                    if (m.WParam == IntPtr.Zero)   // window rect -> page rect: drop the 3D frame
                    {
                        var r = (RECT)Marshal.PtrToStructure(m.LParam, typeof(RECT));
                        var edge = Math.Max(4, Px(_t, 4));
                        r.Left -= edge; r.Right += edge; r.Bottom += edge; r.Top -= 1;
                        Marshal.StructureToPtr(r, m.LParam, false);
                    }
                    return;
                }
                base.WndProc(ref m);
                if (m.Msg == WM_PAINT)
                    using (var g = Graphics.FromHwnd(Handle)) PaintStrip(_t, g);
                else if (m.Msg == WM_PRINT && m.WParam != IntPtr.Zero)
                    using (var g = Graphics.FromHdc(m.WParam)) PaintStrip(_t, g);
            }
        }

        private static void PaintStrip(TabControl t, Graphics g)
        {
            if (t.TabCount == 0) return;
            var bottom = t.GetTabRect(0).Bottom + Px(t, 2);
            using (var page = new SolidBrush(Tokens.Page)) g.FillRectangle(page, 0, 0, t.Width, bottom);
            using (var line = new Pen(Tokens.Line)) g.DrawLine(line, 0, bottom - 1, t.Width, bottom - 1);
            var bar = Px(t, Tokens.AccentBar);
            for (var i = 0; i < t.TabCount; i++)
            {
                var r = t.GetTabRect(i);
                var selected = i == t.SelectedIndex;
                TextRenderer.DrawText(g, t.TabPages[i].Text, selected ? Font(Tokens.BodyStrong, t) : Body(t), r, selected ? Tokens.Text : Tokens.Muted,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                if (selected)
                    using (var amber = new SolidBrush(Tokens.Amber))
                        g.FillRectangle(amber, r.X + Px(t, Tokens.S2), bottom - bar, r.Width - Px(t, Tokens.S4), bar);
            }
        }
    
        // =====================================================================================
        // Charts (Lab 2, Phase 13): every ScottPlot chart is styled here, from the File 2 tokens only.
        // Inter; the main series Amber, a comparison series EspressoRaised; a light horizontal grid only; no border.
        // =====================================================================================
        private static bool _chartFontsAdded;

        public static ScottPlot.Color ChartColor(Color c) => new ScottPlot.Color(c.R, c.G, c.B, c.A);

        /// <summary>The main series, a comparison series, and the status colors for the segment doughnut.</summary>
        public static ScottPlot.Color ChartMain => ChartColor(Tokens.Amber);
        public static ScottPlot.Color ChartCompare => ChartColor(Tokens.EspressoRaised);
        public static ScottPlot.Color ChartFor(string status) => ChartColor(PillFor(status).Fore);
        public static ScottPlot.Color ChartGridColor => ChartColor(Tokens.Line);
        public static ScottPlot.Color ChartMuted => ChartColor(Tokens.Muted);

        /// <summary>The Palette's chart colours for the shared drawing (Shared\BiChartKit.cs, Revisions R5); the API uses the same values.</summary>
        public static Aperture.Charts.ChartColors ChartPalette => new Aperture.Charts.ChartColors
        {
            Amber = ChartColor(Tokens.Amber), Espresso = ChartColor(Tokens.EspressoRaised), Sand = ChartColor(Tokens.ChartSand),
            Taupe = ChartColor(Tokens.ChartTaupe), Mist = ChartColor(Tokens.ChartMist), Grey = ChartColor(Tokens.LineStrong),
            Good = ChartColor(Tokens.ChartGood), Bad = ChartColor(Tokens.ErrorLine), Text = ChartColor(Tokens.Text),
            TextLabel = ChartColor(Tokens.TextLabel), Muted = ChartColor(Tokens.Muted), Line = ChartColor(Tokens.Line),
            Surface = ChartColor(Tokens.Surface)
        };

        /// <summary>Tells ScottPlot (SkiaSharp) where Inter is: the app loads it privately, which Skia can't see.</summary>
        private static void AddChartFonts()
        {
            if (_chartFontsAdded) return;
            _chartFontsAdded = true;
            var folder = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, Tokens.FontFolder);
            foreach (var file in Tokens.FontFiles)
            {
                var path = Path.Combine(folder, file);
                if (!File.Exists(path)) continue;
                var bold = file.IndexOf("Bold", StringComparison.OrdinalIgnoreCase) >= 0 || file.IndexOf("SemiBold", StringComparison.OrdinalIgnoreCase) >= 0;
                try { ScottPlot.Fonts.AddFontFile(Tokens.Inter, path, bold, false); } catch (Exception) { /* falls back to the default font */ }
            }
        }

        /// <summary>One look for every chart: call after the series are added; set showYGrid false for the doughnut.</summary>
        public static void StyleChart(ScottPlot.WinForms.FormsPlot fp, bool axes = true)
        {
            AddChartFonts();
            var plot = fp.Plot;
            var muted = ChartMuted;
            plot.ScaleFactor = fp.DeviceDpi / 96f;   // chart text and lines follow the Windows scale, like every other control
            plot.FigureBackground.Color = ChartColor(Tokens.Surface);
            plot.DataBackground.Color = ChartColor(Tokens.Surface);
            plot.Font.Set(Tokens.Inter);
            foreach (var axis in new ScottPlot.IAxis[] { plot.Axes.Bottom, plot.Axes.Left, plot.Axes.Top, plot.Axes.Right })
            {
                axis.FrameLineStyle.Width = 0;   // no chart border
                axis.MajorTickStyle.Length = 0;
                axis.MinorTickStyle.Length = 0;
                axis.TickLabelStyle.ForeColor = muted;
                axis.TickLabelStyle.FontSize = 11;
                axis.TickLabelStyle.FontName = Tokens.Inter;
            }
            plot.Grid.XAxisStyle.MajorLineStyle.Width = 0;   // horizontal grid only
            plot.Grid.YAxisStyle.MajorLineStyle.Width = axes ? 1 : 0;
            plot.Grid.YAxisStyle.MajorLineStyle.Color = ChartGridColor;
            plot.Grid.XAxisStyle.MinorLineStyle.Width = 0;
            plot.Grid.YAxisStyle.MinorLineStyle.Width = 0;
            if (!axes) { plot.Axes.Bottom.IsVisible = false; plot.Axes.Left.IsVisible = false; }
            plot.Legend.FontName = Tokens.Inter;
            plot.Legend.FontSize = 11;
            plot.Legend.FontColor = muted;
            plot.Legend.OutlineStyle.Width = 0;
            plot.Legend.BackgroundColor = ChartColor(Tokens.Surface);
            plot.Legend.ShadowColor = ScottPlot.Colors.Transparent;
            fp.BackColor = Tokens.Surface;
            // the dashboard's charts are read, not explored: no drag-to-pan, wheel zoom or right-click menu (the wheel scrolls the page)
            if (FirstTime(fp, "chartinput"))
            {
                fp.Interaction.Disable();
                fp.UserInputProcessor.Disable();
            }
        }

        // ---------------- the hover card on a graph (Revisions R3) ----------------
        private static readonly ConditionalWeakTable<Form, ChartTip> ChartTips = new ConditionalWeakTable<Form, ChartTip>();

        /// <summary>
        /// Shows the hover card next to the mouse over a graph: the part's label, its exact value with the unit, its context (share
        /// or change) and one line on what it means. UiKit style, not ScottPlot's or WinForms' tooltip. It never takes the mouse.
        /// </summary>
        public static void ShowChartTip(Control over, Point mouse, string label, string value, string context, string meaning)
        {
            var form = over?.FindForm();
            if (form == null) return;
            var tip = ChartTips.GetValue(form, f => new ChartTip());
            if (tip.Parent != form) { form.Controls.Add(tip); }
            tip.Set(label, value, context, meaning);
            // beside the mouse, flipped to the left or above when it would leave the window
            var gap = Px(over, Tokens.ChartTipOffset);
            var at = form.PointToClient(over.PointToScreen(mouse));
            var x = at.X + gap;
            var y = at.Y + gap;
            if (x + tip.Width > form.ClientSize.Width - Px(over, Tokens.S2)) x = at.X - gap - tip.Width;
            if (y + tip.Height > form.ClientSize.Height - Px(over, Tokens.S2)) y = at.Y - gap - tip.Height;
            tip.Location = new Point(Math.Max(0, x), Math.Max(0, y));
            tip.Visible = true;
            tip.BringToFront();
        }

        /// <summary>Hides the hover card (the mouse left the graph or is between parts).</summary>
        public static void HideChartTip(Control over)
        {
            var form = over?.FindForm();
            if (form != null && ChartTips.TryGetValue(form, out var tip)) tip.Visible = false;
        }

        /// <summary>What the hover card shows now (for checks).</summary>
        public static string[] ChartTipText(Control over)
        {
            var form = over?.FindForm();
            return form != null && ChartTips.TryGetValue(form, out var tip) && tip.Visible ? tip.Lines : null;
        }

        private sealed class ChartTip : Control
        {
            private string _label = "", _value = "", _context = "", _meaning = "";
            private Rectangle _rLabel, _rValue, _rContext, _rMeaning;

            public ChartTip()
            {
                SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
                Visible = false;
                TabStop = false;
            }

            public string[] Lines => new[] { _label, _value, _context, _meaning };

            public void Set(string label, string value, string context, string meaning)
            {
                _label = label ?? ""; _value = value ?? ""; _context = context ?? ""; _meaning = meaning ?? "";
                var pad = Px(this, Tokens.S3);
                var max = Px(this, Tokens.WChartTip) - pad * 2;
                const TextFormatFlags wrap = TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix;
                Size Measure(string t, TypeToken f) => t.Length == 0 ? Size.Empty : TextRenderer.MeasureText(t, UiKit.Font(f, this), new Size(max, 0), wrap);
                var sizes = new[] { Measure(_label, Tokens.CaptionStrong), Measure(_value, Tokens.SummaryValue), Measure(_context, Tokens.Caption), Measure(_meaning, Tokens.Caption) };
                var width = Math.Min(max, sizes.Max(z => z.Width));
                var y = pad;
                var rects = new Rectangle[4];
                for (var i = 0; i < 4; i++)
                {
                    rects[i] = new Rectangle(pad, y, width, sizes[i].Height);
                    if (sizes[i].Height > 0) y += sizes[i].Height + (i == 2 ? Px(this, Tokens.S1) : Px(this, 2));
                }
                (_rLabel, _rValue, _rContext, _rMeaning) = (rects[0], rects[1], rects[2], rects[3]);
                Size = new Size(width + pad * 2, y - Px(this, 2) + pad);
                using (var path = Rounded(new Rectangle(0, 0, Width, Height), Px(this, Tokens.S2))) Region = new Region(path);
                Invalidate();
            }

            // the card never takes the mouse: hover and clicks go to the graph under it
            protected override void WndProc(ref Message m)
            {
                const int WM_NCHITTEST = 0x84, HTTRANSPARENT = -1;
                if (m.Msg == WM_NCHITTEST) { m.Result = (IntPtr)HTTRANSPARENT; return; }
                base.WndProc(ref m);
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                var g = e.Graphics;
                Hq(g);
                g.Clear(Tokens.Surface);
                using (var path = Rounded(Half(new Rectangle(0, 0, Width - 1, Height - 1)), Px(this, Tokens.S2)))
                using (var pen = new Pen(Tokens.LineStrong)) g.DrawPath(pen, path);
                const TextFormatFlags wrap = TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix;
                TextRenderer.DrawText(g, _label, UiKit.Font(Tokens.CaptionStrong, this), _rLabel, Tokens.Muted, wrap);
                TextRenderer.DrawText(g, _value, UiKit.Font(Tokens.SummaryValue, this), _rValue, Tokens.Text, wrap);
                TextRenderer.DrawText(g, _context, UiKit.Font(Tokens.Caption, this), _rContext, Tokens.TextLabel, wrap);
                TextRenderer.DrawText(g, _meaning, UiKit.Font(Tokens.Caption, this), _rMeaning, Tokens.Muted, wrap);
            }
        }
}
}
