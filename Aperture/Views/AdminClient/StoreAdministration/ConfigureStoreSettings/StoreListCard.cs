using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using Aperture_CRM.Services;
using Aperture_CRM.Themes;
using Aperture_CRM.Views.Shared;
using static Aperture_CRM.Themes.UiTheme;
using Aperture_CRM.Models.AdminClient.StoreAdministration;
using Aperture_CRM.Models.Manager.ReportsAndAnalytics;
using Aperture_CRM.Models.Shared.Auth;
using Aperture_CRM.Models.Shared.Common;
using Aperture_CRM.Models.Shared.MessageStaff;
using Aperture_CRM.Models.Shared.ReportsAndAnalytics;
using Aperture_CRM.Models.SuperAdmin.PlatformAdministration;

namespace Aperture_CRM.Views.AdminClient.StoreAdministration.ConfigureStoreSettings
{
    /// <summary>
    /// U6 (redesign spec, Store settings › Lists and rules): one store list as a card, edited in place. Type at the bottom
    /// and press Enter to add. Click a name to rename it (Enter saves, Esc cancels). Drag the handle to reorder (the list's
    /// sort order). The row's menu deactivates it; deactivated values stay on old records and show muted with Reactivate.
    /// A category's Product or Service kind is a tag you click to switch. A custom field opens its panel (label, type,
    /// choices, required); the limit of 10 shows in the header.
    /// </summary>
    public sealed class StoreListCard : Control
    {
        private sealed class Value
        {
            public object Item;
            public string Name;
            public string Kind;
            public bool Active;
            public short Sort;
        }

        private readonly ConfigureStoreSettingsClient _client = new ConfigureStoreSettingsClient();
        private readonly ListEditorMode _mode;
        private readonly string _title, _placeholder;
        private List<Value> _values = new List<Value>();
        private readonly TextBox _add, _rename;
        private readonly Button _addField;
        private readonly ContextMenuStrip _menu = new ContextMenuStrip();
        private Value _renaming, _menuFor, _drag;
        private int _dragTo = -1, _scroll, _hotRow = -1;
        private Point _down;
        private bool _dragging, _busy;
        private string _message;
        private bool _messageIsError;

        public StoreListCard(ListEditorMode mode)
        {
            _mode = mode;
            _title = mode == ListEditorMode.Categories ? "Categories" : mode == ListEditorMode.ComplaintTypes ? "Complaint types"
                : mode == ListEditorMode.RetentionActionTypes ? "Retention actions" : "Custom fields";
            _placeholder = mode == ListEditorMode.Categories ? "Add a category" : mode == ListEditorMode.ComplaintTypes ? "Add a complaint type"
                : "Add a retention action";
            Name = "card" + _title.Replace(" ", "");
            AccessibleName = _title;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint
                     | ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
            TabStop = false;

            if (mode == ListEditorMode.CustomFields)
            {
                _addField = new Button { Name = "btnAddField", Text = "Add field", Tag = "secondary" };
                _addField.Click += (s, e) => MainShellForm.Current?.OpenPanel(new CustomFieldPanel(null));
                Controls.Add(_addField);
            }
            else
            {
                _add = new TextBox { Name = "txtAdd" + _title.Replace(" ", ""), BorderStyle = BorderStyle.FixedSingle };
                SetPlaceholder(_add, _placeholder);
                _add.KeyDown += Add_KeyDown;
                Controls.Add(_add);
            }
            _rename = new TextBox { Name = "txtRename", Visible = false, BorderStyle = BorderStyle.FixedSingle };
            _rename.KeyDown += Rename_KeyDown;
            _rename.LostFocus += (s, e) => EndRename(save: false);
            Controls.Add(_rename);
            _menu.Opening += (s, e) => BuildMenu();
            Disposed += (s, e) => _menu.Dispose();
            AppEvents.Changed += OnChanged;
            Disposed += (s, e) => AppEvents.Changed -= OnChanged;
        }

        private async void OnChanged(string what)
        {
            if (AppEvents.Is(what, AppEvents.StoreLists) && !IsDisposed && !_busy) await LoadAsync();
        }

