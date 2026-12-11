using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using Aperture_CRM.Controllers;
using Aperture_CRM.Models;
using Aperture_CRM.Services.Offline;
using Aperture_CRM.Services;
using Aperture_CRM.Themes;
using Aperture_CRM.Views.Configure_Store_Settings;
using Aperture_CRM.Views.Generate_PDF_Report;
using Aperture_CRM.Views.Log_Customer_Interaction;
using Aperture_CRM.Views.Manage_Customers;
using Aperture_CRM.Views.Manage_Item_Availability;
using Aperture_CRM.Views.Manage_Retention_Actions;
using Aperture_CRM.Views.Manage_Users;
using Aperture_CRM.Views.Record_Customer_Transaction;
using Aperture_CRM.Views.Shared.Base;
using Aperture_CRM.Views.Shared.Components;
using Aperture_CRM.Views.Shared.Dialogs;
using Aperture_CRM.Views.View_BI_Dashboard;

namespace Aperture_CRM.Views.Shared
{
    /// <summary>
    /// Shell 2 (UI Guide "Shell", plan 4 and 8): the light sidebar (mark and store, search, the role's tiles,
    /// Shortcuts with counts, Insights pills, the plan card, the user card) and the content area, where each
    /// screen opens under the 44 px top bar (breadcrumb, "Updated just now", bell). Only what the role and plan
    /// allow is shown; nothing is greyed out. Opening a screen again reuses it, so its search, filters and page stay.
    /// </summary>
    public partial class MainShellForm : Form
    {
        private readonly SyncController _sync = new SyncController();
        private readonly HomeController _home = new HomeController();
        private readonly SessionController _session = new SessionController();

        private sealed class NavItem
        {
            public Feature Feature;
            public string Group;      // breadcrumb group: Work, Insights, Store, Platform ("" for Home)
            public IconToken Icon;
            public Func<ViewBase> Create;   // null = built in a later lab (not shown)
        }

        // Every screen in plan order; the designer declares its tile or Insights pill (the button's text names it),
        // and the role and plan decide which appear (plan section 4).
        private static readonly NavItem[] Nav =
        {
            new NavItem { Feature = Feature.Home, Group = "", Icon = Icons.Home, Create = () => new HomeView() },
            new NavItem { Feature = Feature.FollowUps, Group = "Work", Icon = Icons.Flag, Create = () => new FollowUpsView() },
            new NavItem { Feature = Feature.Customers, Group = "Work", Icon = Icons.Users, Create = () => new ManageCustomersView() },
            new NavItem { Feature = Feature.Transactions, Group = "Work", Icon = Icons.Receipt, Create = () => new RecordCustomerTransactionView() },
            new NavItem { Feature = Feature.Interactions, Group = "Work", Icon = Icons.Chat, Create = () => new LogCustomerInteractionView() },
            new NavItem { Feature = Feature.ItemAvailability, Group = "Work", Icon = Icons.Box, Create = () => new ManageItemAvailabilityView() },
            new NavItem { Feature = Feature.Users, Group = "Store", Icon = Icons.Users, Create = () => new ManageUsersView() },
            new NavItem { Feature = Feature.StoreSettings, Group = "Store", Icon = Icons.Sliders, Create = () => new ConfigureStoreSettingsView() },
            new NavItem { Feature = Feature.Platform, Group = "Platform", Icon = Icons.Chart, Create = () => new Manage_Tenants.PlatformView() },
            new NavItem { Feature = Feature.BusinessIntelligence, Group = "Insights", Icon = Icons.Chart, Create = () => new ViewBiDashboardView() },
            new NavItem { Feature = Feature.Retention, Group = "Insights", Icon = Icons.Users, Create = () => new ManageRetentionActionsView() },
            new NavItem { Feature = Feature.Reports, Group = "Insights", Icon = Icons.Chart, Create = () => new GeneratePdfReportView() },
        };

