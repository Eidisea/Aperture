using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using Aperture_CRM.Services;
using Aperture_CRM.Themes;
using Aperture_CRM.Models.AdminClient.StoreAdministration;
using Aperture_CRM.Models.Manager.ReportsAndAnalytics;
using Aperture_CRM.Models.Shared.Auth;
using Aperture_CRM.Models.Shared.Common;
using Aperture_CRM.Models.Shared.CustomerManagement;
using Aperture_CRM.Models.Shared.FollowUps;
using Aperture_CRM.Models.Shared.Home;
using Aperture_CRM.Models.Shared.MessageStaff;
using Aperture_CRM.Models.Shared.ReportsAndAnalytics;
using Aperture_CRM.Models.Shared.Sync;
using Aperture_CRM.Models.SuperAdmin.PlatformAdministration;
using Aperture_CRM.Views.Shared.CustomerManagement.LogCustomerInteraction;
using Aperture_CRM.Views.Shared.CustomerManagement.ManageCustomers;
using Aperture_CRM.Views.Shared.CustomerManagement.ManageItemAvailability;
using Aperture_CRM.Views.Shared.CustomerManagement.RecordCustomerTransaction;

namespace Aperture_CRM.Views.Shared
{
    /// <summary>
    /// U2 (redesign spec, "The command bar"): Ctrl K or the top bar's search field opens it. A graphite, borderless window
    /// owned by the shell, 640 px wide, in the top third. It searches 250 ms after typing stops: customers, sales and items
    /// (five each, through the calls the screens already use), plus actions and screens. Enter opens the selected row,
    /// arrows move, Tab jumps to the next group, Esc or clicking away closes it. Offline, customers come from this
    /// computer's copy and the footer says so.
    /// </summary>
    public sealed class CommandBarForm : Form
    {
        private sealed class Row
        {
            public string Group;          // a header row when Action is null
            public string Text, Detail, Right, Key;
            public Action Action;
            public bool IsHeader => Action == null;
        }

        private readonly MainShellForm _shell;
        private readonly bool _offline;
        private readonly TextBox _query = new TextBox();
        private readonly ListBox _list = new ListBox();
        private readonly Label _footer = new Label();
        private readonly System.Windows.Forms.Timer _debounce = new System.Windows.Forms.Timer { Interval = Tokens.SearchDebounceMs };
        private readonly RecordCustomerTransactionClient _sales = new RecordCustomerTransactionClient();
        private readonly ManageItemAvailabilityClient _items = new ManageItemAvailabilityClient();
        private CancellationTokenSource _cts;
        private int _search;

        private static readonly Color Back = Tokens.Graphite, Raised = Tokens.GraphiteHover, Fore = Tokens.OnGraphite, Dim = Tokens.OnGraphiteMuted;

