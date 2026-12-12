using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using Aperture_CRM.Themes;

namespace Aperture_CRM.Views.Shared.Components
{
    /// <summary>
    /// U10 (redesign spec, the other lists): a list's filter combos shown as pill groups on a second row of the tools
    /// panel. Each group mirrors its combo: picking a pill sets the combo and runs the screen's own commit (the same code
    /// as choosing in the combo), and a combo changed in code (a removed filter chip, a door from another screen) moves
    /// the pill. The combos stay, hidden, so the screens' filter logic and the harnesses keep working.
    /// </summary>
    public static class FilterPills
    {
        public sealed class Group
        {
            public ComboBox Combo;
            public Control Label;
            public Action Commit;
            public Func<string, string> Text;   // the pill's words for a combo item (null: the item itself)
        }

        /// <summary>
        /// Hides the groups' combos and labels, puts the pills on a row under <paramref name="search"/>, and moves
        /// <paramref name="right"/> (the count) to the right end of row one. Returns the pill row.
        /// </summary>
        public static FlowLayoutPanel Build(Panel tools, Control search, Control right, params Group[] groups)
        {
            var row = new FlowLayoutPanel { Name = "flpFilterPills", WrapContents = true, BackColor = Color.Transparent };
            tools.Controls.Add(row);
            var first = true;
            foreach (var g in groups.Where(x => x.Combo != null && x.Combo.Visible))
            {
                var items = g.Combo.Items.Cast<object>().Select(o => Convert.ToString(o)).ToList();
                var words = items.Select(i => g.Text?.Invoke(i) ?? i).ToList();
                var host = new FlowLayoutPanel { Tag = "chips", Name = "flp" + g.Combo.Name.Replace("cbo", "") + "Pills", AutoSize = true, WrapContents = false };
                if (!first) host.Margin = new Padding(UiTheme.Px(tools, 14), 0, 0, 0);
                first = false;
                row.Controls.Add(host);
                ChipGroup.SetChips(host, words, words[Math.Max(0, g.Combo.SelectedIndex)]);
                var syncing = false;
                var group = g;
                foreach (var rb in host.Controls.OfType<RadioButton>())
                {
                    var index = words.IndexOf(rb.Text);
                    rb.CheckedChanged += (s, e) =>
                    {
                        if (!rb.Checked || syncing || index < 0 || group.Combo.SelectedIndex == index) return;
                        syncing = true;
                        group.Combo.SelectedIndex = index;
                        syncing = false;
                        group.Commit?.Invoke();
                    };
                }
                g.Combo.SelectedIndexChanged += (s, e) =>
                {
                    if (syncing || group.Combo.SelectedIndex < 0 || group.Combo.SelectedIndex >= words.Count) return;
                    syncing = true;
                    ChipGroup.SelectChip(host, words[group.Combo.SelectedIndex]);
                    syncing = false;
                };
                g.Combo.Visible = false;
                if (g.Label != null) g.Label.Visible = false;
            }
            UiTheme.Apply(row);
            void layout()
            {
                int px(float v) => UiTheme.Px(tools, v);
                if (right != null) right.Left = Math.Max(search.Right + px(16), tools.ClientSize.Width - right.Width - px(4));
                // the pills start under the row's first control (the search box), whichever control they sit below
                var left = Math.Min(search.Left, tools.Controls.OfType<TextBox>().Select(c => c.Left).DefaultIfEmpty(search.Left).Min());
                var width = Math.Max(px(200), tools.ClientSize.Width - left);
                var top = search.Bottom + px(8);
                row.SetBounds(left - px(2), top, width, row.GetPreferredSize(new Size(width, 0)).Height);
                var height = row.Bottom + px(6);
                if (tools.Height != height) tools.Height = height;
            }
            tools.Resize += (s, e) => layout();
            layout();
            return row;
        }
    }
}