        private readonly Dictionary<Feature, ViewBase> _views = new Dictionary<Feature, ViewBase>();
        private readonly Dictionary<Feature, Button> _buttons;          // the designer's nav button for each screen
        private readonly List<Button> _tiles = new List<Button>();      // the tiles shown, in order
        private readonly List<Button> _pills = new List<Button>();      // the Insights pills shown
        private readonly ContextMenuStrip _userMenu = new ContextMenuStrip();
        private readonly Timer _updatedTimer = new Timer { Interval = 30000 };
        // the follow-up counts (PERF-14): half a second after the last save, and every minute; never on opening a screen
        private readonly Timer _countsSoon = new Timer { Interval = 500 };
        private readonly Timer _countsEvery = new Timer { Interval = 60000 };
        private DateTime _updatedAt = DateTime.Now;
        private bool _wasOffline;
        private readonly HashSet<Feature> _stale = new HashSet<Feature>();   // screens loaded while offline: reload when opened
        private bool _collapsed;
        private Feature _current;

        /// <summary>The Follow-ups list's scope ("mine" or "everyone"); the sidebar counts use the same one (plan 5.3).</summary>
        public string FollowUpScope { get; set; }

        /// <summary>The open shell, so one view can open another (e.g. Customers -> Interactions).</summary>
        public static MainShellForm Current { get; private set; }

        /// <summary>True when the user chose Sign out (Program shows the sign-in window again).</summary>
        public bool LoggedOut { get; private set; }

        /// <summary>Why the session ended under the user (a suspended store, an expired token); the sign-in window shows it.</summary>
        public string EndedMessage { get; private set; }

        public MainShellForm()
        {
            InitializeComponent();
            Current = this;
            _buttons = new Dictionary<Feature, Button>
            {
                [Feature.Home] = navHome, [Feature.FollowUps] = navFollowUps, [Feature.Customers] = navCustomers,
                [Feature.Transactions] = navTransactions, [Feature.Interactions] = navInteractions,
                [Feature.ItemAvailability] = navItemAvailability, [Feature.Users] = navUsers,
                [Feature.StoreSettings] = navStoreSettings, [Feature.Platform] = navPlatform,
                [Feature.BusinessIntelligence] = navBusinessIntelligence, [Feature.Retention] = navRetention, [Feature.Reports] = navReports,
            };
            _userMenu.Items.Add("Change password", null, (s, e) => ChangePassword());
            _userMenu.Items.Add(new ToolStripSeparator());
            _userMenu.Items.Add("Sign out", null, (s, e) => SignOut());
            _updatedTimer.Tick += (s, e) => ShowUpdated();
            _countsSoon.Tick += (s, e) => CountsSoonDue();
            _countsEvery.Tick += (s, e) => { _ = RefreshCountsAsync(); };
            AppEvents.Changed += OnDataChanged;
            lblAvatar.Click += (s, e) => ShowUserMenu();
            lblAvatar.Cursor = Cursors.Hand;
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            var platform = Session.Role == Roles.SuperAdmin;
            Text = platform ? "Aperture CRM · Platform" : $"Aperture CRM · {Session.CompanyName}";
            lblStore.Text = platform ? "Aperture platform" : Session.CompanyName;
            lblAvatar.Text = Session.FullName;
            lblUserName.Text = Session.FullName;
            lblUserRole.Text = platform ? "Super Admin" : $"{RoleName(Session.Role)} · {Formats.BranchName(Session.BranchId)}";
            ShowPlan();
            ShowNav();
            UiTheme.Apply(this);
            NavShell.StyleMenu(_userMenu, this);
            LayoutSidebar();
            var first = Nav.FirstOrDefault(n => n.Create != null && Features.Has(n.Feature));
            if (first != null) Open(first.Feature);
            if (first?.Feature != Feature.Home) _ = RefreshCountsAsync();   // Home brings its own counts
            _updatedTimer.Start();
            _countsEvery.Start();
            // Revisions R1: the counter keeps working offline; the top bar says so and how much waits to upload
            lnkSyncIssues.Click += (s, e2) => OpenPanel(new SyncIssuesPanel());
            lnkSyncIssues.Cursor = Cursors.Hand;
            lblSyncPill.Visible = lnkSyncIssues.Visible = false;
            _sync.StateChanged += ShowSyncState;
            if (Session.Role != Roles.SuperAdmin) _sync.Start();
            ApiClient.SessionEnded += OnSessionEnded;
            Session.BranchChanged += OnBranchChanged;
            if (!platform) _ = LoadBranchesAsync();
        }