        public CommandBarForm(MainShellForm shell, bool offline)
        {
            _shell = shell;
            _offline = offline;
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            KeyPreview = true;
            BackColor = Back;
            AutoScaleMode = AutoScaleMode.None;   // sized from the shell's DPI below
            Text = "Search";

            int px(float v) => UiTheme.Px(shell, v);
            var width = px(Tokens.WCommandBar);
            var rowH = px(40);
            Padding = new Padding(px(16), px(14), px(16), px(10));

            _query.BorderStyle = BorderStyle.None;
            _query.BackColor = Back;
            _query.ForeColor = Fore;
            _query.Font = UiTheme.Font(Tokens.CardTitle, shell);
            _query.Dock = DockStyle.Top;
            _query.AccessibleName = "Search customers, OR numbers, items, actions and screens";
            _query.TextChanged += (s, e) => { _debounce.Stop(); _debounce.Start(); };
            _query.KeyDown += Query_KeyDown;

            var gap = new Panel { Dock = DockStyle.Top, Height = px(12), BackColor = Back };
            var line = new Panel { Dock = DockStyle.Top, Height = Math.Max(1, px(1)), BackColor = Raised };

            _list.BorderStyle = BorderStyle.None;
            _list.BackColor = Back;
            _list.ForeColor = Fore;
            _list.DrawMode = DrawMode.OwnerDrawVariable;
            _list.IntegralHeight = false;
            _list.Dock = DockStyle.Fill;
            _list.TabStop = false;
            _list.MeasureItem += (s, e) => e.ItemHeight = ((Row)_list.Items[e.Index]).IsHeader ? px(30) : rowH;
            _list.DrawItem += DrawRow;
            _list.MouseClick += (s, e) => { var i = _list.IndexFromPoint(e.Location); if (i >= 0) Activate(i); };
            _list.MouseMove += (s, e) => { var i = _list.IndexFromPoint(e.Location); if (i >= 0 && !((Row)_list.Items[i]).IsHeader && i != _list.SelectedIndex) _list.SelectedIndex = i; };

            _footer.Dock = DockStyle.Bottom;
            _footer.Height = px(28);
            _footer.ForeColor = Dim;
            _footer.BackColor = Back;
            _footer.Font = UiTheme.Font(Tokens.Caption, shell);
            _footer.TextAlign = ContentAlignment.BottomLeft;
            _footer.Text = (_offline ? "Offline: customers from this computer only.    " : "") + "↑ ↓ move    Enter open    Tab next group    Esc close";

            // the list is a scrollbar's width wider than its frame, so the white system scrollbar stays out of sight
            // (the wheel and the arrow keys still scroll it)
            var frame = new Panel { Dock = DockStyle.Fill, BackColor = Back };
            _list.Dock = DockStyle.None;
            frame.Controls.Add(_list);
            frame.Resize += (s, e) => _list.SetBounds(0, 0, frame.ClientSize.Width + SystemInformation.VerticalScrollBarWidth + px(4), frame.ClientSize.Height);
            Controls.Add(frame);
            Controls.Add(line);
            Controls.Add(gap);
            Controls.Add(_query);
            Controls.Add(_footer);

            Size = new Size(width, px(470));
            var area = shell.RectangleToScreen(shell.ClientRectangle);
            Location = new Point(area.Left + (area.Width - width) / 2, area.Top + area.Height / 7);
            _debounce.Tick += async (s, e) => { _debounce.Stop(); await SearchAsync(); };
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            Region = Region.FromHrgn(CreateRoundRectRgn(0, 0, Width + 1, Height + 1, UiTheme.Px(_shell, 28), UiTheme.Px(_shell, 28)));
            SendMessage(_query.Handle, 0x1501 /* EM_SETCUEBANNER */, (IntPtr)1, SearchHint());
            Show(Fixed(""));
        }

        protected override void OnShown(EventArgs e) { base.OnShown(e); _query.Focus(); }

        protected override void OnDeactivate(EventArgs e) { base.OnDeactivate(e); if (!IsDisposed) Close(); }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            _cts?.Cancel();
            _debounce.Dispose();
            base.OnFormClosed(e);
        }

        /// <summary>
        /// The search field's hint, from what this role can find: customers, OR numbers and items for the counter roles,
        /// less for a role without them, and "Search screens" when only screens can be found (the Super Admin).
        /// </summary>
        public static string SearchHint()
        {
            var parts = new List<string>();
            if (Features.Has(Feature.Customers) || Features.Has(Feature.Transactions)) parts.Add("customers");
            if (Features.Has(Feature.Transactions)) parts.Add("OR numbers");
            if (Features.Has(Feature.ItemAvailability)) parts.Add("items");
            if (parts.Count == 0) return "Search screens";
            return "Search " + (parts.Count == 1 ? parts[0] : string.Join(", ", parts.Take(parts.Count - 1)) + " and " + parts[parts.Count - 1]);
        }

        // ---------------- results ----------------
        /// <summary>Actions and screens: shown at once, filtered by the text, for what this role and plan allow.</summary>
        private List<Row> Fixed(string q)
        {
            bool match(string t) => q.Length == 0 || t.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0;
            var actions = new List<Row>();
            if (Features.Has(Feature.Transactions) && match("Record sale"))
                actions.Add(new Row { Text = "Record sale", Action = () => _shell.OpenPanel(new RecordSalePanel()) });
            if (Features.Has(Feature.Interactions) && match("Log interaction"))
                actions.Add(new Row { Text = "Log interaction", Action = () => _shell.OpenPanel(new LogInteractionPanel()) });
            if (Features.Has(Feature.Customers) && match("Add contact"))
                actions.Add(new Row { Text = "Add contact", Action = () => _shell.OpenPanel(new ContactPanel()) });
            var screens = _shell.Screens().Where(s => match(s.Name))
                .Select(s => new Row { Text = s.Name, Detail = s.Group, Key = "Go to", Action = () => _shell.Open(s.Feature) }).ToList();
            var rows = new List<Row>();
            Add(rows, "Actions", actions);
            Add(rows, "Screens", q.Length == 0 ? screens : screens.Take(5).ToList());
            return rows;
        }

        private static void Add(List<Row> rows, string group, List<Row> items)
        {
            if (items.Count == 0) return;
            rows.Add(new Row { Group = group });
            rows.AddRange(items);
        }

