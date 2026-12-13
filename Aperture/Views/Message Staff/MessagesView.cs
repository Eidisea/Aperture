using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using Aperture_CRM.Models;
using Aperture_CRM.Services;
using Aperture_CRM.Themes;
using Aperture_CRM.Views.Shared.Base;
using Aperture_CRM.Views.Shared.Components;
using static Aperture_CRM.Themes.UiTheme;

namespace Aperture_CRM.Views.Message_Staff
{
    /// <summary>
    /// U9 (redesign spec, Messages): the branch team conversation and direct messages, list on the left, the open
    /// conversation on the right. Typing @ offers teammates to mention; Enter sends, Shift+Enter starts a new line. New
    /// messages arrive every 15 seconds while the screen is open. Offline, the composer says messages need a connection.
    /// Shown only when the API has messaging (<see cref="MessageStaffClient.Available"/>, backend step B1).
    /// </summary>
    public sealed class MessagesView : ViewBase
    {
        private readonly MessageStaffClient _client = new MessageStaffClient();
        private readonly ConversationList _list = new ConversationList { Name = "lstConversations" };
        private readonly MessageThread _thread = new MessageThread { Name = "pnlThread" };
        private readonly Panel _left = new Panel { Name = "pnlConversations", Tag = "card" };
        private readonly Panel _right = new Panel { Name = "pnlConversation", Tag = "card" };
        private readonly Label _threadTitle = new Label { Name = "lblThreadTitle", AutoSize = true, Tag = "card-title" };
        private readonly Label _composerNote = new Label { Name = "lblComposerNote", AutoSize = false, Tag = "hint" };
        private readonly TextBox _composer = new TextBox { Name = "txtMessage", Multiline = true, AcceptsReturn = true, ScrollBars = ScrollBars.None };
        private readonly Button _send = new Button { Name = "btnSend", Text = "Send", Tag = "primary" };
        private readonly Button _new = new Button { Name = "btnNewMessage", Text = "New message", Tag = "secondary" };
        private readonly ListBox _mentions = new ListBox { Name = "lstMentions", Visible = false, IntegralHeight = false, BorderStyle = BorderStyle.FixedSingle };
        private readonly Timer _poll = new Timer { Interval = MessageStaffClient.PollMs };
        private List<StaffPerson> _staff = new List<StaffPerson>();
        private ConversationView _open;
        private bool _sending;

        public MessagesView()
        {
            lblTitle.Text = "Messages";
            lblSubtitle.Text = "Your branch team and direct messages with other staff.";
            Controls.Add(_left);
            Controls.Add(_right);
            _left.Controls.Add(_new);
            _left.Controls.Add(_list);
            _right.Controls.Add(_threadTitle);
            _right.Controls.Add(_thread);
            _right.Controls.Add(_composer);
            _right.Controls.Add(_send);
            _right.Controls.Add(_composerNote);
            _right.Controls.Add(_mentions);
            _list.Picked += c => _ = OpenAsync(c);
            _send.Click += async (s, e) => await SendAsync();
            _new.Click += (s, e) => ShowNewMenu();
            _composer.KeyDown += Composer_KeyDown;
            _composer.TextChanged += (s, e) => { ShowMentions(); FitComposer(); };
            _mentions.Click += (s, e) => PickMention();
            _poll.Tick += async (s, e) => await PollAsync();
            Resize += (s, e) => LayoutParts();
            Disposed += (s, e) => _poll.Dispose();
            VisibleChanged += (s, e) => { if (Visible && _open != null) _poll.Start(); else _poll.Stop(); };
        }

        protected override string CountNoun => "conversations";

        protected override async Task OnFirstShownAsync()
        {
            UiTheme.Apply(_left);
            UiTheme.Apply(_right);
            _composer.Font = Font(Tokens.Body, this);
            SetPlaceholder(_composer, "Write a message. Type @ to mention someone.");
            LayoutParts();
            await RefreshListAsync();
            try { _staff = await _client.StaffAsync(); } catch (ApiException) { }
        }

        protected override async Task<int> LoadPageAsync(string query, int page, int size, System.Threading.CancellationToken ct)
        {
            await RefreshListAsync();
            return _list.Count;
        }

