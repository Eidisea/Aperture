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
using static Aperture_CRM.Views.Shared.Components.FilterChips;
using static Aperture_CRM.Views.Shared.Components.NavShell;
using static Aperture_CRM.Views.Shared.Components.Pager;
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
    /// The searchable picker (Toolbox control) for a customer or an item: typing filters, items show two lines and a pill,
    /// and an optional last row adds a new one. Give it Tag "picker" and connect it with BindPicker at run time.
    /// </summary>
    public class SearchPicker : ComboBox
    {
        /// <summary>Nothing runs here: the designer can create it, and UiTheme styles it at run time.</summary>
        public SearchPicker() { }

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

        internal static void StylePicker(ComboBox cb)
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
                TextRenderer.DrawText(g, "+  " + p.Text, UiTheme.Font(Tokens.BodyStrong, cb), upper, Tokens.Text, TextFormatFlags.Left | TextFormatFlags.EndEllipsis);
                var lower = new Rectangle(upper.X, b.Y + b.Height / 2, upper.Width, b.Height / 2 - 2);
                TextRenderer.DrawText(g, p.Detail ?? "", UiTheme.Font(Tokens.Caption, cb), lower, Tokens.Muted, TextFormatFlags.Left | TextFormatFlags.EndEllipsis);
                return;
            }
            var pillWidth = 0;
            if (!string.IsNullOrEmpty(p.Pill))
            {
                var sz = TextRenderer.MeasureText(p.Pill, UiTheme.Font(Tokens.CaptionStrong, cb));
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
                TextRenderer.DrawText(g, Initials(p.Text), UiTheme.Font(Tokens.Section, cb), circle, Tokens.TextLabel,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
                left += d + s2;
            }
            var textRect = new Rectangle(left, b.Y + top, Math.Max(0, b.Right - pillWidth - s2 - left), b.Height / 2);
            TextRenderer.DrawText(g, p.Text, UiTheme.Font(Tokens.BodyStrong, cb), textRect, Tokens.Text, TextFormatFlags.Left | TextFormatFlags.EndEllipsis);
            if (!string.IsNullOrEmpty(p.Detail))
            {
                var detailRect = new Rectangle(textRect.X, b.Y + b.Height / 2, textRect.Width, b.Height / 2 - 2);
                TextRenderer.DrawText(g, p.Detail, UiTheme.Font(Tokens.Caption, cb), detailRect, Tokens.Muted, TextFormatFlags.Left | TextFormatFlags.EndEllipsis);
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
    }
}