        private async Task SearchAsync()
        {
            var q = _query.Text.Trim();
            var call = ++_search;
            _cts?.Cancel();
            _cts = new CancellationTokenSource();
            var ct = _cts.Token;
            if (q.Length < 2) { Show(Fixed(q)); return; }

            var customersTask = Features.Has(Feature.Customers) || Features.Has(Feature.Transactions)
                ? Try(() => _sales.CustomerPicksAsync(q, ct)) : Task.FromResult<IList<PickItem>>(null);
            var salesTask = Features.Has(Feature.Transactions) && !_offline
                ? Try(async () => (await _sales.PageAsync(q, 1, 5, ct, null, null)).Rows) : Task.FromResult<List<SaleListRow>>(null);
            var itemsTask = Features.Has(Feature.ItemAvailability) && !_offline
                ? Try(async () => (await _items.PageAsync(q, 1, 5, ct, null)).Rows) : Task.FromResult<List<ItemListRow>>(null);
            await Task.WhenAll(customersTask, salesTask, itemsTask);
            if (IsDisposed || call != _search) return;

            var rows = new List<Row>();
            var customers = (customersTask.Result ?? new List<PickItem>()).Take(5).ToList();
            Add(rows, "Customers", customers.Select(c => new Row
            {
                Text = c.Text, Detail = c.Detail, Right = c.Pill,
                Action = () => OpenCustomer(c)
            }).ToList());
            var actions = new List<Row>();
            var top = customers.FirstOrDefault();
            if (top != null && Features.Has(Feature.Transactions))
                actions.Add(new Row { Text = "Record sale for " + top.Text, Key = "F2", Action = () => _shell.OpenPanel(new RecordSalePanel(top)) });
            if (top != null && Features.Has(Feature.Interactions))
                actions.Add(new Row { Text = "Log interaction for " + top.Text, Action = () => _shell.OpenPanel(new LogInteractionPanel(top)) });
            var fixedRows = Fixed(q);
            actions.AddRange(fixedRows.Where(r => !r.IsHeader && r.Key == null));
            Add(rows, "Actions", actions);
            Add(rows, "Sales", (salesTask.Result ?? new List<SaleListRow>()).Select(s => new Row
            {
                Text = s.OrNumber, Detail = $"{s.CustomerName}, {s.Date}", Right = Formats.Peso(s.Total, true),
                Action = () => { _shell.Open(Feature.Transactions); _shell.OpenPanel(new SalePanel(s.ReceiptNo)); }
            }).ToList());
            Add(rows, "Items", (itemsTask.Result ?? new List<ItemListRow>()).Select(i => new Row
            {
                Text = i.ProductName, Detail = i.CategoryName, Right = i.Status,
                Action = () => { _shell.Open(Feature.ItemAvailability); _shell.OpenPanel(new ItemPanel(i.ProductId)); }
            }).ToList());
            Add(rows, "Screens", fixedRows.Where(r => !r.IsHeader && r.Key != null).Take(5).ToList());
            if (rows.Count == 0) rows.Add(new Row { Group = $"Nothing found for \"{q}\"" });
            Show(rows);
        }

        private void OpenCustomer(PickItem c)
        {
            var id = c.Value is int n ? n : 0;
            if (id < 0) { _shell.OpenPanel(new SyncIssuesPanel()); return; }   // a contact made offline that hasn't uploaded
            if (Features.Has(Feature.Customers)) _shell.Open(Feature.Customers);
            _shell.OpenPanel(new CustomerPanel(id));
        }

        private static async Task<T> Try<T>(Func<Task<T>> load) where T : class
        {
            try { return await load(); }
            catch (OperationCanceledException) { return null; }
            catch (ApiException) { return null; }   // one group failing leaves the others
        }

        private void Show(List<Row> rows)
        {
            _list.BeginUpdate();
            _list.Items.Clear();
            foreach (var r in rows) _list.Items.Add(r);
            _list.EndUpdate();
            var first = rows.FindIndex(r => !r.IsHeader);
            if (first >= 0) _list.SelectedIndex = first;
        }

        // ---------------- keys ----------------
        private void Query_KeyDown(object sender, KeyEventArgs e)
        {
            switch (e.KeyCode)
            {
                case Keys.Escape: Close(); break;
                case Keys.Down: MoveSelection(1); break;
                case Keys.Up: MoveSelection(-1); break;
                case Keys.Tab: NextGroup(e.Shift ? -1 : 1); break;
                case Keys.Enter:
                    _debounce.Stop();
                    if (_list.SelectedIndex >= 0) Activate(_list.SelectedIndex);
                    break;
                default: return;
            }
            e.Handled = e.SuppressKeyPress = true;
        }

        protected override bool ProcessDialogKey(Keys keyData)
        {
            if (keyData == Keys.Tab || keyData == (Keys.Shift | Keys.Tab)) { NextGroup(keyData == Keys.Tab ? 1 : -1); return true; }
            return base.ProcessDialogKey(keyData);
        }

