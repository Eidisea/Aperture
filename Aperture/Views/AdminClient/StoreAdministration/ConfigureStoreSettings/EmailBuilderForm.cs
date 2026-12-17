using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using Aperture_CRM.Services;
using Aperture_CRM.Themes;
using Aperture_CRM.Views.Shared.Components;
using Aperture_CRM.Models.AdminClient.StoreAdministration;
using Aperture_CRM.Models.Manager.ReportsAndAnalytics;
using Aperture_CRM.Models.Shared.Auth;
using Aperture_CRM.Models.Shared.Common;
using Aperture_CRM.Models.Shared.MessageStaff;
using Aperture_CRM.Models.Shared.ReportsAndAnalytics;
using Aperture_CRM.Models.SuperAdmin.PlatformAdministration;
using Aperture_CRM.Views.Manager.ReportsAndAnalytics.ManageRetentionActions;

namespace Aperture_CRM.Views.AdminClient.StoreAdministration.ConfigureStoreSettings
{
    /// <summary>
    /// U8 (redesign spec, Email builder): the form on the left, the email on the right. Subject and preview text first, then
    /// the blocks (add, drag or Alt+Up/Down to reorder, Delete to remove), then the selected block's fields. The preview
    /// follows typing as a draft with sample details; Preview as shows the API's real email for a customer once saved.
    /// Desktop or Phone width. Clicking a block in the preview selects it on the left. Needs the WebView2 runtime for the
    /// preview; without it the form still edits and saves. Opened from Store settings › Email only when the API has B2.
    /// </summary>
    public sealed class EmailBuilderForm : Form
    {
        private readonly EmailBuilderClient _client = new EmailBuilderClient();
        private readonly EmailTemplate _template;
        private EmailBlockSet _set = new EmailBlockSet();
        private bool _dirty, _loading;

        private readonly Panel _left = new Panel { Name = "pnlBuilderForm", Tag = "card", AutoScroll = true };
        private readonly Panel _right = new Panel { Name = "pnlBuilderPreview", Tag = "card" };
        private readonly Label _lblSubject = new Label { Text = "Subject", Tag = "field-label", AutoSize = true };
        private readonly TextBox _subject = new TextBox { Name = "txtSubject" };
        private readonly Label _lblPreviewText = new Label { Text = "Preview text", Tag = "field-label", AutoSize = true };
        private readonly TextBox _previewText = new TextBox { Name = "txtPreviewText", MaxLength = EmailBuilderClient.MaxPreviewText };
        private readonly Label _previewHelp = new Label { Tag = "hint", AutoSize = false, Text = "The grey line after the subject in an inbox." };
        private readonly Label _lblBlocks = new Label { Text = "Blocks", Tag = "card-title", AutoSize = true };
        private readonly BlockList _blocks = new BlockList { Name = "lstBlocks" };
        private readonly Button _add = new Button { Name = "btnAddBlock", Text = "Add block", Tag = "secondary" };
        private readonly Button _remove = new Button { Name = "btnRemoveBlock", Text = "Remove", Tag = "secondary" };
        private readonly Label _lblBlock = new Label { Name = "lblBlockTitle", Tag = "card-title", AutoSize = true };
        private readonly Label _lblText = new Label { Text = "Text", Tag = "field-label", AutoSize = true };
        private readonly TextBox _text = new TextBox { Name = "txtBlockText", Multiline = true, ScrollBars = ScrollBars.Vertical, AcceptsReturn = true };
        private readonly Label _lblLink = new Label { Text = "Link (https://)", Tag = "field-label", AutoSize = true };
        private readonly TextBox _link = new TextBox { Name = "txtBlockLink" };
        private readonly Button _choose = new Button { Name = "btnChooseImage", Text = "Choose image", Tag = "secondary" };
        private readonly Label _imageNote = new Label { Tag = "hint", AutoSize = false };
        private readonly Label _lblAlt = new Label { Text = "Alt text (what the image shows)", Tag = "field-label", AutoSize = true };
        private readonly TextBox _alt = new TextBox { Name = "txtBlockAlt" };
        private readonly Label _placeholders = new Label { Tag = "hint", AutoSize = false };   // the footer note under the pills
        private readonly Label _lblPlaceholders = new Label { Text = "Placeholders", Tag = "field-label", AutoSize = true };
        private readonly FlowLayoutPanel _pills = new FlowLayoutPanel { Name = "flpPlaceholders", WrapContents = true, Tag = "own", BackColor = Color.Transparent };
        private TextBox _lastField;   // where a placeholder pill inserts: the last of Subject, Preview text, Text or Alt text to have focus
        private readonly Label _message = new Label { Name = "lblBuilderMessage", AutoSize = false };
        private readonly Button _save = new Button { Name = "btnSaveBlocks", Text = "Save template", Tag = "primary" };
        private readonly Button _close = new Button { Name = "btnCloseBuilder", Text = "Close", Tag = "secondary" };

