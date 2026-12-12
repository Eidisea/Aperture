using System;
using System.Drawing;
using System.Windows.Forms;
using Aperture_CRM.Themes;
using static Aperture_CRM.Themes.UiTheme;

namespace Aperture_CRM.Views.Shared.Components
{
    /// <summary>
    /// U3 and U4 (redesign spec, keyboard): the row actions shared by Home and Follow-ups, each with one letter key, and
    /// the small outlined button that shows the action with its key cap.
    /// </summary>
    public static class RowActions
    {
        /// <summary>R resolve, P mark in progress, C mark contacted, N not interested, S sold, M mark converted, X close,
        /// F follow up, O record outcome or open.</summary>
        public static Keys KeyOf(string action)
        {
            switch (action)
            {
                case "Resolve": return Keys.R;
                case "Mark in progress": return Keys.P;
                case "Mark contacted": return Keys.C;
                case "Not interested": return Keys.N;
                case "Sold": return Keys.S;
                case "Mark converted": return Keys.M;
                case "Close": return Keys.X;
                case "Follow up": return Keys.F;
                case "Record outcome": return Keys.O;
                default: return action != null && action.StartsWith("Open", StringComparison.Ordinal) ? Keys.O : Keys.None;
            }
        }

        /// <summary>The changes that happen in one click, so they wait 5 seconds behind an Undo toast.</summary>
        public static bool IsOneClick(string action) =>
            action == "Mark in progress" || action == "Mark contacted" || action == "Not interested" || action == "Mark converted" || action == "Close";

        /// <summary>An outlined action button in a grid cell; the key cap shows when <paramref name="showKey"/>.</summary>
        public static void Paint(Graphics g, Rectangle cell, string action, bool showKey, Control at)
        {
            if (string.IsNullOrEmpty(action)) return;
            int px(float v) => Px(at, v);
            Font font = Font(Tokens.Chip, at), keyFont = Font(Tokens.CaptionStrong, at);
            var key = KeyOf(action);
            var keyText = showKey && key != Keys.None ? key.ToString() : "";
            var text = TextRenderer.MeasureText(g, action, font, Size.Empty, TextFormatFlags.NoPadding);
            var cap = keyText.Length == 0 ? Size.Empty : new Size(TextRenderer.MeasureText(g, keyText, keyFont, Size.Empty, TextFormatFlags.NoPadding).Width + px(8), px(16));
            var h = px(Tokens.HSmallButton);
            var w = Math.Min(cell.Width - px(Tokens.S3), text.Width + px(20) + (cap.Width > 0 ? cap.Width + px(6) : 0));
            var rect = new Rectangle(cell.X + px(Tokens.S2), cell.Y + (cell.Height - h) / 2, w, h);
            Hq(g);
            using (var path = Rounded(Half(rect), px(Tokens.RControl)))
            using (var fill = new SolidBrush(Tokens.Surface))
            using (var pen = new Pen(Tokens.ControlEdge))
            { g.FillPath(fill, path); g.DrawPath(pen, path); }
            TextRenderer.DrawText(g, action, font, new Rectangle(rect.X + px(10), rect.Y, Math.Max(0, rect.Width - px(10) - (cap.Width > 0 ? cap.Width + px(12) : px(8))), rect.Height),
                Tokens.Text, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);
            if (cap.Width == 0) return;
            var capRect = new Rectangle(rect.Right - px(6) - cap.Width, rect.Y + (rect.Height - cap.Height) / 2, cap.Width, cap.Height);
            using (var path = Rounded(Half(capRect), px(4)))
            using (var fill = new SolidBrush(Tokens.Mist)) g.FillPath(fill, path);
            TextRenderer.DrawText(g, keyText, keyFont, capRect, Tokens.TextLabel, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
        }
    }
}