        private async Task RefreshListAsync()
        {
            try
            {
                var items = await _client.ConversationsAsync();
                if (IsDisposed) return;
                _list.SetItems(items, _open?.ConversationId);
                if (_open == null && items.Count > 0) await OpenAsync(items[0]);
                if (items.Count == 0) { _threadTitle.Text = "No conversations yet"; _thread.SetMessages(new List<StaffMessageView>(), null); }
            }
            catch (ApiException ex) { ShowError(ex.Message); }
        }

        // ---------------- layout ----------------
        private void LayoutParts()
        {
            int px(float v) => Px(this, v);
            var top = pnlTop.Visible ? pnlTop.Bottom : 0;
            var area = new Rectangle(Padding.Left, top + px(4), Math.Max(px(400), ClientSize.Width - Padding.Horizontal), Math.Max(px(300), ClientSize.Height - top - Padding.Bottom - px(8)));
            var leftWidth = px(Tokens.WCustomerPane - 140);
            _left.SetBounds(area.Left, area.Top, leftWidth, area.Height);
            _right.SetBounds(_left.Right + px(Tokens.S3), area.Top, area.Right - _left.Right - px(Tokens.S3), area.Height);
            _new.SetBounds(px(12), px(12), _left.Width - px(24), px(Tokens.HButton));
            _list.SetBounds(px(4), _new.Bottom + px(8), _left.Width - px(8), _left.Height - _new.Bottom - px(12));
            var pad = px(16);
            _threadTitle.Location = new Point(pad, px(14));
            // one line (38 px) that grows with the text up to five lines; Send sits on the last line
            var composerH = ComposerHeight(_send.Left > 0 ? _send.Left - pad - px(8) : _right.Width - pad * 2 - px(98));
            var line = px(ComposerMin);
            _send.SetBounds(_right.Width - pad - px(90), _right.Height - pad - line, px(90), line);
            // the theme draws a multi-line box's frame 4 px outside it, so the box sits 4 px inside the frame we want
            var ring = px(4);
            _composer.SetBounds(pad + ring, _right.Height - pad - composerH + ring, _send.Left - pad - px(8) - ring * 2, composerH - ring * 2);
            _composer.ScrollBars = composerH >= px(ComposerMax) ? ScrollBars.Vertical : ScrollBars.None;
            _composerNote.SetBounds(pad, _composer.Top - ring - px(20), _composer.Width + ring * 2, px(18));
            _thread.SetBounds(px(4), _threadTitle.Bottom + px(10), _right.Width - px(8), _composerNote.Top - _threadTitle.Bottom - px(14));
        }

        private const int ComposerMin = 38, ComposerMax = 120;

        /// <summary>The composer's height for its text: one line is 38 px, more lines add their height, up to 120 px.</summary>
        private int ComposerHeight(int width)
        {
            int px(float v) => Px(this, v);
            var text = string.IsNullOrEmpty(_composer.Text) ? "X" : _composer.Text + (_composer.Text.EndsWith("\n") ? "X" : "");
            var textH = TextRenderer.MeasureText(text, _composer.Font, new Size(Math.Max(px(40), width - px(12)), 0), TextFormatFlags.WordBreak | TextFormatFlags.TextBoxControl).Height;
            var oneLine = TextRenderer.MeasureText("X", _composer.Font, new Size(Math.Max(px(40), width - px(12)), 0), TextFormatFlags.WordBreak | TextFormatFlags.TextBoxControl).Height;
            return Math.Min(px(ComposerMax), px(ComposerMin) + Math.Max(0, textH - oneLine));
        }

        private int _composerH;

        private void FitComposer()
        {
            var h = ComposerHeight(_composer.Width + Px(this, 8));
            if (h == _composerH) return;
            _composerH = h;
            LayoutParts();
        }

        // ---------------- open, poll, read ----------------
        private async Task OpenAsync(ConversationView c)
        {
            _open = c;
            _list.Select(c.ConversationId);
            _threadTitle.Text = c.Kind == "Direct" ? c.Title : $"{c.Title} team";
            _composerNote.Text = _client.IsOnline ? "" : "You're offline. Messages need a connection.";
            try
            {
                var items = await _client.MessagesAsync(c.ConversationId);
                if (IsDisposed || _open != c) return;
                _thread.SetMessages(items, Session.UserId);
                await MarkReadAsync();
                _poll.Start();
            }
            catch (ApiException ex) { ShowError(ex.Message); }
        }