        /// <summary>The store's branch names, for the role line and the branch switcher (Final Lab LF-R1).</summary>
        private async Task LoadBranchesAsync()
        {
            try
            {
                await ManageUsersController.ReloadBranchesAsync();
                if (IsDisposed) return;
                ShowBranches();
                BranchesLoaded?.Invoke();
            }
            catch (ApiException) { /* offline or an older API: the role line keeps "Main Branch" */ }
        }

        // ---------------- the branch shown (FRONTEND-HANDOFF §6.1) ----------------
        private const string AllBranches = "All branches";

        /// <summary>
        /// The top bar's branch: the Admin Client on Premium picks All branches or one branch, and every screen follows; a Manager or
        /// Staff member on Premium sees their own branch as a quiet pill. One-branch plans show neither.
        /// </summary>
        private void ShowBranches()
        {
            lblUserRole.Text = $"{RoleName(Session.Role)} · {Session.BranchName}";
            var premium = Session.PlanCode == "PREMIUM";
            cboBranchSwitch.Visible = Session.CanSwitchBranch;
            if (Session.CanSwitchBranch)
            {
                // a branch closed since it was picked: back to All branches
                if (Session.ActiveBranchId is int id && Session.Branches.All(b => b.BranchId != id)) Session.SetActiveBranch(null);
                cboBranchSwitch.BindStrings(new[] { AllBranches }.Concat(Session.Branches.Select(b => b.BranchName)),
                    Session.ActiveBranchId is int shown ? Session.NameOfBranch(shown) : AllBranches);
            }
            UiTheme.SetStatus(lblBranchPill, premium && !Session.CanSwitchBranch ? Session.BranchName : null);
            LayoutBranchControls();
        }

        /// <summary>The switcher or the pill sits left of the bell; "Updated just now" moves left of it.</summary>
        private void LayoutBranchControls()
        {
            var gap = UiTheme.Px(this, 16);
            Control shown = cboBranchSwitch.Visible ? cboBranchSwitch : lblBranchPill.Visible ? (Control)lblBranchPill : null;
            var right = btnBell.Left - gap;
            if (shown != null)
            {
                if (shown == lblBranchPill) lblBranchPill.Width = UiTheme.PillWidth(lblBranchPill.Text, lblBranchPill);
                else cboBranchSwitch.Width = UiTheme.Px(this, 190);
                shown.Left = right - shown.Width;
                shown.Top = (pnlTopBar.Height - shown.Height) / 2;
                right = shown.Left - gap;
            }
            lblUpdated.TextAlign = ContentAlignment.TopRight;
            lblUpdated.Left = right - lblUpdated.Width;
            ShowSyncState();
        }

        private void cboBranchSwitch_SelectionChangeCommitted(object sender, EventArgs e)
        {
            var name = (string)cboBranchSwitch.SelectedItem;
            Session.SetActiveBranch(Session.Branches.FirstOrDefault(b => b.BranchName == name)?.BranchId);
        }

        /// <summary>Raised once the branch list arrives (the top bar's switcher fills itself from it).</summary>
        public event Action BranchesLoaded;

        /// <summary>A 401 from a /tenant or /master call: sign out and say why on the sign-in window (FRONTEND-HANDOFF §5).</summary>
        private void OnSessionEnded(string message)
        {
            if (IsDisposed || LoggedOut) return;
            if (InvokeRequired) { BeginInvoke(new Action<string>(OnSessionEnded), message); return; }
            EndedMessage = message;
            SignOut();
        }

        /// <summary>The top bar's branch changed: every screen reloads, the open one now and the others when next shown.</summary>
        private void OnBranchChanged()
        {
            if (IsDisposed) return;
            if (InvokeRequired) { BeginInvoke(new Action(OnBranchChanged)); return; }
            foreach (var f in _views.Keys) _stale.Add(f);
            if (_views.TryGetValue(_current, out var shown) && !shown.IsDisposed) { _stale.Remove(_current); _ = shown.RefreshAsync(); }
            _ = RefreshCountsAsync();
        }

        /// <summary>
        /// Revisions R1: "✓ Updated just now" becomes an amber "Offline · 3 waiting to sync" pill while offline; after an upload
        /// it reads "Synced 3 records."; a red "2 sync issues" link opens Sync issues while anything was refused.
        /// </summary>
        private int _syncStateCall;   // the latest ShowSyncState; an older one that finishes later shows nothing