        private readonly FlowLayoutPanel _widths = new FlowLayoutPanel { Name = "flpPreviewWidth", AutoSize = true, WrapContents = false, Tag = "chips" };
        private readonly Label _lblAs = new Label { Text = "Preview as", Tag = "field-label", AutoSize = true };
        private readonly ComboBox _as = new ComboBox { Name = "cboPreviewAs", Tag = "picker" };
        private readonly Label _previewState = new Label { Name = "lblPreviewState", Tag = "hint", AutoSize = false };
        private readonly Panel _webHost = new Panel { Name = "pnlEmailHost", BackColor = Tokens.Mist };
        private Microsoft.Web.WebView2.WinForms.WebView2 _web;
        private bool _webTried, _webReady;
        private readonly Timer _draftTimer = new Timer { Interval = 300 };
        private int? _realFor;   // a customer whose real email is showing; typing goes back to the draft

        public EmailBuilderForm(EmailTemplate template)
        {
            _template = template;
            Text = $"Email template: {template.Name}";
            Name = "EmailBuilderForm";
            StartPosition = FormStartPosition.CenterParent;
            MinimizeBox = false;
            ShowInTaskbar = false;
            KeyPreview = true;
            AutoScaleMode = AutoScaleMode.Dpi;
            Size = new Size(UiTheme.Px(this, 1180), UiTheme.Px(this, 780));          // logical 1180 x 780 at any display scale
            MinimumSize = new Size(UiTheme.Px(this, 980), UiTheme.Px(this, 640));
            BackColor = Tokens.Page;
            Controls.Add(_left);
            Controls.Add(_right);
            // the form column scrolls up and down only (a sideways bar showed under it)
            _left.AutoScroll = false;
            _left.HorizontalScroll.Maximum = 0;
            _left.HorizontalScroll.Visible = false;
            _left.VerticalScroll.Visible = true;
            _left.AutoScroll = true;
            _left.Controls.AddRange(new Control[] { _lblSubject, _subject, _lblPreviewText, _previewText, _previewHelp, _lblBlocks, _add, _remove, _blocks,
                _lblBlock, _lblText, _text, _lblLink, _link, _choose, _imageNote, _lblAlt, _alt, _lblPlaceholders, _pills, _placeholders, _message, _save, _close });
            _right.Controls.AddRange(new Control[] { _widths, _lblAs, _as, _previewState, _webHost });
            _placeholders.Text = "Click one to put it where the cursor is. The footer with the store's name and Unsubscribe is on every email.";
            foreach (var t in new[] { _subject, _previewText, _text, _alt }) t.Enter += (s, e) => _lastField = (TextBox)s;
            _subject.TextChanged += (s, e) => Changed();
            _previewText.TextChanged += (s, e) => Changed();
            _text.TextChanged += (s, e) => { if (Current != null && !_loading) { Current.Text = _text.Text; _blocks.Invalidate(); Changed(); } };
            _link.TextChanged += (s, e) => { if (Current != null && !_loading) { Current.LinkUrl = _link.Text; Changed(); } };
            _alt.TextChanged += (s, e) => { if (Current != null && !_loading) { Current.AltText = _alt.Text; Changed(); } };
            _blocks.SelectedChanged += ShowBlock;
            _blocks.Moved += Changed;
            _add.Click += (s, e) => ShowAddMenu();
            _remove.Click += (s, e) => RemoveBlock();
            _choose.Click += async (s, e) => await ChooseImageAsync();
            _save.Click += async (s, e) => await SaveAsync();
            _close.Click += (s, e) => Close();
            _draftTimer.Tick += async (s, e) => { _draftTimer.Stop(); await ShowDraftAsync(); };
            Resize += (s, e) => LayoutParts();
            Disposed += (s, e) => _draftTimer.Dispose();
        }

