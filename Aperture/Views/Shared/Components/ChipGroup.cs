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
using Aperture_CRM.Themes;
using static Aperture_CRM.Views.Shared.Components.BigNumbers;
using static Aperture_CRM.Themes.ChartTheme;
using static Aperture_CRM.Views.Shared.Components.FilterChips;
using static Aperture_CRM.Views.Shared.Components.NavShell;
using static Aperture_CRM.Views.Shared.Components.Pager;
using static Aperture_CRM.Views.Shared.Components.SearchPicker;
using static Aperture_CRM.Views.Shared.Components.SidePanelLook;
using static Aperture_CRM.Views.Shared.Components.StarRating;
using static Aperture_CRM.Views.Shared.Components.TabStrip;
using static Aperture_CRM.Views.Shared.Components.TimelineView;
using static Aperture_CRM.Themes.UiTheme;
using Aperture_CRM.Models.AdminClient.StoreAdministration;
using Aperture_CRM.Models.Manager.ReportsAndAnalytics;
using Aperture_CRM.Models.Shared.Auth;
using Aperture_CRM.Models.Shared.Common;
using Aperture_CRM.Models.Shared.MessageStaff;
using Aperture_CRM.Models.Shared.ReportsAndAnalytics;
using Aperture_CRM.Models.SuperAdmin.PlatformAdministration;

namespace Aperture_CRM.Views.Shared.Components
{
    /// <summary>
    /// Quick-select chips (Tag "chips") or a segmented control (Tag "segmented") (Toolbox control): one choice,
    /// drawn as rounded chips. The designer may hold its RadioButtons; SetChips fills it at run time.
    /// </summary>
    public class ChipGroup : FlowLayoutPanel
    {
        /// <summary>Nothing runs here: the designer can create it, and UiTheme styles it at run time.</summary>
        public ChipGroup() { }

        // =====================================================================================
        // Quick-select chips (Tag "chips") and segmented controls (Tag "segmented")
        // =====================================================================================
        internal static void StyleChipHost(FlowLayoutPanel flp)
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
                rb.Font = UiTheme.Font(rb.Checked ? Tokens.ChipStrong : Tokens.Chip, rb);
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

        // The segmented track: 26 px buttons inside a 32 px track with 3 px padding on every side, so the selected pill
        // never runs past the track (the designers' 30 px buttons with default margins did, in a 36-38 px track).
        private const int SegTrack = 32, SegButton = 26, SegPad = 3, SegRadius = 6;

        internal static void StyleSegmented(FlowLayoutPanel flp)
        {
            flp.BackColor = Tokens.Tile;
            flp.Padding = Pad(flp, SegPad, SegPad, SegPad, SegPad);
            flp.WrapContents = false;
            if (FirstTime(flp, "segsize")) FitSegmented(flp);
            if (FirstTime(flp, "segpaint"))
                flp.Paint += (s, e) => PaintRoundedFrame(flp, e.Graphics, Px(flp, SegRadius), Tokens.Tile);
            foreach (var rb in flp.Controls.OfType<RadioButton>())
            {
                rb.Appearance = Appearance.Button;
                rb.FlatStyle = FlatStyle.Flat;
                rb.FlatAppearance.BorderSize = 0;
                rb.TextAlign = ContentAlignment.MiddleCenter;
                rb.Cursor = Cursors.Hand;
                if (!Looks.TryGetValue(rb, out var look))
                {
                    look = new ButtonLook { Radius = SegRadius - SegPad / 2 };   // 4 px: concentric with the 6 px track
                    Looks.Add(rb, look);
                }
                var current = look;
                void refresh()
                {
                    rb.Font = rb.Checked ? UiTheme.Font(Tokens.BodyStrong, rb) : Body(rb);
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

        private static void FitSegmented(FlowLayoutPanel flp)
        {
            var buttons = flp.Controls.OfType<RadioButton>().ToList();
            if (buttons.Count == 0) return;
            var h = Px(flp, SegButton);
            foreach (var rb in buttons) { rb.AutoSize = false; rb.Margin = Padding.Empty; rb.Height = h; }
            var pad = Px(flp, SegPad);
            var track = Px(flp, SegTrack);
            var oldH = flp.Height;
            var oldRight = flp.Right;
            flp.AutoSize = false;
            flp.Size = new Size(buttons.Sum(b => b.Width) + pad * 2, track);
            // a track anchored right keeps its right edge (the Follow-ups one sits at the end of the filter row)
            if (flp.Dock == DockStyle.None && (flp.Anchor & AnchorStyles.Right) != 0 && (flp.Anchor & AnchorStyles.Left) == 0) flp.Left = oldRight - flp.Width;
            if (flp.Dock == DockStyle.None && (flp.Anchor & AnchorStyles.Bottom) == 0)
                flp.Top += (oldH - track) / 2;   // stays centred on the row the designer placed it in
        }
    }
}