        private async void ShowSyncState()
        {
            if (IsDisposed) return;
            var call = ++_syncStateCall;
            // the offline file's counts are read off the UI thread, in one statement (PERF-17)
            var (waiting, issues) = await Task.Run(() => _sync.Counts());
            if (IsDisposed || call != _syncStateCall) return;
            var offline = _sync.IsOffline;
            // the connection is back: the screen on show reloads, and every other screen reloads when it is next opened,
            // so nothing still says "You're offline" (Revisions R4)
            if (_wasOffline && !offline)
            {
                foreach (var f in _views.Keys) _stale.Add(f);
                if (_views.TryGetValue(_current, out var shown) && !shown.IsDisposed) { _stale.Remove(_current); _ = shown.RefreshAsync(); }
                _ = RefreshCountsAsync();
            }
            _wasOffline = offline;
            UiTheme.SetStatus(lblSyncPill, offline ? $"Offline · {waiting} waiting to sync" : null);
            lblUpdated.Visible = !offline;
            if (!offline && _sync.LastSyncMessage is string done) lblUpdated.Text = "✓ " + done;
            lnkSyncIssues.Text = issues == 0 ? "" : issues == 1 ? "1 sync issue" : $"{issues} sync issues";
            lnkSyncIssues.Visible = issues > 0;
            // right-aligned where "Updated just now" sits; the issues link to its left
            var right = lblUpdated.Right;
            if (lblSyncPill.Visible)
            {
                lblSyncPill.Width = TextRenderer.MeasureText(lblSyncPill.Text, lblSyncPill.Font).Width + UiTheme.Px(this, 24);
                lblSyncPill.Left = right - lblSyncPill.Width;
                lblSyncPill.Top = (pnlTopBar.Height - lblSyncPill.Height) / 2;
                right = lblSyncPill.Left - UiTheme.Px(this, 12);
            }
            else
            {
                // left of where "✓ Updated just now" starts: the label's text sits at its left unless it is right-aligned
                var textWidth = TextRenderer.MeasureText(lblUpdated.Text, lblUpdated.Font).Width;
                var rightAligned = lblUpdated.TextAlign == ContentAlignment.TopRight || lblUpdated.TextAlign == ContentAlignment.MiddleRight
                                   || lblUpdated.TextAlign == ContentAlignment.BottomRight;
                right = (rightAligned ? lblUpdated.Right - textWidth : lblUpdated.Left) - UiTheme.Px(this, 12);
            }
            lnkSyncIssues.Width = TextRenderer.MeasureText(lnkSyncIssues.Text, lnkSyncIssues.Font).Width + UiTheme.Px(this, 4);
            lnkSyncIssues.Left = right - lnkSyncIssues.Width;
        }

        // ---------------- sidebar ----------------
        /// <summary>The plan card: plan name, renewal date and how much of the subscription period has passed.</summary>
        private void ShowPlan()
        {
            if (Session.Role == Roles.SuperAdmin || string.IsNullOrEmpty(Session.PlanCode)) { pnlPlan.Visible = false; return; }
            lblPlanName.Text = $"{PlanName(Session.PlanCode)} plan";
            var end = Session.SubscriptionEnd;
            lblPlanInfo.Text = end == null ? "" : $"Renews {end.Value:MMM d, yyyy}";
            var start = Session.SubscriptionStart;
            var share = start != null && end != null && end > start
                ? (DateTime.Today - start.Value.Date).TotalDays / (end.Value.Date - start.Value.Date).TotalDays : 0;
            NavShell.SetBar(pnlPlanBar, share);
        }