        private EmailBlock Current => _blocks.Selected;

        protected override async void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            UiTheme.Apply(this);
            foreach (var t in new[] { _subject, _previewText, _text, _link, _alt }) t.Font = UiTheme.Font(Tokens.Body, this);
            BuildPlaceholderPills();
            ChipGroup.SetChips(_widths, new[] { "Desktop", "Phone" }, "Desktop");
            foreach (var rb in _widths.Controls.OfType<RadioButton>()) rb.CheckedChanged += (s, e2) => { if (((RadioButton)s).Checked) { _realFor = null; QueueDraft(); } };
            SearchPicker.BindPicker(_as, _client.CustomerPicksAsync);
            _as.SelectedIndexChanged += async (s, e2) => await ShowRealAsync();
            LayoutParts();
            _subject.Text = _template.Subject;
            try
            {
                _set = await _client.BlocksAsync(_template.TemplateId) ?? new EmailBlockSet();
                if (_set.Blocks.Count == 0) _set.Blocks.AddRange(StarterBlocks());
            }
            catch (ApiException ex) { Show(ex.Message, true); }
            _loading = true;
            _previewText.Text = _set.PreviewText ?? "";
            _loading = false;
            _blocks.SetBlocks(_set.Blocks);
            _dirty = false;
            QueueDraft();
        }

        /// <summary>A plain-text template's first build: a heading and its body as a Text block, ready to add images to.</summary>
        private IEnumerable<EmailBlock> StarterBlocks()
        {
            yield return new EmailBlock { Type = "Header image" };
            yield return new EmailBlock { Type = "Heading", Text = "Hi {FirstName}, we saved something for you" };
            yield return new EmailBlock { Type = "Text", Text = (_template.Body ?? "").Trim() };
            yield return new EmailBlock { Type = "Button", Text = "Visit {StoreName}", LinkUrl = "https://" };
        }

