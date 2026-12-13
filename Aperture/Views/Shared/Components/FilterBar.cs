using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using Aperture_CRM.Themes;

namespace Aperture_CRM.Views.Shared.Components
{
    /// <summary>
    /// One compact toolbar row for a list (replaces the U10 pill rows on Sales and Customers): the search box, then the
    /// filters as plain dropdowns sized to their longest choice. The active filter chips, Clear all and the result count
    /// share one strip under it, shown only while a filter is on.
    /// </summary>
    public static class FilterBar
    {
        /// <summary>
        /// Shows <paramref name="cbo"/>'s items through <paramref name="text"/> (e.g. "All" reads "All payments") and makes
        /// the box as wide as its longest choice. The items themselves don't change, so the screens' filter code and the
        /// harnesses that pick them keep working.
        /// </summary>
        public static void Use(ComboBox cbo, Func<string, string> text = null)
        {
            if (text != null)
            {
                cbo.FormattingEnabled = true;
                cbo.Format += (s, e) => e.Value = text(Convert.ToString(e.ListItem));
            }
            cbo.Visible = true;
            Fit(cbo, text);
        }

        /// <summary>Width of the longest choice plus the arrow and padding.</summary>
        public static void Fit(ComboBox cbo, Func<string, string> text = null)
        {
            var words = cbo.Items.Cast<object>().Select(o => Convert.ToString(o)).Select(w => text?.Invoke(w) ?? w);
            var widest = words.Select(w => TextRenderer.MeasureText(w, cbo.Font).Width).DefaultIfEmpty(UiTheme.Px(cbo, 60)).Max();
            cbo.Width = widest + UiTheme.Px(cbo, 30);
        }

        /// <summary>
        /// Lays <paramref name="parts"/> out left to right after <paramref name="search"/>, centred on it, skipping hidden ones.
        /// Returns the right edge of the last one.
        /// </summary>
        public static int Row(Control search, IEnumerable<Control> parts)
        {
            var gap = UiTheme.Px(search, 8);
            // the search box's painted frame reaches past the text box (its icon and padding): clear it, then the gap
            var x = search.Right + UiTheme.Px(search, 10) + gap;
            var mid = search.Top + search.Height / 2;
            foreach (var c in parts.Where(p => p != null && p.Visible))
            {
                c.Location = new Point(x, mid - c.Height / 2);
                x = c.Right + gap;
            }
            return x - gap;
        }

        /// <summary>
        /// Puts <paramref name="count"/> at the right end of the chips <paramref name="strip"/>, visible only with the strip
        /// (a filter is on). The list's pager still says how many rows there are.
        /// </summary>
        public static void CountInStrip(FlowLayoutPanel strip, Label count)
        {
            var host = strip.Parent;
            if (host == null) return;
            count.Parent?.Controls.Remove(count);
            host.Controls.Add(count);
            count.AutoSize = true;
            void place()
            {
                count.Visible = strip.Visible;
                if (!strip.Visible) return;
                count.Location = new Point(strip.Right - count.Width - UiTheme.Px(strip, 4), strip.Top + (strip.Height - count.Height) / 2);
                count.BringToFront();
            }
            strip.VisibleChanged += (s, e) => place();
            strip.LocationChanged += (s, e) => place();
            strip.SizeChanged += (s, e) => place();
            count.SizeChanged += (s, e) => place();
            place();
        }
    }
}
