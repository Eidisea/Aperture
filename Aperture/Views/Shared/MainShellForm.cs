using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using Aperture_CRM.Services.Offline;
using Aperture_CRM.Services;
using Aperture_CRM.Themes;
using Aperture_CRM.Views.Shared.Base;
using Aperture_CRM.Views.Shared.Components;
using Aperture_CRM.Views.Shared.Dialogs;
using Aperture_CRM.Models.AdminClient.StoreAdministration;
using Aperture_CRM.Models.Manager.ReportsAndAnalytics;
using Aperture_CRM.Models.Shared.Auth;
using Aperture_CRM.Models.Shared.Common;
using Aperture_CRM.Models.Shared.MessageStaff;
using Aperture_CRM.Models.Shared.ReportsAndAnalytics;
using Aperture_CRM.Models.SuperAdmin.PlatformAdministration;
using Aperture_CRM.Views.AdminClient.StoreAdministration.ConfigureStoreSettings;
using Aperture_CRM.Views.AdminClient.StoreAdministration.ManageBranches;
using Aperture_CRM.Views.AdminClient.StoreAdministration.ManageUsers;
using Aperture_CRM.Views.Manager.ReportsAndAnalytics.ManageRetentionActions;
using Aperture_CRM.Views.Shared.CustomerManagement.LogCustomerInteraction;
using Aperture_CRM.Views.Shared.CustomerManagement.ManageCustomers;
using Aperture_CRM.Views.Shared.CustomerManagement.ManageItemAvailability;
using Aperture_CRM.Views.Shared.CustomerManagement.RecordCustomerTransaction;
using Aperture_CRM.Views.Shared.MessageStaff;
using Aperture_CRM.Views.Shared.ReportsAndAnalytics.GeneratePdfReport;
using Aperture_CRM.Views.Shared.ReportsAndAnalytics.ViewBiDashboard;

namespace Aperture_CRM.Views.Shared
{
    /// <summary>
    /// Shell 3 (redesign U2): a 232 px sidebar with the store switcher at the top (mark, store, branch) and one list of
    /// rows under the Work, Insights and Store labels; a 56 px top bar with the search field that opens the command bar
    /// (Ctrl K), the sync state, the bell (what needs attention) and the avatar menu (name, role, branch, plan, Change
    /// password, Sign out). No account card. Only what the role and plan allow is shown; nothing is greyed out.
    /// Opening a screen again reuses it, so its search, filters and page stay.
    /// </summary>
    public partial class MainShellForm : Form
    {
        private readonly SyncClient _sync = new SyncClient();
        private readonly HomeClient _home = new HomeClient();
        private readonly SessionClient _session = new SessionClient();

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
            new NavItem { Feature = Feature.Messages, Group = "Work", Icon = Icons.Chat, Create = () => new MessagesView() },
            new NavItem { Feature = Feature.Customers, Group = "Work", Icon = Icons.Users, Create = () => new ManageCustomersView() },
            new NavItem { Feature = Feature.Transactions, Group = "Work", Icon = Icons.Receipt, Create = () => new RecordCustomerTransactionView() },
            new NavItem { Feature = Feature.Interactions, Group = "Work", Icon = Icons.Chat, Create = () => new LogCustomerInteractionView() },
            new NavItem { Feature = Feature.ItemAvailability, Group = "Work", Icon = Icons.Box, Create = () => new ManageItemAvailabilityView() },
            new NavItem { Feature = Feature.Users, Group = "Store", Icon = Icons.Users, Create = () => new ManageUsersView() },
            new NavItem { Feature = Feature.StoreSettings, Group = "Store", Icon = Icons.Sliders, Create = () => new ConfigureStoreSettingsView() },
            new NavItem { Feature = Feature.Platform, Group = "Platform", Icon = Icons.Chart, Create = () => new Aperture_CRM.Views.SuperAdmin.PlatformAdministration.ManageTenantsAndSubscriptions.PlatformView() },
            new NavItem { Feature = Feature.BusinessIntelligence, Group = "Insights", Icon = Icons.Chart, Create = () => new ViewBiDashboardView() },
            new NavItem { Feature = Feature.Retention, Group = "Insights", Icon = Icons.Heart, Create = () => new ManageRetentionActionsView() },
            new NavItem { Feature = Feature.Reports, Group = "Insights", Icon = Icons.File, Create = () => new GeneratePdfReportView() },
        };