        // ---------------- layout ----------------
        private void LayoutParts()
        {
            int px(float v) => UiTheme.Px(this, v);
            var pad = px(16);
            var leftW = px(420);
            _left.SetBounds(pad, pad, leftW, ClientSize.Height - pad * 2);
            _right.SetBounds(_left.Right + px(12), pad, ClientSize.Width - _left.Right - px(12) - pad, ClientSize.Height - pad * 2);
            var x = px(16);
            var top = _left.AutoScrollPosition.Y;   // the panel may be scrolled: lay out in content coordinates
            // room for the scroll bar always: measured only once it showed, the fields came out a bar too wide (a sideways
            // scroll bar and frames cut off on the right)
            var w = _left.Width - x * 2 - SystemInformation.VerticalScrollBarWidth - (_left.Width - _left.ClientSize.Width - (_left.VerticalScroll.Visible ? SystemInformation.VerticalScrollBarWidth : 0));
            var y = px(14) + top;
            int field(Label label, Control input, int h)
            {
                y = UiTheme.PlaceField(label, input, x, y, w, h) + px(10);   // label on top, 4 px, then the frame
                return y;
            }
            field(_lblSubject, _subject, px(Tokens.HInput));
            field(_lblPreviewText, _previewText, px(Tokens.HInput));
            _previewHelp.SetBounds(x, y - px(4), w, px(18));   // under the box, not over its border
            y += px(20);
            _lblBlocks.Location = new Point(x, y + px(6));
            _remove.SetBounds(x + w - px(84), y, px(84), px(Tokens.HButton));
            _add.SetBounds(_remove.Left - px(8) - px(100), y, px(100), px(Tokens.HButton));
            y = _add.Bottom + px(8);
            _blocks.SetBounds(x, y, w, px(216));
            y = _blocks.Bottom + px(16);
            _lblBlock.Location = new Point(x, y);
            y = _lblBlock.Bottom + px(8);
            var type = Current?.Type;
            var hasText = type == "Heading" || type == "Text" || type == "Button";
            var hasImage = type == "Header image" || type == "Image";
            _lblText.Text = type == "Button" ? "Label" : "Text";
            foreach (var c in new Control[] { _lblText, _text }) c.Visible = hasText;
            foreach (var c in new Control[] { _lblLink, _link }) c.Visible = type == "Button";
            foreach (var c in new Control[] { _choose, _imageNote, _lblAlt, _alt }) c.Visible = hasImage;
            if (hasText) field(_lblText, _text, type == "Text" ? px(112) : px(Tokens.HInput));
            if (type == "Button") field(_lblLink, _link, px(Tokens.HInput));
            if (hasImage)
            {
                _choose.SetBounds(x, y, px(130), px(Tokens.HButton));
                _imageNote.SetBounds(_choose.Right + px(10), y + px(7), w - _choose.Width - px(10), px(18));
                y = _choose.Bottom + px(10);
                field(_lblAlt, _alt, px(Tokens.HInput));
            }
            _lblPlaceholders.Font = UiTheme.Font(Tokens.FieldLabel, this);
            _lblPlaceholders.ForeColor = Tokens.TextLabel;
            _lblPlaceholders.Location = new Point(x, y);
            _pills.SetBounds(x, _lblPlaceholders.Bottom + px(4), w, Math.Max(px(24), _pills.GetPreferredSize(new Size(w, 0)).Height));
            y = _pills.Bottom + px(4);
            var phH = TextRenderer.MeasureText(_placeholders.Text ?? "", _placeholders.Font, new Size(w, 0), TextFormatFlags.WordBreak).Height;
            _placeholders.SetBounds(x, y, w, phH + px(2));   // the whole note, however many lines it wraps to
            y = _placeholders.Bottom + px(8);
            _message.SetBounds(x, y, w, px(36));
            y = _message.Bottom + px(6);
            _save.SetBounds(x, y, px(130), px(Tokens.HButton));
            _close.SetBounds(_save.Right + px(8), y, px(90), px(Tokens.HButton));

            var rx = px(16);
            _widths.Location = new Point(rx, px(12));
            // the picker gives up width before it runs into the Desktop | Phone chips (narrow window)
            var asW = Math.Max(px(150), Math.Min(px(240), _right.Width - rx * 2 - _widths.Width - px(16) - _lblAs.PreferredWidth - px(8)));
            _as.SetBounds(_right.Width - rx - asW, px(12), asW, px(Tokens.HInput));
            _lblAs.Location = new Point(_as.Left - px(8) - _lblAs.PreferredWidth, px(12) + (px(Tokens.HInput) - _lblAs.PreferredHeight) / 2);
            // below the chips themselves as well (their AutoSize panel runs taller than they do; the line used to hide under it)
            _previewState.SetBounds(rx, Math.Max(_as.Bottom, _widths.Top + _widths.Controls.Cast<Control>().Select(c => c.Bottom).DefaultIfEmpty(0).Max()) + px(8), _right.Width - rx * 2, px(18));
            _previewState.BringToFront();
            _webHost.SetBounds(rx, _previewState.Bottom + px(6), _right.Width - rx * 2, _right.Height - _previewState.Bottom - px(22));
        }

        /// <summary>One 11 px pill per placeholder; a click types it where the cursor was in the last field used.</summary>
        private void BuildPlaceholderPills()
        {
            _pills.Controls.Clear();
            foreach (var name in EmailBuilderClient.Placeholders)
            {
                var token = "{" + name + "}";
                var pill = new Button { Name = "btnPlaceholder" + name, Text = token, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, TabStop = true,
                    Height = UiTheme.Px(this, 22), Margin = new Padding(0, 0, UiTheme.Px(this, 6), UiTheme.Px(this, 6)), Padding = new Padding(UiTheme.Px(this, 4), 0, UiTheme.Px(this, 4), 0) };
                pill.FlatStyle = FlatStyle.Flat;
                pill.FlatAppearance.BorderSize = 0;
                pill.Font = UiTheme.Font(Tokens.Caption, this);
                pill.Cursor = Cursors.Hand;
                UiTheme.Looks.Add(pill, new UiTheme.ButtonLook { Back = Tokens.Tile, Fore = Tokens.TextLabel, Border = Tokens.Line, HoverBack = Tokens.Line, PressedBack = Tokens.LineStrong, Radius = 11 });
                UiTheme.AttachButtonPainter(pill);
                pill.Click += (s, e) => InsertPlaceholder(token);
                _pills.Controls.Add(pill);
            }
        }