        // ---------------- data ----------------
        public async Task LoadAsync()
        {
            try
            {
                switch (_mode)
                {
                    case ListEditorMode.Categories:
                        _values = (await _client.PageAsync<Category>(_mode, "", 1, 100, CancellationToken.None)).Items
                            .Select(c => new Value { Item = c, Name = c.Name, Kind = c.Kind, Active = c.IsActive, Sort = c.SortOrder }).ToList();
                        break;
                    case ListEditorMode.ComplaintTypes:
                        _values = (await _client.PageAsync<ComplaintTypeItem>(_mode, "", 1, 100, CancellationToken.None)).Items
                            .Select(c => new Value { Item = c, Name = c.Name, Active = c.IsActive, Sort = c.SortOrder }).ToList();
                        break;
                    case ListEditorMode.RetentionActionTypes:
                        _values = (await _client.PageAsync<RetentionActionType>(_mode, "", 1, 100, CancellationToken.None)).Items
                            .Select(c => new Value { Item = c, Name = c.Name, Active = c.IsActive, Sort = c.SortOrder }).ToList();
                        break;
                    default:
                        _values = (await _client.PageAsync<CustomFieldItem>(_mode, "", 1, 100, CancellationToken.None)).Items
                            .Select(c => new Value { Item = c, Name = c.Label, Kind = c.FieldType + (c.IsRequired ? " · required" : ""), Active = c.IsActive, Sort = c.SortOrder }).ToList();
                        break;
                }
                // in use first, by their sort order; deactivated ones after, muted
                _values = _values.OrderBy(v => v.Active ? 0 : 1).ThenBy(v => v.Sort).ThenBy(v => v.Name, StringComparer.CurrentCultureIgnoreCase).ToList();
                if (_addField != null) _addField.Enabled = _values.Count(v => v.Active) < ConfigureStoreSettingsClient.MaxCustomFields;
                _message = null;
            }
            catch (ApiException ex) { Say(ex.Message, true); }
            ClampScroll();
            Invalidate();
        }

        private void Say(string message, bool error)
        {
            _message = message;
            _messageIsError = error;
            Invalidate();
        }

        private async Task RunAsync(Func<Task> call, string done)
        {
            _busy = true;
            try
            {
                await call();
                AppEvents.Raise(AppEvents.StoreLists);
                await LoadAsync();
                Say(done, false);
            }
            catch (InputException ex) { Say(ex.Message, true); }
            catch (ApiException ex) { Say(ex.Message, true); }
            finally { _busy = false; }
        }

        // ---------------- geometry ----------------
        private int P(float v) => Px(this, v);
        private int HeadH => P(44);
        private int RowH => P(Tokens.HRow - 4);
        private int FootH => P(Tokens.HInput + 16) + (string.IsNullOrEmpty(_message) ? 0 : P(18));
        // whole rows only, so no row shows half-cut against the add box; the space left over sits above the foot's line
        private Rectangle ListArea => new Rectangle(P(8), HeadH, Width - P(16), Math.Max(0, (Height - HeadH - FootH) / RowH * RowH));
        private Rectangle Row(int i) => new Rectangle(ListArea.Left, ListArea.Top + i * RowH - _scroll, ListArea.Width, RowH);
        private Rectangle Grip(Rectangle row) => new Rectangle(row.Left, row.Top, P(22), row.Height);
        private Rectangle MenuBox(Rectangle row) => new Rectangle(row.Right - P(28), row.Top, P(28), row.Height);

        private Rectangle KindTag(Graphics g, Rectangle row, Value v)
        {
            if (_mode != ListEditorMode.Categories || string.IsNullOrEmpty(v.Kind)) return Rectangle.Empty;
            var w = TextRenderer.MeasureText(g, v.Kind, Font(Tokens.Chip, this)).Width + P(14);
            return new Rectangle(MenuBox(row).Left - w - P(4), row.Top + (row.Height - P(Tokens.HPill)) / 2, w, P(Tokens.HPill));
        }

        private Rectangle NameBox(Rectangle row) => new Rectangle(Grip(row).Right + P(2), row.Top, MenuBox(row).Left - Grip(row).Right - P(6), row.Height);

        private int RowAt(Point p)
        {
            if (!ListArea.Contains(p)) return -1;
            var i = (p.Y - ListArea.Top + _scroll) / RowH;
            return i >= 0 && i < _values.Count ? i : -1;
        }

        private void ClampScroll() => _scroll = Math.Max(0, Math.Min(_scroll, Math.Max(0, _values.Count * RowH - ListArea.Height)));

        protected override void OnLayout(LayoutEventArgs e)
        {
            base.OnLayout(e);
            var foot = new Rectangle(P(14), Height - P(Tokens.HInput + 10), Width - P(28), P(Tokens.HInput));
            if (_add != null) _add.SetBounds(foot.Left, foot.Top, foot.Width, foot.Height);
            if (_addField != null) _addField.SetBounds(foot.Left, foot.Top, Math.Min(foot.Width, P(120)), foot.Height);
            ClampScroll();
        }