        private void MoveSelection(int step)
        {
            for (var i = _list.SelectedIndex + step; i >= 0 && i < _list.Items.Count; i += step)
                if (!((Row)_list.Items[i]).IsHeader) { _list.SelectedIndex = i; return; }
        }

        private void NextGroup(int step)
        {
            var i = _list.SelectedIndex;
            var group = i;
            while (group >= 0 && !((Row)_list.Items[group]).IsHeader) group--;
            for (var j = (step > 0 ? i + 1 : group - 1); j >= 0 && j < _list.Items.Count; j += step)
                if (((Row)_list.Items[j]).IsHeader)
                    if (j + 1 < _list.Items.Count && !((Row)_list.Items[j + 1]).IsHeader) { _list.SelectedIndex = j + 1; return; }   // the first row under that header
        }

        private void Activate(int index)
        {
            var row = (Row)_list.Items[index];
            if (row.IsHeader) return;
            var action = row.Action;
            Close();
            _shell.BeginInvoke(action);
        }

        // ---------------- drawing ----------------
        private void DrawRow(object sender, DrawItemEventArgs e)
        {
            if (e.Index < 0) return;
            var row = (Row)_list.Items[e.Index];
            var g = e.Graphics;
            using (var back = new SolidBrush(Back)) g.FillRectangle(back, e.Bounds);
            int px(float v) => UiTheme.Px(_shell, v);
            if (row.IsHeader)
            {
                TextRenderer.DrawText(g, row.Group, UiTheme.Font(Tokens.Label, _shell), new Rectangle(e.Bounds.X + px(4), e.Bounds.Y, e.Bounds.Width, e.Bounds.Height - px(4)),
                    Dim, TextFormatFlags.Left | TextFormatFlags.Bottom | TextFormatFlags.NoPadding);
                return;
            }
            var selected = (e.State & DrawItemState.Selected) != 0;
            var visible = _list.Parent?.ClientSize.Width ?? _list.ClientSize.Width;   // the part the frame shows
            var rect = new Rectangle(e.Bounds.X, e.Bounds.Y + px(2), Math.Min(e.Bounds.Width, visible) - 1, e.Bounds.Height - px(4));
            if (selected)
            {
                g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                using (var path = UiTheme.Rounded(rect, px(Tokens.RControl)))
                using (var fill = new SolidBrush(Raised)) g.FillPath(fill, path);
            }
            var right = rect.Right - px(10);
            var keyText = selected ? "Enter" : row.Key;
            if (!string.IsNullOrEmpty(keyText))
            {
                var kf = UiTheme.Font(Tokens.CaptionStrong, _shell);
                var size = TextRenderer.MeasureText(g, keyText, kf, Size.Empty, TextFormatFlags.NoPadding);
                var cap = new Rectangle(right - size.Width - px(10), rect.Y + (rect.Height - size.Height - px(6)) / 2, size.Width + px(10), size.Height + px(6));
                using (var path = UiTheme.Rounded(cap, px(4)))
                using (var pen = new Pen(Tokens.EspressoLine)) g.DrawPath(pen, path);
                TextRenderer.DrawText(g, keyText, kf, cap, Dim, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
                right = cap.Left - px(10);
            }
            if (!string.IsNullOrEmpty(row.Right))
            {
                var rf = UiTheme.Font(Tokens.Figure, _shell);
                var w = TextRenderer.MeasureText(g, row.Right, rf, Size.Empty, TextFormatFlags.NoPadding).Width;
                TextRenderer.DrawText(g, row.Right, rf, new Rectangle(right - w, rect.Y, w, rect.Height), Dim, TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
                right -= w + px(12);
            }
            var x = rect.X + px(10);
            var body = UiTheme.Font(Tokens.BodyStrong, _shell);
            var tw = Math.Min(TextRenderer.MeasureText(g, row.Text, body, Size.Empty, TextFormatFlags.NoPadding).Width, Math.Max(0, right - x));
            TextRenderer.DrawText(g, row.Text, body, new Rectangle(x, rect.Y, tw, rect.Height), Fore,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);
            if (!string.IsNullOrEmpty(row.Detail) && x + tw + px(10) < right)
                TextRenderer.DrawText(g, row.Detail, UiTheme.Font(Tokens.Body, _shell), new Rectangle(x + tw + px(10), rect.Y, right - x - tw - px(10), rect.Height), Dim,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);
        }

        [DllImport("gdi32.dll")]
        private static extern IntPtr CreateRoundRectRgn(int left, int top, int right, int bottom, int w, int h);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, string lParam);
    }
}