        /// <summary>Puts <paramref name="token"/> at the cursor of the last field used (Subject when none was), replacing a selection.</summary>
        public void InsertPlaceholder(string token)
        {
            var box = _lastField != null && _lastField.Visible ? _lastField : _subject;
            var at = box.SelectionStart;
            box.SelectedText = token;
            box.Focus();
            box.SelectionStart = at + token.Length;
            box.SelectionLength = 0;
        }

        // ---------------- blocks ----------------
        private void ShowBlock()
        {
            _loading = true;
            var b = Current;
            _lblBlock.Text = b == null ? "No block selected" : b.Type;
            _text.Text = b?.Text ?? "";
            _link.Text = b?.LinkUrl ?? "";
            _alt.Text = b?.AltText ?? "";
            _imageNote.Text = b?.ImageId == null ? "JPEG or PNG; shrunk to 1200 px wide." : $"Image {b.ImageId} chosen.";
            _loading = false;
            _remove.Enabled = b != null;
            LayoutParts();
            QueueDraft();
        }

        private void ShowAddMenu()
        {
            var menu = new ContextMenuStrip();
            foreach (var type in EmailBuilderClient.BlockTypes)
            {
                var t = type;
                menu.Items.Add(t, null, (s, e) =>
                {
                    var b = new EmailBlock { Type = t, LinkUrl = t == "Button" ? "https://" : null };
                    var at = _blocks.SelectedIndex < 0 ? _set.Blocks.Count : _blocks.SelectedIndex + 1;
                    if (t == "Header image") at = 0;
                    _set.Blocks.Insert(at, b);
                    _blocks.SetBlocks(_set.Blocks, at);
                    Changed();
                    (t == "Header image" || t == "Image" ? (Control)_choose : t == "Divider" ? _blocks : _text).Focus();
                });
            }
            NavShell.StyleMenu(menu, this);
            menu.Closed += (s, e) => BeginInvoke(new Action(menu.Dispose));
            menu.Show(_add, new Point(0, _add.Height + UiTheme.Px(this, 4)));
        }

        private void RemoveBlock()
        {
            var i = _blocks.SelectedIndex;
            if (i < 0) return;
            _set.Blocks.RemoveAt(i);
            _blocks.SetBlocks(_set.Blocks, Math.Min(i, _set.Blocks.Count - 1));
            Changed();
        }

        private async Task ChooseImageAsync()
        {
            if (Current == null) return;
            using (var dialog = new OpenFileDialog { Title = "Choose an image", Filter = "Images (*.jpg;*.jpeg;*.png)|*.jpg;*.jpeg;*.png" })
            {
                if (dialog.ShowDialog(this) != DialogResult.OK) return;
                _choose.Enabled = false;
                Show("Uploading the image…", false);
                try
                {
                    var block = Current;
                    var info = await _client.UploadAsync(dialog.FileName);
                    block.ImageId = info.ImageId;
                    if (string.IsNullOrWhiteSpace(block.AltText)) { block.AltText = ""; _alt.Focus(); }
                    Show($"Image added ({info.Width} × {info.Height}, {info.SizeBytes / 1024:N0} KB). Describe it in Alt text.", false);
                    ShowBlock();
                    Changed();
                }
                catch (InputException ex) { Show(ex.Message, true); }
                catch (ApiException ex) { Show(ex.Message, true); }
                finally { if (!IsDisposed) _choose.Enabled = true; }
            }
        }

        private void Changed()
        {
            if (_loading) return;
            _dirty = true;
            _set.PreviewText = _previewText.Text;
            _realFor = null;
            var problem = EmailBuilderClient.UnknownPlaceholders(new[] { _subject.Text, _previewText.Text }.Concat(_set.Blocks.Select(b => b.Text))).ToList();
            if (problem.Count > 0) Show($"Unknown placeholder {string.Join(", ", problem.Select(p => "{" + p + "}"))}.", true);
            else if (_message.ForeColor == Tokens.Error) Show("", false);
            QueueDraft();
        }

        private void Show(string text, bool error) => UiTheme.ShowMessage(_message, text, isError: error);