        private async Task PollAsync()
        {
            if (_open == null || !_client.IsOnline) return;
            try
            {
                var newer = await _client.MessagesAsync(_open.ConversationId, after: _thread.LastId);
                if (newer.Count > 0) { _thread.Append(newer); await MarkReadAsync(); }
                var items = await _client.ConversationsAsync();
                if (!IsDisposed) _list.SetItems(items, _open?.ConversationId);
            }
            catch (ApiException) { /* the next poll tries again */ }
        }

        private async Task MarkReadAsync()
        {
            if (_open == null || _thread.LastId == null || _open.Unread == 0 && !_thread.HasUnseen) return;
            try { await _client.MarkReadAsync(_open.ConversationId, _thread.LastId.Value); _open.Unread = 0; _thread.HasUnseen = false; _list.Invalidate(); }
            catch (ApiException) { }
        }

        // ---------------- send ----------------
        private async Task SendAsync()
        {
            if (_open == null || _sending) return;
            _sending = true;
            _send.Enabled = false;
            try
            {
                var sent = await _client.SendAsync(_open.ConversationId, _composer.Text, _staff);
                _composer.Text = "";
                _composerNote.Text = "";
                _thread.Append(new List<StaffMessageView> { sent });
                await MarkReadAsync();
            }
            catch (InputException ex) { _composerNote.Text = ex.Message; }
            catch (ApiException ex) { _composerNote.Text = ex.Message; }
            finally { _sending = false; if (!IsDisposed) _send.Enabled = true; }
        }

