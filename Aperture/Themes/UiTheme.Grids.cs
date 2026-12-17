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
    /// <summary>UiTheme, part 4: grid rows, status pills, name avatars, the loading dim, tabular digits and the status pill label.</summary>
    public static partial class UiTheme
    {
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
            g.DefaultCellStyle.Font = Font(Tokens.Figure, g);   // U1: Inter Tab, so amounts and dates line up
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

            // columns arrive with minimum widths in logical px (the designer's, or UiBinding's); scale each one once
            foreach (DataGridViewColumn c in g.Columns) FitColumn(g, c);
            g.ColumnAdded += (s, e) => FitColumn(g, e.Column);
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
                using (var line = new SolidBrush(Tokens.Hairline))
                    gr.FillRectangle(line, e.RowBounds.X, e.RowBounds.Bottom - 1, e.RowBounds.Width, 1);
                if (!g.Rows[e.RowIndex].Selected) return;
                using (var amber = new SolidBrush(Tokens.Amber))   // U1: amber accent on the selected row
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
                if (!LoadingGrids.TryGetValue(g, out _) && EmptyStates.TryGetValue(g, out var state) && g.AccessibleDescription == state[0])
                {
                    PaintEmptyState(g, e.Graphics, state[0], state[1]);
                    return;
                }
                var text = LoadingGrids.TryGetValue(g, out _) ? "Loading…"   // never the empty-state text while a page loads
                    : string.IsNullOrEmpty(g.AccessibleDescription) ? "Nothing to show yet." : g.AccessibleDescription;
                var area = new Rectangle(0, g.ColumnHeadersHeight, g.Width, Math.Max(Px(g, 60), g.Height - g.ColumnHeadersHeight));
                TextRenderer.DrawText(e.Graphics, text, Body(g), area, Tokens.Muted,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.WordBreak);
            };
            g.DataBindingComplete += (s, e) => { FitPillColumns(g); FitShortColumns(g); RestoreWeights(g); g.Invalidate(); };
        }

        /// <summary>A column, once: its fill weight remembered, header in capitals, minimum width scaled, an amount's header over the digits.</summary>
        private static void FitColumn(DataGridView g, DataGridViewColumn c)
        {
            if (!FillWeights.TryGetValue(c, out _)) FillWeights.Add(c, c.FillWeight);
            CapsHeader(c);
            c.MinimumWidth = Math.Max(2, Px(g, c.MinimumWidth));
            if (c.DefaultCellStyle.Alignment == DataGridViewContentAlignment.MiddleRight)
            {
                c.HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleRight;
                c.HeaderCell.Style.Padding = Pad(g, 0, 0, Tokens.S2, 0);
            }
        }

        // Raising a column's minimum width (pill columns, the DPI scale) makes the grid rebalance the other columns' fill
        // weights; after each bind they go back to the weights asked for, so a short Date column never ends up wider than the names.
        private static readonly ConditionalWeakTable<DataGridViewColumn, object> FillWeights = new ConditionalWeakTable<DataGridViewColumn, object>();

        private static void RestoreWeights(DataGridView g)
        {
            foreach (DataGridViewColumn c in g.Columns)
                if (FillWeights.TryGetValue(c, out var w) && Math.Abs(c.FillWeight - (float)w) > 0.5f) c.FillWeight = (float)w;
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

        /// <summary>
        /// A column of short values (a date like "Dec 12", a count) is at least as wide as its longest value, so a two-digit
        /// day never ends in "…" when the grid is narrow (the split view, 150%). Longer text (names, items) still truncates.
        /// </summary>
        private static void FitShortColumns(DataGridView g)
        {
            var font = Body(g);
            foreach (DataGridViewColumn c in g.Columns)
            {
                if (!c.Visible || IsPillColumn(c) || !(c is DataGridViewTextBoxColumn)) continue;
                var values = g.Rows.Cast<DataGridViewRow>().Select(r => Convert.ToString(r.Cells[c.Index].FormattedValue))
                    .Where(t => !string.IsNullOrEmpty(t)).Distinct().ToList();
                if (values.Count == 0 || values.Any(t => t.Length > 8)) continue;
                var need = values.Max(t => TextRenderer.MeasureText(t, font).Width) + Px(g, Tokens.S3 + Tokens.S4);
                if (need > c.MinimumWidth) c.MinimumWidth = need;
            }
        }

        private static void CapsHeader(DataGridViewColumn c)
        {
            c.HeaderText = c.HeaderText ?? "";   // U1: sentence case kept; assigning it stops an unset header from showing the column Name
            if (c.SortMode != DataGridViewColumnSortMode.Programmatic) c.SortMode = DataGridViewColumnSortMode.NotSortable;   // ViewBase's API-sorted columns keep their glyph
        }

        private static bool IsPillColumn(DataGridViewColumn c)
        {
            var name = string.IsNullOrEmpty(c.DataPropertyName) ? c.Name : c.DataPropertyName;
            return PillColumnSuffixes.Any(sfx => name.EndsWith(sfx, StringComparison.OrdinalIgnoreCase));
        }

        /// <summary>
        /// The redesign's rule, in lists: recorded sales, active customers and users, items in stock and open inquiries are the
        /// everyday state and get no pill; Overdue, High, At risk, Low stock, Voided and the rest keep theirs. Recorded shows
        /// nothing at all (spec: "Recorded has no mark").
        /// </summary>
        public static bool IsCalm(string status, string kind = null)
        {
            var word = (status ?? "").Trim().ToLowerInvariant();
            switch (word)
            {
                case "recorded": case "active": case "customer": case "in stock": return true;
                case "open": return true;   // the age column says how old; a complaint past its limit reads Overdue instead
                default: return false;
            }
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
                var kind = PillKindOf(g, e.RowIndex, e.ColumnIndex);
                if (IsCalm(text, kind) && string.Equals(text.Trim(), "Recorded", StringComparison.OrdinalIgnoreCase)) { }
                else if (IsCalm(text, kind))   // U10 "color the exception": the everyday state is plain text, not a pill
                    TextRenderer.DrawText(e.Graphics, text, Font(Tokens.Caption, g),
                        new Rectangle(rect.X + Px(g, 2), e.CellBounds.Y, e.CellBounds.Right - rect.X - Px(g, 4), e.CellBounds.Height), Tokens.Muted,
                        TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);
                else if (g.Columns[e.ColumnIndex].DataPropertyName == "Segment" && string.Equals(text.Trim(), "Lost", StringComparison.OrdinalIgnoreCase))
                    DrawPill(e.Graphics, rect, text, Tokens.Neutral, g);   // status rules: a Lost customer is Neutral; At risk is the warning
                else DrawPill(e.Graphics, rect, text, PillFor(text, kind), g);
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

        internal static string Initials(string name)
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
                case "at risk": case "ready to call": case "expiring soon":
                    return Tokens.Warn;
                case "high": case "out of stock": case "lost": case "overdue": case "disabled": case "suspended": case "expired":
                case "dormant":   // the current segment word (not in section 6); Lab 2 replaces it with At risk / Lost
                    return Tokens.Bad;
                default:          // Contact, Inactive, New, Closed, Low, Medium, Voided, Contacted, Not interested, No response, Service
                    return Tokens.Neutral;
            }
        }

        /// <summary>
        /// Every pill uses the plain pill font. U10 (spec table P): a voided sale's amount is struck and its row muted, so the
        /// "Voided" pill itself stays readable (it was struck through before).
        /// </summary>
        private static Font PillFont(string text, Control at) => Font(Tokens.CaptionStrong, at);

        /// <summary>A pill's width for its word: the text plus 9 px either side (UI Guide .pill).</summary>
        internal static int PillWidth(string text, Control at) =>
            TextRenderer.MeasureText(text ?? "", PillFont(text, at), Size.Empty, TextFormatFlags.NoPadding).Width + Px(at, 18);

        internal static void DrawPill(Graphics g, Rectangle rect, string text, PillToken token, Control at)
        {
            Hq(g);
            using (var path = Rounded(rect, rect.Height / 2))
            using (var fill = new SolidBrush(token.Back)) g.FillPath(fill, path);
            TextRenderer.DrawText(g, text, PillFont(text, at), rect, token.Fore,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);
        }

        /// <summary>Keeps the current rows visible but dimmed while a new page loads.</summary>
        private static readonly ConditionalWeakTable<DataGridView, object> LoadingGrids = new ConditionalWeakTable<DataGridView, object>();
        private static readonly ConditionalWeakTable<DataGridView, string[]> EmptyStates = new ConditionalWeakTable<DataGridView, string[]>();

        /// <summary>
        /// An empty list that means "all done" rather than "nothing here": a compact centred block with a subtle check,
        /// <paramref name="title"/> (12.5 px medium) and a muted <paramref name="sub"/> line. It shows while the grid's
        /// AccessibleDescription equals <paramref name="title"/>, so an error message still shows as plain text.
        /// </summary>
        public static void SetEmptyState(DataGridView g, string title, string sub)
        {
            EmptyStates.Remove(g);
            EmptyStates.Add(g, new[] { title, sub ?? "" });
            g.Invalidate();
        }

        private static void PaintEmptyState(DataGridView g, Graphics gr, string title, string sub)
        {
            Hq(gr);
            var area = new Rectangle(0, g.ColumnHeadersHeight, g.Width, Math.Max(Px(g, 96), g.Height - g.ColumnHeadersHeight));
            var titleFont = UiTheme.Font(Tokens.EmptyTitle, g);
            var subFont = UiTheme.Font(Tokens.Caption, g);
            const TextFormatFlags flags = TextFormatFlags.HorizontalCenter | TextFormatFlags.NoPadding | TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix;
            var maxW = Math.Min(area.Width - Px(g, 32), Px(g, 360));
            var icon = Px(g, 28);
            var gap1 = Px(g, 10);
            var gap2 = Px(g, 4);
            var th = TextRenderer.MeasureText(gr, title, titleFont, new Size(maxW, 0), flags).Height;
            var sh = sub.Length == 0 ? 0 : TextRenderer.MeasureText(gr, sub, subFont, new Size(maxW, 0), flags).Height;
            var total = icon + gap1 + th + (sh > 0 ? gap2 + sh : 0);
            var y = area.Top + (area.Height - total) / 2;
            var cx = area.Left + area.Width / 2;
            // the check: a soft green disc with a thin green tick
            var disc = new RectangleF(cx - icon / 2f, y, icon, icon);
            using (var fill = new SolidBrush(Tokens.Good.Back)) gr.FillEllipse(fill, disc);
            using (var pen = new Pen(Tokens.ChartGood, Math.Max(1.5f, Px(g, 2))) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round })
            {
                var s = icon / 28f;
                gr.DrawLines(pen, new[] { new PointF(disc.X + 9 * s, disc.Y + 14.5f * s), new PointF(disc.X + 12.5f * s, disc.Y + 18 * s), new PointF(disc.X + 19 * s, disc.Y + 10.5f * s) });
            }
            y += icon + gap1;
            TextRenderer.DrawText(gr, title, titleFont, new Rectangle(cx - maxW / 2, y, maxW, th), Tokens.Text, flags);
            if (sh > 0) TextRenderer.DrawText(gr, sub, subFont, new Rectangle(cx - maxW / 2, y + th + gap2, maxW, sh), Tokens.Muted, flags);
        }

        /// <summary>True while the grid waits for a page (for checks).</summary>
        public static bool IsLoading(DataGridView g) => g != null && LoadingGrids.TryGetValue(g, out _);

        public static void SetLoading(DataGridView g, bool loading)
        {
            if (g == null) return;
            LoadingGrids.Remove(g);
            if (loading) LoadingGrids.Add(g, Marker);
            g.DefaultCellStyle.ForeColor = loading ? Tokens.Line : Tokens.Text;
            g.DefaultCellStyle.SelectionForeColor = loading ? Tokens.Line : Tokens.Text;
            g.Invalidate();
        }

        // =====================================================================================
        // Tabular digits: GDI cannot switch on Inter's "tnum", so each digit gets the widest digit's width
        // =====================================================================================
        internal const TextFormatFlags GlyphFlags = TextFormatFlags.NoPadding | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix;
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
    }
}