        private async Task SaveAsync()
        {
            _save.Enabled = false;
            try
            {
                _set.PreviewText = _previewText.Text;
                if (_subject.Text.Trim() != (_template.Subject ?? "").Trim())
                {
                    _template.Subject = _subject.Text.Trim();
                    await new RetentionEmailClient().SaveTemplateAsync(_template);
                }
                await _client.SaveAsync(_template.TemplateId, _subject.Text, _set);
                _dirty = false;
                Show("Template saved. Emails from it now send with the blocks and images.", false);
                if (SearchPicker.Picked(_as) != null) await ShowRealAsync();
            }
            catch (InputException ex) { Show(ex.Message, true); FocusField(ex.Field); }
            catch (ApiException ex) { Show(ex.Message, true); }
            finally { if (!IsDisposed) _save.Enabled = true; }
        }

        private void FocusField(string field)
        {
            if (field == null) return;
            var parts = field.Split(':');
            if (parts.Length == 2 && int.TryParse(parts[1], out var i)) { _blocks.Select(i); (parts[0] == "alt" ? _alt : parts[0] == "link" ? _link : parts[0] == "image" ? (Control)_choose : _text).Focus(); }
            else if (field == "previewText") _previewText.Focus();
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (_dirty && e.CloseReason == CloseReason.UserClosing)
            {
                var answer = MessageBox.Show(this, "Save the changes to this template?", "Email template", MessageBoxButtons.YesNoCancel, MessageBoxIcon.None);
                if (answer == DialogResult.Cancel) { e.Cancel = true; return; }
                if (answer == DialogResult.Yes) { e.Cancel = true; _ = SaveThenCloseAsync(); return; }
            }
            base.OnFormClosing(e);
        }