        /// <summary>
        /// Shows the role's tiles and Insights pills (plan section 4): the designer declares one button per screen and the
        /// plan hides the rest. Shortcuts only for who has Follow-ups.
        /// </summary>
        private void ShowNav()
        {
            foreach (var item in Nav)
            {
                var button = _buttons[item.Feature];
                var shown = item.Create != null && Features.Has(item.Feature);
                button.Visible = shown;
                NavShell.SetNavIcon(button, item.Icon);
                if (shown) (button.Parent == flpTiles ? _tiles : _pills).Add(button);
            }
            var work = Features.Has(Feature.FollowUps);
            lblShortcuts.Visible = flpShortcuts.Visible = work;
            lblInsights.Visible = flpInsights.Visible = _pills.Count > 0;
            NavShell.SetShortcut(btnOverdue, "bad", null);
            NavShell.SetShortcut(btnReadyToCall, "warn", null);
            NavShell.SetShortcut(btnFollowUpInquiries, null, null);
            btnBell.Visible = work;
        }

        /// <summary>
        /// Tiles two to a row (one, icon only, when collapsed); the sections below follow them. The tiles flow, so a
        /// tile the plan hides leaves no gap; this only sizes the ones shown.
        /// </summary>
        private void LayoutSidebar()
        {
            int px(float v) => UiTheme.Px(this, v);
            var gap = px(Tokens.TileGap);
            var columns = _collapsed ? 1 : 2;
            var tileH = px(_collapsed ? 40 : Tokens.HTile);
            var rows = (int)Math.Ceiling(_tiles.Count / (double)columns);
            var side = px(Tokens.SidebarPad);
            var width = pnlSidebar.ClientSize.Width - side * 2;
            var tileW = columns == 2 ? (width - gap) / 2 : width;

            flpTiles.SuspendLayout();
            for (var i = 0; i < _tiles.Count; i++)
            {
                var tile = _tiles[i];
                int col = i % columns, row = i / columns;
                tile.Size = new Size(tileW, tileH);
                tile.Margin = new Padding(0, 0, columns == 2 && col == 0 ? gap : 0, row < rows - 1 ? gap : 0);
                NavShell.SetNavCompact(tile, _collapsed);
            }
            flpTiles.SetBounds(side, _collapsed ? px(92) : px(104), width, rows * tileH + Math.Max(0, rows - 1) * gap);
            flpTiles.ResumeLayout(true);

            // Shortcuts and Insights stack under the tiles
            var y = flpTiles.Bottom + px(18);
            if (lblShortcuts.Visible)
            {
                lblShortcuts.Top = y;
                flpShortcuts.Top = lblShortcuts.Bottom + px(4);
                flpShortcuts.Height = px(Tokens.HShortcut) * 3;
                foreach (Control b in flpShortcuts.Controls) b.Width = flpShortcuts.ClientSize.Width;
                y = flpShortcuts.Bottom + px(14);
            }
            if (lblInsights.Visible)
            {
                lblInsights.Top = y;
                flpInsights.Top = lblInsights.Bottom + px(6);
                foreach (var b in _pills)
                {
                    b.Width = flpInsights.ClientSize.Width;
                    b.Height = px(Tokens.HNavPill);
                    b.Margin = new Padding(0, 0, 0, px(4));
                }
                flpInsights.Height = _pills.Count * (px(Tokens.HNavPill) + px(4));
            }
        }

        private void btnCollapse_Click(object sender, EventArgs e) => SetCollapsed(!_collapsed);

        /// <summary>Collapsed: a narrow strip with the mark, the tiles' icons and the user's initials.</summary>
        private void SetCollapsed(bool collapsed)
        {
            _collapsed = collapsed;
            int px(float v) => UiTheme.Px(this, v);
            SuspendLayout();
            pnlSidebar.Width = px(collapsed ? Tokens.WSidebarCollapsed : Tokens.WSidebarLight);
            var work = Features.Has(Feature.FollowUps);
            foreach (var c in new Control[] { lblWordmark, lblStore, txtNavSearch, lblUserName, lblUserRole, btnUserMenu })
                c.Visible = !collapsed;
            lblShortcuts.Visible = flpShortcuts.Visible = !collapsed && work;
            lblInsights.Visible = flpInsights.Visible = !collapsed && _pills.Count > 0;
            pnlPlan.Visible = !collapsed && Session.Role != Roles.SuperAdmin && !string.IsNullOrEmpty(Session.PlanCode);
            picMark.Location = new Point(collapsed ? px(18) : px(14), px(16));
            btnCollapse.Location = collapsed ? new Point(px(19), px(54)) : new Point(pnlSidebar.ClientSize.Width - px(38), px(18));
            NavShell.SetButtonIcon(btnCollapse, collapsed ? Icons.Expand : Icons.Collapse);
            lblAvatar.Left = collapsed ? px(6) : px(10);
            LayoutSidebar();
            ResumeLayout(true);
            pnlSidebar.Invalidate(true);
        }