        private readonly Dictionary<Feature, ViewBase> _views = new Dictionary<Feature, ViewBase>();
        private readonly Dictionary<Feature, Button> _buttons;          // the designer's nav button for each screen
        private readonly List<Button> _tiles = new List<Button>();      // the tiles shown, in order
        private readonly List<Button> _pills = new List<Button>();      // the Insights pills shown
        private readonly ContextMenuStrip _userMenu = new ContextMenuStrip();
        private readonly ContextMenuStrip _bellMenu = new ContextMenuStrip();
        private readonly List<Label> _groupLabels = new List<Label>();   // Work, Insights, Store, made in ShowNav
        private readonly List<Control> _navOrder = new List<Control>();   // labels and rows, top to bottom
        private FollowUpSummary _counts;                                  // the last follow-up counts, for the bell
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
                [Feature.Messages] = MakeNavRow("navMessages", "Messages"),
            };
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
            if (platform) UsePlatformHeader();   // Super Admin: a full-width header with two tabs, no sidebar
            UseProfileLine();                    // "Name · Role" beside the avatar (MainShellForm.Workspace.cs)
            if (!platform) BuildWorkspace();     // Aperture at the sidebar's top, the store's workspace card at its bottom
            btnSearch.Text = CommandBarForm.SearchHint();
            btnSearch.AccessibleName = btnSearch.Text + " (Ctrl+K)";
            BuildUserMenu();
            pnlSidebar.Width = UiTheme.Px(this, Tokens.WSidebarLight);
            LayoutSidebar();
            LayoutTopBar();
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
            if (!platform) _ = StartMessagingAsync();
        }

        /// <summary>The store's branch names, for the role line and the branch switcher (Final Lab LF-R1).</summary>
        private async Task LoadBranchesAsync()
        {
            try
            {
                await ManageUsersClient.ReloadBranchesAsync();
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
            lblUserRole.Text = "· " + RoleLine();   // the branch is on the sidebar's workspace card
            var premium = Session.PlanCode == "PREMIUM";
            cboBranchSwitch.Visible = false;   // the list behind the one-line switcher (lblBranchPill opens it as a menu)
            if (Session.CanSwitchBranch)
            {
                // a branch closed since it was picked: back to All branches
                if (Session.ActiveBranchId is int id && Session.Branches.All(b => b.BranchId != id)) Session.SetActiveBranch(null);
                cboBranchSwitch.BindStrings(new[] { AllBranches }.Concat(Session.Branches.Select(b => b.BranchName)),
                    Session.ActiveBranchId is int shown ? Session.NameOfBranch(shown) : AllBranches);
            }
            // U2: the branch sits under the store name in the sidebar's switcher; a switcher where the role can change it
            ShowBranchLine();
            BuildUserMenu();
            LayoutSidebar();
        }

        /// <summary>U2 top bar: the search field on the left; the sync state, the bell and the avatar on the right.</summary>
        private void LayoutTopBar()
        {
            int px(float v) => UiTheme.Px(this, v);
            pnlTopBar.Height = px(Tokens.HTopBar);
            var right = pnlTopBar.ClientSize.Width - px(24);
            lblAvatar.Size = new Size(px(Tokens.AvatarTop), px(Tokens.AvatarTop));
            lblAvatar.Location = new Point(right - lblAvatar.Width, (pnlTopBar.Height - lblAvatar.Height) / 2);
            btnBell.Size = new Size(px(Tokens.BellSize), px(Tokens.BellSize));
            var profile = LayoutProfileLine(lblAvatar.Left);
            btnBell.Location = new Point((btnBell.Visible ? profile - px(12) - btnBell.Width : profile), (pnlTopBar.Height - btnBell.Height) / 2);
            var edge = btnBell.Visible ? btnBell.Left : profile;
            lblUpdated.TextAlign = ContentAlignment.MiddleRight;
            lblUpdated.Height = px(20);
            lblUpdated.Width = px(170);
            lblUpdated.Location = new Point(edge - px(16) - lblUpdated.Width, (pnlTopBar.Height - lblUpdated.Height) / 2);
            lblSyncPill.Top = lnkSyncIssues.Top = (pnlTopBar.Height - lblSyncPill.Height) / 2;
            btnSearch.Location = new Point(px(24), (pnlTopBar.Height - px(Tokens.HButton)) / 2);
            btnSearch.Size = new Size(Math.Max(px(200), Math.Min(px(Tokens.WTopSearch), lblUpdated.Left - px(24) - btnSearch.Left)), px(Tokens.HButton));
            if (_sync.IsStarted) ShowSyncState();
            if (IsPlatform) LayoutPlatformHeader();
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            if (IsHandleCreated && pnlTopBar != null) LayoutTopBar();
        }

        private void cboBranchSwitch_SelectionChangeCommitted(object sender, EventArgs e)
        {
            var name = (string)cboBranchSwitch.SelectedItem;
            Session.SetActiveBranch(Session.Branches.FirstOrDefault(b => b.BranchName == name)?.BranchId);
            ShowBranchLine();
        }

        private ContextMenuStrip _branchMenu;
        private bool _chevronHooked;

        /// <summary>
        /// The line under the store name: the user's branch, or for a role that can switch, "All branches ▾" (one line, the
        /// same size as the branch text, instead of a boxed dropdown squeezed under the name). A click opens the branch menu.
        /// </summary>
        private void ShowBranchLine()
        {
            var switcher = Session.CanSwitchBranch;
            lblBranchPill.Text = switcher ? cboBranchSwitch.SelectedItem as string ?? AllBranches : Session.BranchName;
            if (switcher && !_chevronHooked)
            {
                // a small chevron after the text says it opens a list (drawn: Inter has no ▾ glyph)
                _chevronHooked = true;
                lblBranchPill.Paint += (s, e) =>
                {
                    if (!Session.CanSwitchBranch) return;
                    var w = TextRenderer.MeasureText(lblBranchPill.Text, lblBranchPill.Font).Width;
                    var c = UiTheme.Px(this, 3.5f);
                    var x = w + UiTheme.Px(this, 4) + c;
                    var y = lblBranchPill.Height / 2f;
                    e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                    using (var pen = new Pen(lblBranchPill.ForeColor, Math.Max(1f, UiTheme.Px(this, 1.25f))))
                        e.Graphics.DrawLines(pen, new[] { new PointF(x - c, y - c / 2f), new PointF(x, y + c / 2f), new PointF(x + c, y - c / 2f) });
                };
            }
            lblBranchPill.Invalidate();
            lblBranchPill.Visible = !_collapsed && (switcher || !string.IsNullOrEmpty(Session.BranchName));
            lblBranchPill.Cursor = switcher ? Cursors.Hand : Cursors.Default;
            lblBranchPill.AccessibleRole = switcher ? AccessibleRole.ButtonDropDown : AccessibleRole.StaticText;
            lblBranchPill.AccessibleName = switcher ? "Branch shown" : null;
        }

        private void lblBranchPill_Click(object sender, EventArgs e)
        {
            if (!Session.CanSwitchBranch) return;
            _branchMenu?.Dispose();
            _branchMenu = new ContextMenuStrip { ShowImageMargin = false, ShowCheckMargin = true };
            foreach (string name in cboBranchSwitch.Items)
            {
                var item = new ToolStripMenuItem(name) { Checked = name == (string)cboBranchSwitch.SelectedItem };
                item.Click += (s, a) =>
                {
                    cboBranchSwitch.SelectedItem = name;
                    cboBranchSwitch_SelectionChangeCommitted(cboBranchSwitch, EventArgs.Empty);
                };
                _branchMenu.Items.Add(item);
            }
            NavShell.StyleMenu(_branchMenu, this);
            _branchMenu.Show(lblBranchPill, new Point(0, lblBranchPill.Height + UiTheme.Px(this, 2)));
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
            // U2: one list in the sidebar, grouped under the labels the app already uses (Home leads Work)
            string groupOf(NavItem n) => n.Feature == Feature.Home ? "Work" : n.Group;
            var order = new[] { "Work", "Insights", "Store", "Platform" };
            flpTiles.SuspendLayout();
            foreach (var item in Nav)
            {
                var button = _buttons[item.Feature];
                var shown = item.Create != null && Features.Has(item.Feature) && !(item.Feature == Feature.Interactions && InteractionsInFollowUps);
                button.Visible = shown;
                NavShell.SetNavIcon(button, item.Icon);
                if (button.Parent != flpTiles) { button.Parent.Controls.Remove(button); flpTiles.Controls.Add(button); }   // the Insights rows join the one list
                if (shown) _tiles.Add(button);
            }
            flpTiles.Controls.Clear();
            foreach (var group in order)
            {
                var items = Nav.Where(n => groupOf(n) == group && _tiles.Contains(_buttons[n.Feature])).ToList();
                if (items.Count == 0) continue;
                var label = new Label { Text = group, Tag = "nav-heading", AutoSize = false, TextAlign = ContentAlignment.BottomLeft };
                _groupLabels.Add(label);
                _navOrder.Add(label);
                flpTiles.Controls.Add(label);
                foreach (var n in items) { _navOrder.Add(_buttons[n.Feature]); flpTiles.Controls.Add(_buttons[n.Feature]); }
            }
            foreach (var b in Nav.Select(n => _buttons[n.Feature]).Where(b => !_tiles.Contains(b))) { b.Visible = false; flpTiles.Controls.Add(b); }
            flpTiles.ResumeLayout(false);
            // the old sidebar parts: the search moved to the top bar, Shortcuts to the bell, the plan and account cards to the avatar menu
            foreach (var c in new Control[] { lblWordmark, txtNavSearch, lblShortcuts, flpShortcuts, lblInsights, flpInsights, pnlPlan, pnlUser })
                c.Visible = false;
            NavShell.SetShortcut(btnOverdue, "bad", null);
            NavShell.SetShortcut(btnReadyToCall, "warn", null);
            NavShell.SetShortcut(btnFollowUpInquiries, null, null);
            btnBell.Visible = Features.Has(Feature.FollowUps) || Features.MessagingReady;
        }

        /// <summary>U4: with Follow-ups available, Interactions is its second tab rather than a sidebar row.</summary>
        private static bool InteractionsInFollowUps => Features.Has(Feature.FollowUps) && Features.Has(Feature.Interactions);

        /// <summary>The screens this role can open, for the command bar.</summary>
        internal IEnumerable<(Feature Feature, string Name, string Group)> Screens() =>
            Nav.Where(n => n.Create != null && Features.Has(n.Feature)).Select(n => (n.Feature, _buttons[n.Feature].Text, n.Group.Length == 0 ? "Work" : n.Group));

        /// <summary>
        /// Tiles two to a row (one, icon only, when collapsed); the sections below follow them. The tiles flow, so a
        /// tile the plan hides leaves no gap; this only sizes the ones shown.
        /// </summary>
        private void LayoutSidebar()
        {
            if (IsPlatform) return;   // no sidebar for the Super Admin (MainShellForm.Platform.cs)
            int px(float v) => UiTheme.Px(this, v);
            var side = px(Tokens.SidebarPad);
            var width = pnlSidebar.ClientSize.Width - side * 2;

            // Aperture's mark and wordmark at the top, the store's workspace card at the bottom (MainShellForm.Workspace.cs)
            var bottom = LayoutSidebarEnds();
            var top = px(_collapsed ? 60 : 60);

            flpTiles.SuspendLayout();
            foreach (var label in _groupLabels)
            {
                label.Visible = !_collapsed;
                label.Size = new Size(width, px(26));
                label.Margin = new Padding(0, px(6), 0, px(2));
                label.Padding = new Padding(px(10), 0, 0, px(2));
            }
            var first = true;
            foreach (var row in _tiles)
            {
                row.Size = new Size(width, px(Tokens.HNavRow));
                row.Margin = new Padding(0, _collapsed && first ? 0 : 0, 0, px(2));
                NavShell.SetNavCompact(row, _collapsed);
                first = false;
            }
            var height = _tiles.Sum(c => c.Height + c.Margin.Vertical) + (_collapsed ? 0 : _groupLabels.Sum(c => c.Height + c.Margin.Vertical));
            flpTiles.SetBounds(side, top, width, Math.Min(height + px(4), bottom - px(8) - top));
            flpTiles.AutoScroll = height + px(4) > flpTiles.Height;
            flpTiles.ResumeLayout(true);

        }

        private void btnCollapse_Click(object sender, EventArgs e) => SetCollapsed(!_collapsed);

        /// <summary>Collapsed: a 60 px rail with the mark and the rows' icons; counts become amber dots.</summary>
        private void SetCollapsed(bool collapsed)
        {
            _collapsed = collapsed;
            int px(float v) => UiTheme.Px(this, v);
            SuspendLayout();
            pnlSidebar.Width = px(collapsed ? Tokens.WSidebarCollapsed : Tokens.WSidebarLight);
            ShowBranchLine();
            NavShell.SetButtonIcon(btnCollapse, collapsed ? Icons.Expand : Icons.Collapse);
            LayoutSidebar();
            LayoutTopBar();
            ResumeLayout(true);
            pnlSidebar.Invalidate(true);
        }

        // ---------------- screens ----------------
        /// <summary>Opens (or reuses) a screen under the top bar and marks its tile or pill as current.</summary>
        public ViewBase Open(Feature feature)
        {
            // U4: Interactions is a Follow-ups tab; links to it (the dashboard's graph detail, the command bar) land there
            if (feature == Feature.Interactions && InteractionsInFollowUps)
                return (Open(Feature.FollowUps) as FollowUpsView)?.ShowInteractions() ?? Open(Feature.FollowUps);
            var item = Nav.FirstOrDefault(n => n.Feature == feature);
            if (item?.Create == null || !Features.Has(feature)) return null;
            if (!_views.TryGetValue(feature, out var view) || view.IsDisposed)
            {
                view = item.Create();
                AdoptPlatformView(view);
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
            _counts = f;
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

        /// <summary>
        /// U2: the bell lists what needs attention that the app already knows (the old Shortcuts' counts and sync issues);
        /// each line opens Follow-ups at its group. Messages and mentions join it when the backend has them (B1).
        /// </summary>
        private async void btnBell_Click(object sender, EventArgs e)
        {
            var (_, issues) = await Task.Run(() => _sync.Counts());
            var notes = await LatestNotificationsAsync();
            if (IsDisposed) return;
            _bellMenu.Items.Clear();
            var head = new ToolStripLabel("Notifications");
            _bellMenu.Items.Add(head);
            AddNotificationLines(notes);
            void line(string text, int n, Color dot, EventHandler click)
            {
                if (n <= 0) return;
                var item = new ToolStripMenuItem(text, DotImage(dot), click);
                _bellMenu.Items.Add(item);
            }
            var f = _counts;
            if (f != null)
            {
                line(Plural(f.Complaints.Overdue, "complaint past its time limit", "complaints past their time limit"), f.Complaints.Overdue, Tokens.ErrorLine, btnShortcut_Click_Overdue);
                line(Plural(f.ReadyToCall.Total, "customer to call: item back in stock", "customers to call: items back in stock"), f.ReadyToCall.Total, Tokens.Amber, btnShortcut_Click_Ready);
                line(Plural(f.Inquiries.Total, "inquiry to follow up", "inquiries to follow up"), f.Inquiries.Total, Tokens.LineStrong, btnShortcut_Click_Inquiries);
            }
            line(Plural(issues, "sync issue", "sync issues"), issues, Tokens.ErrorLine, (s2, e2) => OpenPanel(new SyncIssuesPanel()));
            if (_bellMenu.Items.Count == 1) _bellMenu.Items.Add(new ToolStripLabel("You're all caught up.") { ForeColor = Tokens.Muted });
            _bellMenu.Items.Add(new ToolStripSeparator());
            _bellMenu.Items.Add("Open Follow-ups", null, (s2, e2) => Open(Feature.FollowUps));
            NavShell.StyleMenu(_bellMenu, this);
            head.Font = UiTheme.Font(Tokens.BodyStrong, this);
            AlignLabels(_bellMenu);
            _bellMenu.MinimumSize = new Size(UiTheme.Px(this, 280), 0);
            _bellMenu.Show(btnBell, new Point(btnBell.Width - _bellMenu.GetPreferredSize(Size.Empty).Width, btnBell.Height + UiTheme.Px(this, 6)));
        }

        private void btnShortcut_Click_Overdue(object s, EventArgs e) => btnShortcut_Click(btnOverdue, e);
        private void btnShortcut_Click_Ready(object s, EventArgs e) => btnShortcut_Click(btnReadyToCall, e);
        private void btnShortcut_Click_Inquiries(object s, EventArgs e) => btnShortcut_Click(btnFollowUpInquiries, e);

        private static string Plural(int n, string one, string many) => $"{n:N0} {(n == 1 ? one : many)}";

        /// <summary>A small round dot for a menu line (the bell's lines).</summary>
        private Image DotImage(Color color)
        {
            var size = UiTheme.Px(this, 16);
            var bmp = new Bitmap(size, size);
            using (var g = Graphics.FromImage(bmp))
            using (var fill = new SolidBrush(color))
            {
                g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                var d = UiTheme.Px(this, 8);
                g.FillEllipse(fill, (size - d) / 2f, (size - d) / 2f, d, d);
            }
            return bmp;
        }

        /// <summary>A tile or Insights pill opens its screen.</summary>
        private void nav_Click(object sender, EventArgs e) => Open(_buttons.First(b => ReferenceEquals(b.Value, sender)).Key);

        // ---------------- search (Ctrl K) ----------------
        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (keyData == (Keys.Control | Keys.K)) { OpenCommandBar(); return true; }
            if (keyData == (Keys.Control | Keys.Z) && !(ActiveControl is TextBoxBase) && UndoToast.UndoCurrent()) return true;   // U3: undo a waiting one-click change
            return base.ProcessCmdKey(ref msg, keyData);
        }

        private void btnSearch_Click(object sender, EventArgs e) => OpenCommandBar();

        /// <summary>U2: the command bar, over the shell; it closes itself when it loses focus.</summary>
        private void OpenCommandBar()
        {
            if (Session.Role == Roles.SuperAdmin) return;
            var bar = new CommandBarForm(this, _sync.IsOffline);
            bar.Show(this);
        }

        /// <summary>The old sidebar search (hidden since U2): Enter searches Customers for the text; Esc clears.</summary>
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

        // ---------------- the avatar menu (U2: replaces the account card) ----------------
        private void btnUserMenu_Click(object sender, EventArgs e) => ShowUserMenu();

        /// <summary>Name, role and branch, the plan and how long it runs, then Change password and Sign out.</summary>
        private void BuildUserMenu()
        {
            _userMenu.Items.Clear();
            var platform = Session.Role == Roles.SuperAdmin;
            var name = new ToolStripLabel(Session.FullName);
            var role = new ToolStripLabel(platform ? "Super Admin" : $"{RoleName(Session.Role)}, {Session.BranchName}");
            _userMenu.Items.Add(name);
            _userMenu.Items.Add(role);
            if (!platform && !string.IsNullOrEmpty(Session.PlanCode))
            {
                var end = Session.SubscriptionEnd;
                var left = end == null ? "" : $", {Math.Max(0, (int)(end.Value.Date - DateTime.Today).TotalDays):N0} days left";
                _userMenu.Items.Add(new ToolStripLabel($"{PlanName(Session.PlanCode)} plan{left}"));
            }
            _userMenu.Items.Add(new ToolStripSeparator());
            _userMenu.Items.Add("Change password", null, (s, e) => ChangePassword());
            if (Features.MessagingReady) _userMenu.Items.Add(WindowsNotificationsItem());
            _userMenu.Items.Add("Sign out", null, (s, e) => SignOut());
            NavShell.StyleMenu(_userMenu, this);
            name.Font = UiTheme.Font(Tokens.BodyStrong, this);
            foreach (ToolStripItem i in _userMenu.Items) if (i is ToolStripLabel && i != name) i.ForeColor = Tokens.Muted;
            AlignLabels(_userMenu);
            _userMenu.MinimumSize = new Size(UiTheme.Px(this, 220), 0);
        }

        /// <summary>A menu's text lines (labels) start where its items' text starts, not a few pixels further in.</summary>
        private void AlignLabels(ToolStripDropDown menu)
        {
            foreach (var label in menu.Items.OfType<ToolStripLabel>())
                label.Margin = new Padding(-UiTheme.Px(this, 6), label.Margin.Top, label.Margin.Right, label.Margin.Bottom);
        }

        private void ShowUserMenu()
        {
            var w = _userMenu.GetPreferredSize(Size.Empty).Width;
            _userMenu.Show(lblAvatar, new Point(lblAvatar.Width - w, lblAvatar.Height + UiTheme.Px(this, 6)));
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
            _bellMenu.Dispose();
            StopMessaging();
            _session.SignOut();
            if (ReferenceEquals(Current, this)) Current = null;
            base.OnFormClosed(e);
        }


        private static string PlanName(string code) =>
            code == "BASIC" ? "Basic" : code == "STANDARD" ? "Standard" : code == "PREMIUM" ? "Premium" : code;

        public static string RoleName(string role) => role == Roles.AdminClient ? "Admin Client" : role;
    }
}