        private async Task SaveThenCloseAsync()
        {
            await SaveAsync();
            if (!_dirty) Close();
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (keyData == (Keys.Control | Keys.S)) { _ = SaveAsync(); return true; }
            if (keyData == Keys.Escape) { Close(); return true; }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        // ---------------- preview ----------------
        private bool Phone => ChipGroup.SelectedChip(_widths) == "Phone";

        private void QueueDraft() { _draftTimer.Stop(); _draftTimer.Start(); }

        private async Task ShowDraftAsync()
        {
            if (_realFor != null) return;
            _previewState.Text = _dirty ? "Draft with sample details. Save to see the real email for a customer." : "Draft with sample details. Pick a customer in Preview as for the real email.";
            if (!await EnsureWebAsync()) return;
            var html = await _client.DraftHtmlAsync(_subject.Text, _set, Phone, _blocks.SelectedIndex);
            if (!IsDisposed) _web.NavigateToString(html);
        }

        private async Task ShowRealAsync()
        {
            var pick = SearchPicker.Picked(_as);
            if (pick == null || !(pick.Value is int customerId)) return;
            if (_dirty) { _previewState.Text = "Save the template first; the real email is built from what's saved."; return; }
            _previewState.Text = $"Loading the email for {pick.Text}…";
            try
            {
                var p = await _client.PreviewForAsync(_template.TemplateId, customerId);
                if (IsDisposed || p == null) return;
                _realFor = customerId;
                _previewState.Text = $"The real email for {p.CustomerName}, to {p.To}.";
                if (!await EnsureWebAsync()) return;
                _web.NavigateToString(string.IsNullOrEmpty(p.Html)
                    ? $"<pre style=\"font:14px/1.5 Arial;white-space:pre-wrap;padding:20px\">{System.Net.WebUtility.HtmlEncode(p.Subject + "\n\n" + p.Body)}</pre>"
                    : Phone ? p.Html.Replace("<body", "<body style=\"max-width:375px;margin:0 auto\"") : p.Html);
            }
            catch (ApiException ex) { _previewState.Text = ex.Message; }
        }

        private async Task<bool> EnsureWebAsync()
        {
            if (_webTried) return _webReady;
            _webTried = true;
            try
            {
                var data = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Aperture CRM", "WebView2");
                var env = await Microsoft.Web.WebView2.Core.CoreWebView2Environment.CreateAsync(null, data);
                _web = new Microsoft.Web.WebView2.WinForms.WebView2 { Name = "webEmail", Dock = DockStyle.Fill, DefaultBackgroundColor = Tokens.Mist };
                _webHost.Controls.Add(_web);
                await _web.EnsureCoreWebView2Async(env);
                var core = _web.CoreWebView2;
                core.Settings.AreDevToolsEnabled = false;
                core.Settings.AreDefaultContextMenusEnabled = false;
                core.Settings.IsStatusBarEnabled = false;
                core.NewWindowRequested += (s, e) => e.Handled = true;
                core.NavigationStarting += (s, e) => { if (!e.Uri.StartsWith("data:", StringComparison.OrdinalIgnoreCase) && !e.Uri.StartsWith("about:", StringComparison.OrdinalIgnoreCase)) e.Cancel = true; };   // links in the email stay put
                core.WebMessageReceived += (s, e) => { if (int.TryParse(e.TryGetWebMessageAsString(), out var i)) _blocks.Select(i); };
                _webReady = true;
            }
            catch (Exception ex) when (ex is Microsoft.Web.WebView2.Core.WebView2RuntimeNotFoundException || ex is IOException
                                       || ex is UnauthorizedAccessException || ex is System.Runtime.InteropServices.COMException || ex is InvalidOperationException)
            {
                _web?.Dispose();
                _web = null;
                _previewState.Text = "The preview needs Microsoft Edge WebView2, which isn't installed. You can still edit and save.";
            }
            return _webReady;
        }

        // =====================================================================================
        // The block list: type and a line of its content; drag the grip or Alt+Up/Down to reorder
        // =====================================================================================
        private sealed class BlockList : Control
        {
            private List<EmailBlock> _items = new List<EmailBlock>();
            private int _drag = -1, _dropAt = -1, _hot = -1, _scroll;
            public int SelectedIndex { get; private set; } = -1;
            public EmailBlock Selected => SelectedIndex >= 0 && SelectedIndex < _items.Count ? _items[SelectedIndex] : null;
            public event Action SelectedChanged;
            public event Action Moved;

            public BlockList()
            {
                SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
                AccessibleRole = AccessibleRole.List;
                AccessibleName = "Blocks";
                TabStop = true;
            }

            private int RowH => UiTheme.Px(this, 40);

            public void SetBlocks(List<EmailBlock> items, int select = 0)
            {
                _items = items;
                Select(items.Count == 0 ? -1 : Math.Max(0, Math.Min(select, items.Count - 1)));
            }

            public void Select(int i)
            {
                SelectedIndex = i;
                var top = i * RowH;
                if (top < _scroll) _scroll = top; else if (top + RowH > _scroll + Height) _scroll = top + RowH - Height;
                Invalidate();
                SelectedChanged?.Invoke();
            }

            private static string Line(EmailBlock b)
            {
                switch (b.Type)
                {
                    case "Header image":
                    case "Image": return b.ImageId == null ? "No image yet" : string.IsNullOrWhiteSpace(b.AltText) ? "Needs alt text" : b.AltText;
                    case "Divider": return "A thin line";
                    default: return string.IsNullOrWhiteSpace(b.Text) ? "Empty" : b.Text.Replace("\r", " ").Replace("\n", " ");
                }
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                var g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(Tokens.Surface);
                using (var border = new Pen(Tokens.Line)) g.DrawRectangle(border, 0, 0, Width - 1, Height - 1);
                int px(float v) => UiTheme.Px(this, v);
                for (var i = 0; i < _items.Count; i++)
                {
                    var r = new Rectangle(px(3), i * RowH - _scroll + px(2), Width - px(6), RowH - px(2));
                    if (r.Bottom < 0 || r.Top > Height) continue;
                    if (i == SelectedIndex || i == _hot)
                        using (var path = UiTheme.Rounded(r, px(Tokens.RControl)))
                        using (var b = new SolidBrush(i == SelectedIndex ? Tokens.Selected : Tokens.RowHover)) g.FillPath(b, path);
                    // the grip
                    using (var dot = new SolidBrush(Tokens.Muted))
                        for (var row = 0; row < 3; row++) for (var col = 0; col < 2; col++)
                            g.FillEllipse(dot, r.Left + px(8) + col * px(5), r.Top + r.Height / 2 - px(6) + row * px(5), px(2.5f), px(2.5f));
                    var textLeft = r.Left + px(24);
                    var typeFont = UiTheme.Font(Tokens.BodyStrong, this);
                    var typeW = px(96);
                    TextRenderer.DrawText(g, _items[i].Type, typeFont, new Rectangle(textLeft, r.Top, typeW, r.Height), Tokens.Text, TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.NoPadding);
                    var line = Line(_items[i]);
                    var warn = line == "No image yet" || line == "Needs alt text" || line == "Empty";
                    TextRenderer.DrawText(g, line, UiTheme.Font(Tokens.Caption, this), new Rectangle(textLeft + typeW, r.Top, r.Right - textLeft - typeW - px(8), r.Height),
                        warn ? Tokens.AmberText : Tokens.Muted, TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding | TextFormatFlags.SingleLine);
                }
                if (_drag >= 0 && _dropAt >= 0)
                    using (var p = new Pen(Tokens.Amber, px(2))) { var y = _dropAt * RowH - _scroll + px(1); g.DrawLine(p, px(6), y, Width - px(6), y); }
                if (_items.Count == 0)
                    TextRenderer.DrawText(g, "No blocks yet. Add a heading, text or an image.", UiTheme.Font(Tokens.Caption, this), ClientRectangle, Tokens.Muted, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                if (Focused && SelectedIndex >= 0)
                    using (var p = new Pen(Tokens.Graphite) { DashStyle = DashStyle.Dot }) g.DrawRectangle(p, px(3), SelectedIndex * RowH - _scroll + px(2), Width - px(7), RowH - px(3));
            }

            private int RowAt(int y) { var i = (y + _scroll) / RowH; return i >= 0 && i < _items.Count ? i : -1; }

            protected override void OnMouseDown(MouseEventArgs e)
            {
                base.OnMouseDown(e);
                Focus();
                var i = RowAt(e.Y);
                if (i < 0) return;
                if (i != SelectedIndex) Select(i);
                _drag = i;
                _dropAt = -1;
            }

            protected override void OnMouseMove(MouseEventArgs e)
            {
                base.OnMouseMove(e);
                if (_drag >= 0 && e.Button == MouseButtons.Left)
                {
                    var at = Math.Max(0, Math.Min(_items.Count, (e.Y + _scroll + RowH / 2) / RowH));
                    if (at != _dropAt) { _dropAt = at; Cursor = Cursors.SizeNS; Invalidate(); }
                    return;
                }
                var h = RowAt(e.Y);
                if (h != _hot) { _hot = h; Invalidate(); }
            }

            protected override void OnMouseUp(MouseEventArgs e)
            {
                base.OnMouseUp(e);
                if (_drag >= 0 && _dropAt >= 0 && _dropAt != _drag && _dropAt != _drag + 1) MoveTo(_drag, _dropAt > _drag ? _dropAt - 1 : _dropAt);
                _drag = _dropAt = -1;
                Cursor = Cursors.Default;
                Invalidate();
            }

            protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); _hot = -1; Invalidate(); }

            protected override void OnMouseWheel(MouseEventArgs e)
            {
                base.OnMouseWheel(e);
                _scroll = Math.Max(0, Math.Min(Math.Max(0, _items.Count * RowH - Height), _scroll - e.Delta / 120 * RowH));
                Invalidate();
            }

            private void MoveTo(int from, int to)
            {
                var b = _items[from];
                _items.RemoveAt(from);
                _items.Insert(to, b);
                Select(to);
                Moved?.Invoke();
            }

            protected override bool IsInputKey(Keys keyData) =>
                keyData == Keys.Up || keyData == Keys.Down || keyData == (Keys.Alt | Keys.Up) || keyData == (Keys.Alt | Keys.Down) || base.IsInputKey(keyData);

            protected override void OnKeyDown(KeyEventArgs e)
            {
                base.OnKeyDown(e);
                var i = SelectedIndex;
                if (e.Alt && e.KeyCode == Keys.Up && i > 0) { MoveTo(i, i - 1); e.Handled = true; }
                else if (e.Alt && e.KeyCode == Keys.Down && i >= 0 && i < _items.Count - 1) { MoveTo(i, i + 1); e.Handled = true; }
                else if (e.KeyCode == Keys.Up && i > 0) { Select(i - 1); e.Handled = true; }
                else if (e.KeyCode == Keys.Down && i < _items.Count - 1) { Select(i + 1); e.Handled = true; }
                else if (e.KeyCode == Keys.Delete && i >= 0 && Parent?.Parent is EmailBuilderForm form) { form.RemoveBlock(); e.Handled = true; }
            }

            protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e); Invalidate(); }
            protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); Invalidate(); }
        }
    }
}