        // ---------------- screens ----------------
        /// <summary>Opens (or reuses) a screen under the top bar and marks its tile or pill as current.</summary>
        public ViewBase Open(Feature feature)
        {
            var item = Nav.FirstOrDefault(n => n.Feature == feature);
            if (item?.Create == null || !Features.Has(feature)) return null;
            if (!_views.TryGetValue(feature, out var view) || view.IsDisposed)
            {
                view = item.Create();
                view.Dock = DockStyle.Fill;
                _views[feature] = view;
                pnlContent.Controls.Add(view);   // the view styles itself once, in ViewBase.OnLoad (PERF-17)
                _stale.Remove(feature);
            }
            else if (_stale.Remove(feature)) view.MarkStale();   // it was loaded while offline: reloads as it is shown
            foreach (var v in _views.Values) v.Visible = ReferenceEquals(v, view);
            view.BringToFront();   // docked last, so it fills the space under the top bar
            _current = feature;
            var name = _buttons[feature].Text;
            lblCrumb.Text = item.Group.Length == 0 ? name : $"{item.Group} / {name}";
            if (_buttons.TryGetValue(feature, out var button)) UiTheme.SetCurrentNav(button);
            _updatedAt = DateTime.Now;
            ShowUpdated();
            return view;
        }

        /// <summary>Opens a side panel over the content area (the top bar and the screen), closing any panel already open.</summary>
        public void OpenPanel(SidePanelBase panel)
        {
            foreach (var open in pnlContent.Controls.OfType<SidePanelBase>().ToList()) open.ClosePanel();
            panel.ShowIn(pnlContent);
        }

        /// <summary>Opens a screen and hands it something to show, e.g. the customer to log for.</summary>
        public T Open<T>(Feature feature, Action<T> init) where T : ViewBase
        {
            var view = Open(feature) as T;
            if (view != null) init?.Invoke(view);
            return view;
        }

        /// <summary>The Follow-ups badge, the Shortcuts counts and the bell's dot, from GET /tenant/follow-ups (counts only).</summary>
        private async Task RefreshCountsAsync()
        {
            if (!Features.Has(Feature.FollowUps)) return;
            try
            {
                var f = await _home.FollowUpCountsAsync(FollowUpScope);
                if (!IsDisposed) ShowCounts(f);
            }
            catch (ApiException) { /* the counts are a convenience; each screen shows its own errors */ }
        }

        /// <summary>
        /// Shows follow-up counts a screen already has (Home's one request brings them), so the shell does not ask again.
        /// Counts for another scope than the Follow-ups list's are left out.
        /// </summary>
        public void ShowCounts(FollowUpSummary f)
        {
            if (f == null || IsDisposed || !Features.Has(Feature.FollowUps)) return;
            if (FollowUpScope != null && !string.Equals(FollowUpScope, f.Scope, StringComparison.OrdinalIgnoreCase)) return;
            if (_buttons.TryGetValue(Feature.FollowUps, out var tile)) UiTheme.SetNavBadge(tile, f.Total > 0 ? f.Total.ToString("N0") : null);
            NavShell.SetShortcut(btnOverdue, "bad", f.Complaints.Overdue.ToString("N0"));
            NavShell.SetShortcut(btnReadyToCall, "warn", f.ReadyToCall.Total.ToString("N0"));
            NavShell.SetShortcut(btnFollowUpInquiries, null, f.Inquiries.Total.ToString("N0"));
            NavShell.SetBellDot(btnBell, f.Total > 0);
        }

        /// <summary>A save anywhere: the Follow-ups badge, Shortcuts and bell catch up half a second after the last one.</summary>
        private void OnDataChanged(string what)
        {
            if (IsDisposed) return;
            if (what == AppEvents.Branches) ShowBranches();   // the saving panel has reloaded Session.Branches
            _updatedAt = DateTime.Now;
            ShowUpdated();
            _countsSoon.Stop();   // restart: several saves in a row (a sync) ask once
            _countsSoon.Start();
        }

