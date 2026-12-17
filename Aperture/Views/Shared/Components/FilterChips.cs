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
using static Aperture_CRM.Views.Shared.Components.ChipGroup;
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
    /// <summary>The active filter chips above a list (Toolbox control, Tag "filter-chips"): each chip removes one filter, Clear removes all.</summary>
    public class FilterChips : FlowLayoutPanel
    {
        /// <summary>Nothing runs here: the designer can create it, and UiTheme styles it at run time.</summary>
        public FilterChips() { }

        // =====================================================================================
        // Active filter chips (Tag "filter-chips")
        // =====================================================================================
        internal static void StyleFilterHost(FlowLayoutPanel flp)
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
            // a strip docked to the top keeps 8 px clear above and below the chips, so they touch neither the toolbar
            // nor the list's header row; the list below (docked Fill) reflows when the strip shows or hides
            var docked = flp.Dock == DockStyle.Top;
            if (docked) flp.Padding = new Padding(flp.Padding.Left, Px(flp, Tokens.S2), flp.Padding.Right, Px(flp, Tokens.S2));
            var below = docked ? 0 : Tokens.S1;
            foreach (var f in list)
            {
                var key = f.Key;
                var chip = new Button { Text = f.Value + "  ×", AutoSize = true, Height = h, Margin = Pad(flp, 0, 0, Tokens.S2, below), Tag = "filter-chip" };
                var look = new ButtonLook { Back = Tokens.Graphite, Fore = Tokens.OnGraphite, Border = Tokens.Graphite, HoverBack = Tokens.GraphiteHover, PressedBack = Tokens.GraphitePressed, Radius = Tokens.HFilterChip / 2 };
                chip.FlatStyle = FlatStyle.Flat; chip.FlatAppearance.BorderSize = 0; chip.Font = UiTheme.Font(Tokens.Caption, flp); chip.Cursor = Cursors.Hand;
                Looks.Add(chip, look);
                AttachButtonPainter(chip);
                chip.Click += (s, e) => FindHost(flp)?.OnRemoveFilter(key);
                flp.Controls.Add(chip);
            }
            if (list.Count > 0)
            {
                var clear = new Button { Text = "Clear all", AutoSize = true, Height = h, Margin = Pad(flp, 0, 0, 0, below), Tag = "ghost" };
                clear.Click += (s, e) => FindHost(flp)?.OnClearFilters();
                flp.Controls.Add(clear);
                StyleButton(clear, "ghost");
                clear.Font = UiTheme.Font(Tokens.Caption, flp);
            }
            flp.Visible = list.Count > 0;
            // a row docked to the top is drawn at the designer's height (6 px on the Retention tabs): give it the chips' height
            if (docked && list.Count > 0) flp.Height = h + flp.Padding.Vertical;
            flp.ResumeLayout(true);
        }
    }
}