        private void Composer_KeyDown(object sender, KeyEventArgs e)
        {
            if (_mentions.Visible && (e.KeyCode == Keys.Down || e.KeyCode == Keys.Up))
            {
                var i = _mentions.SelectedIndex + (e.KeyCode == Keys.Down ? 1 : -1);
                if (i >= 0 && i < _mentions.Items.Count) _mentions.SelectedIndex = i;
                e.SuppressKeyPress = true;
                return;
            }
            if (_mentions.Visible && (e.KeyCode == Keys.Enter || e.KeyCode == Keys.Tab)) { PickMention(); e.SuppressKeyPress = true; return; }
            if (e.KeyCode == Keys.Escape && _mentions.Visible) { _mentions.Visible = false; e.SuppressKeyPress = true; return; }
            if (e.KeyCode == Keys.Enter && !e.Shift) { e.SuppressKeyPress = true; _ = SendAsync(); }
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            // Enter in the composer sends; it never reaches the window's default button
            if (_composer.Focused && (keyData == Keys.Enter || keyData == Keys.Tab && _mentions.Visible))
            {
                Composer_KeyDown(_composer, new KeyEventArgs(keyData));
                return true;
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        // ---------------- @mentions ----------------
        private string MentionWord()
        {
            var text = _composer.Text;
            var caret = _composer.SelectionStart;
            var at = text.LastIndexOf('@', Math.Max(0, caret - 1));
            if (at < 0 || caret - at > 30 || (at > 0 && !char.IsWhiteSpace(text[at - 1]))) return null;
            var word = text.Substring(at + 1, caret - at - 1);
            return word.Contains("\n") ? null : word;
        }

        private void ShowMentions()
        {
            var word = MentionWord();
            var people = word == null ? new List<StaffPerson>() :
                _staff.Where(p => p.FullName.StartsWith(word, StringComparison.CurrentCultureIgnoreCase)
                                  || p.FullName.Split(' ').Any(n => n.StartsWith(word, StringComparison.CurrentCultureIgnoreCase))).Take(6).ToList();
            if (people.Count == 0) { _mentions.Visible = false; return; }
            _mentions.BeginUpdate();
            _mentions.Items.Clear();
            foreach (var p in people) _mentions.Items.Add(p.FullName);
            _mentions.EndUpdate();
            _mentions.SelectedIndex = 0;
            _mentions.Font = Font(Tokens.Body, this);
            var h = _mentions.ItemHeight * people.Count + Px(this, 4);
            _mentions.SetBounds(_composer.Left, _composer.Top - h - Px(this, 8), Px(this, 240), h);
            _mentions.Visible = true;
            _mentions.BringToFront();
        }

        private void PickMention()
        {
            var word = MentionWord();
            if (word == null || _mentions.SelectedItem == null) { _mentions.Visible = false; return; }
            var caret = _composer.SelectionStart;
            var start = caret - word.Length;
            var name = (string)_mentions.SelectedItem;
            _composer.Text = _composer.Text.Substring(0, start) + name + " " + _composer.Text.Substring(caret);
            _composer.SelectionStart = start + name.Length + 1;
            _mentions.Visible = false;
            _composer.Focus();
        }

        // ---------------- new direct message ----------------
        private void ShowNewMenu()
        {
            var menu = new ContextMenuStrip();
            foreach (var p in _staff.OrderBy(p => p.FullName))
            {
                var person = p;
                menu.Items.Add($"{p.FullName} · {p.Role}", null, async (s, e) =>
                {
                    try
                    {
                        var c = await _client.DirectAsync(person.UserId);
                        await RefreshListAsync();
                        await OpenAsync(c);
                        _composer.Focus();
                    }
                    catch (ApiException ex) { ShowError(ex.Message); }
                });
            }
            if (menu.Items.Count == 0) menu.Items.Add(new ToolStripLabel("No one else to message yet."));
            NavShell.StyleMenu(menu, this);
            menu.Closed += (s, e) => BeginInvoke(new Action(menu.Dispose));
            menu.Show(_new, new Point(0, _new.Height + Px(this, 4)));
        }

        /// <summary>Opens a direct conversation with someone (the command bar and a person's name can use it).</summary>
        public async Task OpenDirectAsync(string userId)
        {
            try { var c = await _client.DirectAsync(userId); await RefreshListAsync(); await OpenAsync(c); }
            catch (ApiException ex) { ShowError(ex.Message); }
        }

        // =====================================================================================
        // The conversation list: title, last message, time, and the unread count in amber
        // =====================================================================================
        private sealed class ConversationList : Control
        {
            private List<ConversationView> _items = new List<ConversationView>();
            private int? _selected;
            private int _hot = -1, _scroll;
            public event Action<ConversationView> Picked;

            public ConversationList()
            {
                SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
                AccessibleRole = AccessibleRole.List;
                AccessibleName = "Conversations";
            }

            private int RowH => Px(this, 58);

            public void SetItems(List<ConversationView> items, int? selected)
            {
                _items = items ?? new List<ConversationView>();
                _selected = selected;
                Invalidate();
            }

            public void Select(int id) { _selected = id; Invalidate(); }

            public int Count => _items.Count;

            protected override void OnPaint(PaintEventArgs e)
            {
                var g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(Parent?.BackColor ?? Tokens.Surface);
                for (var i = 0; i < _items.Count; i++)
                {
                    var c = _items[i];
                    var r = new Rectangle(Px(this, 4), i * RowH - _scroll, Width - Px(this, 8), RowH - Px(this, 2));
                    if (r.Bottom < 0 || r.Top > Height) continue;
                    var selected = c.ConversationId == _selected;
                    if (selected || i == _hot)
                        using (var path = Rounded(r, Px(this, Tokens.RControl)))
                        using (var b = new SolidBrush(selected ? Tokens.Selected : Tokens.RowHover)) g.FillPath(b, path);
                    var inner = Rectangle.Inflate(r, -Px(this, 10), -Px(this, 8));
                    // the initials avatar: the person for a direct message, the branch for the team
                    var d = Px(this, 34);
                    var circle = new Rectangle(inner.Left, r.Top + (r.Height - d) / 2, d, d);
                    using (var tile = new SolidBrush(c.Kind == "Direct" ? Tokens.Tile : Tokens.Mist)) g.FillEllipse(tile, circle);
                    TextRenderer.DrawText(g, Initials(c.Title), Font(Tokens.Section, this), circle, Tokens.Muted,
                        TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
                    inner = new Rectangle(circle.Right + Px(this, 10), inner.Top, inner.Right - circle.Right - Px(this, 10), inner.Height);
                    var when = c.LastSentAt == null ? "" : MessageStaffClient.When(c.LastSentAt.Value);
                    var small = Font(Tokens.Caption, this);
                    var whenW = TextRenderer.MeasureText(g, when, small).Width;
                    var title = c.Kind == "Direct" ? c.Title : $"{c.Title} team";
                    TextRenderer.DrawText(g, title, Font(c.Unread > 0 ? Tokens.BodyStrong : Tokens.Body, this),
                        new Rectangle(inner.Left, inner.Top, inner.Width - whenW - Px(this, 6), inner.Height / 2), Tokens.Text,
                        TextFormatFlags.Left | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);
                    TextRenderer.DrawText(g, when, small, new Rectangle(inner.Right - whenW, inner.Top, whenW, inner.Height / 2), Tokens.Muted, TextFormatFlags.Right | TextFormatFlags.NoPadding);
                    var badge = c.Unread > 0 ? c.Unread.ToString("N0") : null;
                    var badgeW = badge == null ? 0 : Math.Max(Px(this, 20), TextRenderer.MeasureText(g, badge, small).Width + Px(this, 10));
                    TextRenderer.DrawText(g, c.LastMessage ?? "No messages yet", small,
                        new Rectangle(inner.Left, inner.Top + inner.Height / 2 + Px(this, 2), inner.Width - badgeW - Px(this, 6), inner.Height / 2), Tokens.Muted,
                        TextFormatFlags.Left | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding | TextFormatFlags.SingleLine);
                    if (badge != null)
                    {
                        var br = new Rectangle(inner.Right - badgeW, inner.Top + inner.Height / 2 + Px(this, 1), badgeW, Px(this, 18));
                        using (var path = Rounded(br, br.Height / 2)) using (var b = new SolidBrush(Tokens.Amber)) g.FillPath(b, path);
                        TextRenderer.DrawText(g, badge, Font(Tokens.CaptionStrong, this), br, Tokens.Espresso, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
                    }
                }
                if (_items.Count == 0)
                    TextRenderer.DrawText(g, "No conversations yet.", Font(Tokens.Caption, this), new Rectangle(0, Px(this, 12), Width, Px(this, 30)), Tokens.Muted, TextFormatFlags.HorizontalCenter);
            }

            private int RowAt(Point p) { var i = (p.Y + _scroll) / RowH; return i >= 0 && i < _items.Count ? i : -1; }

            protected override void OnMouseMove(MouseEventArgs e) { base.OnMouseMove(e); var h = RowAt(e.Location); if (h != _hot) { _hot = h; Cursor = h < 0 ? Cursors.Default : Cursors.Hand; Invalidate(); } }
            protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); _hot = -1; Invalidate(); }
            protected override void OnMouseDown(MouseEventArgs e) { base.OnMouseDown(e); Focus(); var i = RowAt(e.Location); if (i >= 0) Picked?.Invoke(_items[i]); }
            protected override void OnMouseWheel(MouseEventArgs e)
            {
                base.OnMouseWheel(e);
                _scroll = Math.Max(0, Math.Min(Math.Max(0, _items.Count * RowH - Height), _scroll - e.Delta / 120 * RowH));
                Invalidate();
            }

            protected override bool IsInputKey(Keys keyData) => keyData == Keys.Up || keyData == Keys.Down || base.IsInputKey(keyData);

            protected override void OnKeyDown(KeyEventArgs e)
            {
                base.OnKeyDown(e);
                var at = _items.FindIndex(c => c.ConversationId == _selected);
                var next = e.KeyCode == Keys.Down ? at + 1 : e.KeyCode == Keys.Up ? at - 1 : -2;
                if (next >= 0 && next < _items.Count) { Picked?.Invoke(_items[next]); e.Handled = true; }
            }
        }

        // =====================================================================================
        // The open conversation: messages oldest at the top, newest at the bottom
        // =====================================================================================
        private sealed class MessageThread : Control
        {
            private readonly List<StaffMessageView> _messages = new List<StaffMessageView>();
            private string _me;
            private int _scroll;
            public bool HasUnseen { get; set; }

            public MessageThread()
            {
                SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
                AccessibleRole = AccessibleRole.List;
                AccessibleName = "Messages";
            }

            public int? LastId => _messages.Count == 0 ? (int?)null : _messages[_messages.Count - 1].MessageId;

            public void SetMessages(List<StaffMessageView> items, string me)
            {
                _me = me;
                _messages.Clear();
                _messages.AddRange(items ?? new List<StaffMessageView>());
                ScrollToEnd();
            }

            public void Append(IEnumerable<StaffMessageView> items)
            {
                foreach (var m in items) if (_messages.All(x => x.MessageId != m.MessageId)) { _messages.Add(m); HasUnseen = true; }
                ScrollToEnd();
            }

            private int Pad => Px(this, 14);

            private int HeightOf(Graphics g, StaffMessageView m, int width) =>
                Px(this, 22) + TextRenderer.MeasureText(g, m.Body ?? "", Font(Tokens.Body, this), new Size(width, 0), TextFormatFlags.WordBreak).Height
                + (m.Link != null ? Px(this, 26) : 0) + Px(this, 14);

            private int ContentHeight()
            {
                using (var g = CreateGraphics()) return _messages.Sum(m => HeightOf(g, m, Width - Pad * 2));
            }

            private void ScrollToEnd()
            {
                _scroll = Math.Max(0, ContentHeight() - Height);
                Invalidate();
            }

            protected override void OnResize(EventArgs e) { base.OnResize(e); if (Width > 0) ScrollToEnd(); }

            protected override void OnPaint(PaintEventArgs e)
            {
                var g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(Parent?.BackColor ?? Tokens.Surface);
                if (_messages.Count == 0)
                {
                    TextRenderer.DrawText(g, "No messages yet. Say hello to the team.", Font(Tokens.Caption, this), ClientRectangle, Tokens.Muted,
                        TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                    return;
                }
                var y = -_scroll;
                var width = Width - Pad * 2;
                DateTime? day = null;
                foreach (var m in _messages)
                {
                    var h = HeightOf(g, m, width);
                    if (y + h >= 0 && y <= Height)
                    {
                        var local = m.SentAt.Kind == DateTimeKind.Utc ? m.SentAt.ToLocalTime() : m.SentAt;
                        var name = m.SenderUserId == _me ? "You" : m.SenderName;
                        var nameFont = Font(Tokens.BodyStrong, this);
                        var nameW = TextRenderer.MeasureText(g, name, nameFont).Width;
                        TextRenderer.DrawText(g, name, nameFont, new Point(Pad, y), Tokens.Text, TextFormatFlags.NoPadding);
                        TextRenderer.DrawText(g, (day == local.Date || local.Date == DateTime.Today ? "" : MessageStaffClient.When(local) + " · ") + local.ToString("h:mm tt", System.Globalization.CultureInfo.InvariantCulture),
                            Font(Tokens.Caption, this), new Point(Pad + nameW + Px(this, 8), y + Px(this, 2)), Tokens.Muted, TextFormatFlags.NoPadding);
                        var bodyH = TextRenderer.MeasureText(g, m.Body ?? "", Font(Tokens.Body, this), new Size(width, 0), TextFormatFlags.WordBreak).Height;
                        DrawBody(g, m.Body ?? "", new Rectangle(Pad, y + Px(this, 22), width, bodyH));
                        if (m.Link != null)
                        {
                            var label = $"{m.Link.Kind} · {m.Link.Label}";
                            var w = TextRenderer.MeasureText(g, label, Font(Tokens.Caption, this)).Width + Px(this, 16);
                            var chip = new Rectangle(Pad, y + Px(this, 26) + bodyH, Math.Min(width, w), Px(this, 22));
                            using (var path = Rounded(chip, Px(this, Tokens.RTag))) using (var b = new SolidBrush(Tokens.Mist)) g.FillPath(b, path);
                            TextRenderer.DrawText(g, label, Font(Tokens.Caption, this), chip, Tokens.Text, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
                        }
                    }
                    day = (m.SentAt.Kind == DateTimeKind.Utc ? m.SentAt.ToLocalTime() : m.SentAt).Date;
                    y += h;
                }
            }

            /// <summary>The body, with "@Name" mentions of the signed-in user's teammates in bold.</summary>
            private void DrawBody(Graphics g, string body, Rectangle r)
            {
                TextRenderer.DrawText(g, body, Font(Tokens.Body, this), r, Tokens.BodyText, TextFormatFlags.WordBreak | TextFormatFlags.NoPadding);
            }

            protected override void OnMouseWheel(MouseEventArgs e)
            {
                base.OnMouseWheel(e);
                _scroll = Math.Max(0, Math.Min(Math.Max(0, ContentHeight() - Height), _scroll - e.Delta / 120 * Px(this, 60)));
                Invalidate();
            }
        }
    }
}