        private void CountsSoonDue()
        {
            _countsSoon.Stop();
            // Home on show reloads on the same save and brings the counts for the default scope itself
            if (_current == Feature.Home && FollowUpScope == null) return;
            _ = RefreshCountsAsync();
        }

        /// <summary>"Updated just now", then "Updated 3 min ago" until the screen is opened or refreshed again.</summary>
        private void ShowUpdated()
        {
            var minutes = (int)(DateTime.Now - _updatedAt).TotalMinutes;
            lblUpdated.Text = minutes < 1 ? "✓ Updated just now" : $"✓ Updated {minutes} min ago";
            if (_sync.IsStarted) ShowSyncState();
        }

        /// <summary>A shortcut opens Follow-ups at its group (UI Guide "Shell").</summary>
        private void btnShortcut_Click(object sender, EventArgs e)
        {
            var group = sender == btnOverdue ? FollowUpsView.GroupComplaints : sender == btnReadyToCall ? FollowUpsView.GroupReady : FollowUpsView.GroupInquiries;
            if (Open(Feature.FollowUps) is FollowUpsView view) BeginInvoke(new Action(() => view.ShowGroup(group)));
        }

        private void btnBell_Click(object sender, EventArgs e) => Open(Feature.FollowUps);

        /// <summary>A tile or Insights pill opens its screen.</summary>
        private void nav_Click(object sender, EventArgs e) => Open(_buttons.First(b => ReferenceEquals(b.Value, sender)).Key);

        // ---------------- search (Ctrl K) ----------------
        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (keyData == (Keys.Control | Keys.K))
            {
                if (_collapsed) SetCollapsed(false);
                txtNavSearch.Focus();
                txtNavSearch.SelectAll();
                return true;
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        /// <summary>Enter searches Customers for the text (sales and items join when their screens are rebuilt); Esc clears.</summary>
        private void txtNavSearch_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Escape) { txtNavSearch.Clear(); e.SuppressKeyPress = true; return; }
            if (e.KeyCode != Keys.Enter) return;
            e.SuppressKeyPress = true;
            var text = txtNavSearch.Text.Trim();
            if (text.Length == 0 || !Features.Has(Feature.Customers)) return;
            var view = Open(Feature.Customers);
            var box = FindSearch(view);
            if (box != null) { box.Text = text; box.Focus(); box.SelectionStart = box.TextLength; }
        }

        private static TextBox FindSearch(Control root)
        {
            if (root == null) return null;
            foreach (Control c in root.Controls)
            {
                if (c is TextBox tb && UiTheme.RoleOf(tb) == "search") return tb;
                var found = FindSearch(c);
                if (found != null) return found;
            }
            return null;
        }

        // ---------------- the user card ----------------
        private void btnUserMenu_Click(object sender, EventArgs e) => ShowUserMenu();

        private void ShowUserMenu()
        {
            var anchorTo = _collapsed ? (Control)lblAvatar : btnUserMenu;
            _userMenu.Show(anchorTo, new Point(0, -_userMenu.GetPreferredSize(Size.Empty).Height - UiTheme.Px(this, 4)));
        }

        private void ChangePassword()
        {
            using (var dialog = new ChangePasswordDialog()) dialog.ShowDialog(this);
        }

        private void SignOut()
        {
            LoggedOut = true;
            Close();
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            _updatedTimer.Stop();
            _updatedTimer.Dispose();
            _countsSoon.Stop();
            _countsSoon.Dispose();
            _countsEvery.Stop();
            _countsEvery.Dispose();
            _sync.StateChanged -= ShowSyncState;
            _sync.Stop();
            ApiClient.SessionEnded -= OnSessionEnded;
            Session.BranchChanged -= OnBranchChanged;
            AppEvents.Changed -= OnDataChanged;
            _userMenu.Dispose();
            _session.SignOut();
            if (ReferenceEquals(Current, this)) Current = null;
            base.OnFormClosed(e);
        }


        private static string PlanName(string code) =>
            code == "BASIC" ? "Basic" : code == "STANDARD" ? "Standard" : code == "PREMIUM" ? "Premium" : code;

        public static string RoleName(string role) => role == Roles.AdminClient ? "Admin Client" : role;
    }
}