        // ---------------- painting ----------------
        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Parent?.BackColor ?? Tokens.Page);
            var card = new Rectangle(0, 0, Width - 1, Height - 1);
            using (var path = Rounded(card, P(Tokens.RCard)))
            {
                using (var fill = new SolidBrush(Tokens.Surface)) g.FillPath(fill, path);
                using (var pen = new Pen(Tokens.Line)) g.DrawPath(pen, path);
            }
            // header: the title, and how many are in use ("4 of 10" for custom fields)
            var title = Font(Tokens.CardTitle, this);
            var titleSize = TextRenderer.MeasureText(g, _title, title);
            TextRenderer.DrawText(g, _title, title, new Rectangle(P(16), 0, Width, HeadH), Tokens.Text, TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
            var active = _values.Count(v => v.Active);
            var count = _mode == ListEditorMode.CustomFields ? $"{active} of {ConfigureStoreSettingsClient.MaxCustomFields}" : active.ToString();
            TextRenderer.DrawText(g, count, Font(Tokens.Caption, this), new Rectangle(P(16) + titleSize.Width + P(6), 0, P(80), HeadH), Tokens.Muted,
                TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
            using (var pen = new Pen(Tokens.Hairline)) g.DrawLine(pen, P(1), HeadH - 1, Width - P(2), HeadH - 1);

            var area = ListArea;
            g.SetClip(area);
            if (_values.Count == 0)
                TextRenderer.DrawText(g, "Nothing here yet.", Font(Tokens.Caption, this), area, Tokens.Muted, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            var order = Ordered();
            for (var i = 0; i < order.Count; i++)
            {
                var row = Row(i);
                // whole rows only: TextRenderer ignores the clip, so a half row would print over the add box
                if (row.Top < area.Top || row.Bottom > area.Bottom) continue;
                DrawRow(g, order[i], row, i == _hotRow && !_dragging, order[i] == _drag && _dragging);
            }
            g.ResetClip();
            if (_add != null || _addField != null)
                using (var pen = new Pen(Tokens.Hairline)) g.DrawLine(pen, P(1), Height - FootH, Width - P(2), Height - FootH);
            if (ListArea.Height < _values.Count * RowH)   // a thin scroll thumb: more below
            {
                var h = Math.Max(P(20), area.Height * area.Height / (_values.Count * RowH));
                var y = area.Top + (area.Height - h) * _scroll / Math.Max(1, _values.Count * RowH - area.Height);
                using (var b = new SolidBrush(Tokens.LineStrong)) g.FillRectangle(b, Width - P(6), y, P(3), h);
            }
            if (!string.IsNullOrEmpty(_message))
                TextRenderer.DrawText(g, _message, Font(Tokens.Caption, this), new Rectangle(P(14), Height - FootH, Width - P(28), P(18)),
                    _messageIsError ? Tokens.Error : Tokens.Muted, TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding | TextFormatFlags.VerticalCenter);
        }

        /// <summary>The rows as shown: while a row is dragged, at the slot it would land in.</summary>
        private List<Value> Ordered()
        {
            if (!_dragging || _drag == null || _dragTo < 0) return _values;
            var list = _values.Where(v => v != _drag).ToList();
            list.Insert(Math.Min(_dragTo, list.Count), _drag);
            return list;
        }

        private void DrawRow(Graphics g, Value v, Rectangle row, bool hot, bool lifted)
        {
            if (lifted || hot)
                using (var path = Rounded(Rectangle.Inflate(row, 0, -P(1)), P(Tokens.RControl)))
                using (var b = new SolidBrush(lifted ? Tokens.AmberSoft : Tokens.RowHover)) g.FillPath(b, path);
            var muted = !v.Active;
            // the handle: six dots
            var h = Grip(row);
            using (var dot = new SolidBrush(hot || lifted ? Tokens.Muted : Tokens.LineStrong))
                for (var c = 0; c < 2; c++)
                for (var r = 0; r < 3; r++)
                    g.FillEllipse(dot, h.Left + P(8) + c * P(5), h.Top + h.Height / 2 - P(6) + r * P(5), P(2.5f), P(2.5f));
            var name = NameBox(row);
            var tag = KindTag(g, row, v);
            if (!tag.IsEmpty) name.Width = tag.Left - name.Left - P(6);
            var kind = name;
            if (_mode == ListEditorMode.CustomFields && !string.IsNullOrEmpty(v.Kind))
            {
                // the field's type sits at the right; the name stops before it
                // the name keeps its full width when it can; the type takes what is left (at least a third)
                var kindW = TextRenderer.MeasureText(g, v.Kind, Font(Tokens.Caption, this)).Width + P(2);
                var nameW = TextRenderer.MeasureText(g, v.Name, Font(Tokens.Body, this)).Width;
                var kw = Math.Min(kindW, Math.Max(name.Width / 3, name.Width - nameW - P(8)));
                kind = new Rectangle(name.Right - kw, name.Top, kw, name.Height);
                name.Width -= kw + P(8);
            }
            TextRenderer.DrawText(g, v.Name, Font(Tokens.Body, this), name, muted ? Tokens.Muted : Tokens.Text,
                TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);
            if (_mode == ListEditorMode.CustomFields && !string.IsNullOrEmpty(v.Kind))
                TextRenderer.DrawText(g, v.Kind, Font(Tokens.Caption, this), kind, Tokens.Muted,
                    TextFormatFlags.VerticalCenter | TextFormatFlags.Right | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);
            if (!tag.IsEmpty) DrawPill(g, tag, v.Kind, v.Kind == "Service" ? Tokens.Warn : Tokens.Neutral, this);
            var menu = MenuBox(row);
            if (muted)
            {
                var link = Font(Tokens.Link, this);
                var w = TextRenderer.MeasureText(g, "Reactivate", link).Width;
                TextRenderer.DrawText(g, "Reactivate", link, new Rectangle(menu.Right - w - P(6), row.Top, w + P(4), row.Height), Tokens.AmberText,
                    TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
            }
            else
                using (var dot = new SolidBrush(hot ? Tokens.Text : Tokens.Muted))
                    for (var i = 0; i < 3; i++)
                        g.FillEllipse(dot, menu.Left + P(8) + i * P(5), menu.Top + menu.Height / 2 - P(1), P(3), P(3));
        }

        private Rectangle ReactivateBox(Rectangle row)
        {
            using (var g = CreateGraphics())
            {
                var w = TextRenderer.MeasureText(g, "Reactivate", Font(Tokens.Link, this)).Width;
                return new Rectangle(MenuBox(row).Right - w - P(8), row.Top, w + P(8), row.Height);
            }
        }

        // ---------------- mouse ----------------
        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            var i = RowAt(e.Location);
            if (i < 0 || e.Button != MouseButtons.Left) return;
            var v = _values[i];
            var row = Row(i);
            if (Grip(row).Contains(e.Location)) { _drag = v; _down = e.Location; return; }
            if (!v.Active)
            {
                if (ReactivateBox(row).Contains(e.Location)) _ = RunAsync(() => _client.ToggleAsync(_mode, v.Item), $"{v.Name} is in use again.");
                return;
            }
            if (MenuBox(row).Contains(e.Location)) { _menuFor = v; _menu.Show(this, new Point(row.Right - P(28), row.Bottom)); return; }
            using (var g = CreateGraphics())
            {
                var tag = KindTag(g, row, v);
                if (!tag.IsEmpty && tag.Contains(e.Location))
                {
                    var kind = v.Kind == "Service" ? "Product" : "Service";
                    _ = RunAsync(() => _client.SaveListItemAsync(_mode, v.Item, v.Name, kind), $"{v.Name} is now a {kind.ToLowerInvariant()}.");
                    return;
                }
            }
            if (NameBox(row).Contains(e.Location)) BeginRename(v, row);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (_drag != null && e.Button == MouseButtons.Left)
            {
                if (!_dragging && Math.Abs(e.Y - _down.Y) > SystemInformation.DragSize.Height) _dragging = true;
                if (_dragging)
                {
                    _dragTo = Math.Max(0, Math.Min(_values.Count - 1, (e.Y - ListArea.Top + _scroll) / RowH));
                    Cursor = Cursors.SizeNS;
                    Invalidate();
                    return;
                }
            }
            var hot = RowAt(e.Location);
            if (hot != _hotRow) { _hotRow = hot; Invalidate(); }
            Cursor = hot < 0 ? Cursors.Default : Grip(Row(hot)).Contains(e.Location) ? Cursors.SizeNS
                : NameBox(Row(hot)).Contains(e.Location) && _values[hot].Active ? Cursors.IBeam : Cursors.Hand;
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (_dragging && _drag != null)
            {
                var order = Ordered();
                var moved = _drag;
                _dragging = false;
                _drag = null;
                _dragTo = -1;
                Cursor = Cursors.Default;
                if (!order.SequenceEqual(_values)) _ = SaveOrderAsync(order, moved);
                Invalidate();
                return;
            }
            _drag = null;
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            if (_hotRow >= 0) { _hotRow = -1; Invalidate(); }
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);
            _scroll -= e.Delta / 120 * RowH * 2;
            ClampScroll();
            Invalidate();
        }

        /// <summary>The new order becomes each value's sort order (1, 2, 3…); only the values that moved are saved.</summary>
        private async Task SaveOrderAsync(List<Value> order, Value moved)
        {
            _values = order;
            Invalidate();
            await RunAsync(async () =>
            {
                for (var i = 0; i < order.Count; i++)
                {
                    var sort = (short)(i + 1);
                    if (order[i].Sort == sort) continue;
                    await _client.MoveAsync(_mode, order[i].Item, sort);
                }
            }, $"Moved {moved.Name}.");
        }

        // ---------------- menu ----------------
        private void BuildMenu()
        {
            _menu.Items.Clear();
            var v = _menuFor;
            if (v == null) return;
            if (_mode == ListEditorMode.CustomFields)
                _menu.Items.Add("Edit…", null, (s, e) => MainShellForm.Current?.OpenPanel(new CustomFieldPanel(v.Item as CustomFieldItem)));
            else
                _menu.Items.Add("Rename", null, (s, e) => { var i = _values.IndexOf(v); if (i >= 0) BeginRename(v, Row(i)); });
            _menu.Items.Add("Deactivate", null, (s, e) => _ = RunAsync(() => _client.ToggleAsync(_mode, v.Item), $"{v.Name} deactivated. Old records keep it."));
            ApplyMenu(_menu);
        }

        private static void ApplyMenu(ContextMenuStrip menu)
        {
            try { UiTheme.Apply(menu); } catch (InvalidOperationException) { }
        }

        // ---------------- rename in place ----------------
        private void BeginRename(Value v, Rectangle row)
        {
            if (_mode == ListEditorMode.CustomFields) { MainShellForm.Current?.OpenPanel(new CustomFieldPanel(v.Item as CustomFieldItem)); return; }
            _renaming = v;
            var box = NameBox(row);
            _rename.Font = Font(Tokens.Body, this);
            _rename.Text = v.Name;
            _rename.SetBounds(box.Left - P(3), row.Top + (row.Height - _rename.PreferredHeight) / 2, box.Width - P(70), _rename.PreferredHeight);
            _rename.Visible = true;
            _rename.Focus();
            _rename.SelectAll();
        }

        private void EndRename(bool save)
        {
            if (_renaming == null) return;
            var v = _renaming;
            var name = _rename.Text.Trim();
            _renaming = null;
            _rename.Visible = false;
            if (save && name.Length > 0 && name != v.Name)
                _ = RunAsync(() => _client.SaveListItemAsync(_mode, v.Item, name, v.Kind), $"Renamed to {name}.");
            Invalidate();
        }

        private void Rename_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; EndRename(save: true); }
            else if (e.KeyCode == Keys.Escape) { e.SuppressKeyPress = true; EndRename(save: false); }
        }

        // ---------------- add ----------------
        private void Add_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Escape) { _add.Text = ""; e.SuppressKeyPress = true; return; }
            if (e.KeyCode != Keys.Enter) return;
            e.SuppressKeyPress = true;
            var name = _add.Text.Trim();
            if (name.Length == 0) return;
            if (_values.Any(v => string.Equals(v.Name, name, StringComparison.CurrentCultureIgnoreCase)))
            {
                Say($"{name} is already on the list.", true);
                return;
            }
            _add.Text = "";
            _ = RunAsync(() => _client.SaveListItemAsync(_mode, null, name, "Product"), $"Added {name}.");
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            // Enter in the add box belongs to the card, not the window's default button
            if ((keyData == Keys.Enter || keyData == Keys.Escape) && (_add?.Focused == true || _rename.Focused))
            {
                var box = _rename.Focused ? _rename : _add;
                if (box == _rename) Rename_KeyDown(box, new KeyEventArgs(keyData)); else Add_KeyDown(box, new KeyEventArgs(keyData));
                return true;
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }
    }
}
