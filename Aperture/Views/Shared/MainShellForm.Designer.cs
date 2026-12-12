namespace Aperture_CRM.Views.Shared
{
    partial class MainShellForm
    {
        private System.ComponentModel.IContainer components = null;

        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        private void InitializeComponent()
        {
            this.pnlContent = new System.Windows.Forms.Panel();
            this.pnlTopBar = new System.Windows.Forms.Panel();
            this.lblCrumb = new System.Windows.Forms.Label();
            this.lblUpdated = new System.Windows.Forms.Label();
            this.lblSyncPill = new System.Windows.Forms.Label();
            this.lnkSyncIssues = new System.Windows.Forms.Label();
            this.btnBell = new System.Windows.Forms.Button();
            this.cboBranchSwitch = new System.Windows.Forms.ComboBox();
            this.lblBranchPill = new System.Windows.Forms.Label();
            this.btnSearch = new System.Windows.Forms.Button();
            this.pnlSidebar = new System.Windows.Forms.Panel();
            this.picMark = new System.Windows.Forms.Panel();
            this.lblWordmark = new System.Windows.Forms.Label();
            this.lblStore = new System.Windows.Forms.Label();
            this.btnCollapse = new System.Windows.Forms.Button();
            this.txtNavSearch = new System.Windows.Forms.TextBox();
            this.flpTiles = new System.Windows.Forms.FlowLayoutPanel();
            this.navHome = new System.Windows.Forms.Button();
            this.navFollowUps = new System.Windows.Forms.Button();
            this.navCustomers = new System.Windows.Forms.Button();
            this.navTransactions = new System.Windows.Forms.Button();
            this.navInteractions = new System.Windows.Forms.Button();
            this.navItemAvailability = new System.Windows.Forms.Button();
            this.navUsers = new System.Windows.Forms.Button();
            this.navStoreSettings = new System.Windows.Forms.Button();
            this.navPlatform = new System.Windows.Forms.Button();
            this.lblShortcuts = new System.Windows.Forms.Label();
            this.flpShortcuts = new System.Windows.Forms.FlowLayoutPanel();
            this.btnOverdue = new System.Windows.Forms.Button();
            this.btnReadyToCall = new System.Windows.Forms.Button();
            this.btnFollowUpInquiries = new System.Windows.Forms.Button();
            this.lblInsights = new System.Windows.Forms.Label();
            this.flpInsights = new System.Windows.Forms.FlowLayoutPanel();
            this.navBusinessIntelligence = new System.Windows.Forms.Button();
            this.navRetention = new System.Windows.Forms.Button();
            this.navReports = new System.Windows.Forms.Button();
            this.pnlPlan = new System.Windows.Forms.Panel();
            this.lblPlanName = new System.Windows.Forms.Label();
            this.lblPlanInfo = new System.Windows.Forms.Label();
            this.pnlPlanBar = new System.Windows.Forms.Panel();
            this.pnlUser = new System.Windows.Forms.Panel();
            this.lblAvatar = new System.Windows.Forms.Label();
            this.lblUserName = new System.Windows.Forms.Label();
            this.lblUserRole = new System.Windows.Forms.Label();
            this.btnUserMenu = new System.Windows.Forms.Button();
            this.pnlContent.SuspendLayout();
            this.pnlTopBar.SuspendLayout();
            this.pnlSidebar.SuspendLayout();
            this.flpTiles.SuspendLayout();
            this.flpShortcuts.SuspendLayout();
            this.flpInsights.SuspendLayout();
            this.pnlPlan.SuspendLayout();
            this.pnlUser.SuspendLayout();
            this.SuspendLayout();
            // 
            // pnlContent
            // 
            this.pnlContent.Controls.Add(this.pnlTopBar);
            this.pnlContent.Dock = System.Windows.Forms.DockStyle.Fill;
            this.pnlContent.Location = new System.Drawing.Point(232, 0);
            this.pnlContent.Size = new System.Drawing.Size(1048, 760);
            this.pnlContent.Name = "pnlContent";
            // 
            // pnlTopBar
            // 
            this.pnlTopBar.Controls.Add(this.lblCrumb);
            this.pnlTopBar.Controls.Add(this.lblUpdated);
            this.pnlTopBar.Controls.Add(this.lblSyncPill);
            this.pnlTopBar.Controls.Add(this.lnkSyncIssues);
            this.pnlTopBar.Controls.Add(this.btnBell);
            this.pnlTopBar.Controls.Add(this.btnSearch);
            this.pnlTopBar.Controls.Add(this.lblAvatar);
            this.pnlTopBar.Dock = System.Windows.Forms.DockStyle.Top;
            this.pnlTopBar.Location = new System.Drawing.Point(0, 0);
            this.pnlTopBar.Size = new System.Drawing.Size(1048, 56);
            this.pnlTopBar.Tag = "topbar";
            this.pnlTopBar.Name = "pnlTopBar";
            // 
            // lblCrumb
            // 
            this.lblCrumb.Location = new System.Drawing.Point(20, 13);
            this.lblCrumb.Size = new System.Drawing.Size(480, 18);
            this.lblCrumb.Tag = "crumb";
            this.lblCrumb.Text = "Home";
            this.lblCrumb.Visible = false;
            this.lblCrumb.Name = "lblCrumb";
            // 
            // lblUpdated
            // 
            this.lblUpdated.Anchor = ((System.Windows.Forms.AnchorStyles)(System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right));
            this.lblUpdated.Location = new System.Drawing.Point(846, 14);
            this.lblUpdated.Size = new System.Drawing.Size(150, 16);
            this.lblUpdated.Tag = "updated";
            this.lblUpdated.Text = "✓ Updated just now";
            this.lblUpdated.Name = "lblUpdated";
            // 
            // lblSyncPill
            // 
            this.lblSyncPill.Anchor = ((System.Windows.Forms.AnchorStyles)(System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right));
            this.lblSyncPill.Location = new System.Drawing.Point(690, 11);
            this.lblSyncPill.Size = new System.Drawing.Size(150, 22);
            this.lblSyncPill.Tag = "status-pill";
            this.lblSyncPill.Text = "";
            this.lblSyncPill.Name = "lblSyncPill";
            // 
            // lnkSyncIssues
            // 
            this.lnkSyncIssues.Anchor = ((System.Windows.Forms.AnchorStyles)(System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right));
            this.lnkSyncIssues.Location = new System.Drawing.Point(560, 14);
            this.lnkSyncIssues.Size = new System.Drawing.Size(120, 16);
            this.lnkSyncIssues.Tag = "sync-issues";
            this.lnkSyncIssues.Text = "";
            this.lnkSyncIssues.Name = "lnkSyncIssues";
            // 
            // cboBranchSwitch
            // 
            this.cboBranchSwitch.AccessibleName = "Branch shown";
            this.cboBranchSwitch.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cboBranchSwitch.Location = new System.Drawing.Point(48, 30);
            this.cboBranchSwitch.Size = new System.Drawing.Size(150, 25);
            this.cboBranchSwitch.Visible = false;
            this.cboBranchSwitch.Name = "cboBranchSwitch";
            this.cboBranchSwitch.SelectionChangeCommitted += new System.EventHandler(this.cboBranchSwitch_SelectionChangeCommitted);
            // 
            // lblBranchPill
            // 
            this.lblBranchPill.Location = new System.Drawing.Point(51, 33);
            this.lblBranchPill.Size = new System.Drawing.Size(150, 16);
            this.lblBranchPill.Tag = "subtitle";
            this.lblBranchPill.Text = "";
            this.lblBranchPill.Visible = false;
            this.lblBranchPill.Name = "lblBranchPill";
            this.lblBranchPill.Click += new System.EventHandler(this.lblBranchPill_Click);
            // 
            // btnSearch
            // 
            this.btnSearch.AccessibleName = "Search customers, OR numbers, items (Ctrl+K)";
            this.btnSearch.Location = new System.Drawing.Point(24, 11);
            this.btnSearch.Size = new System.Drawing.Size(420, 34);
            this.btnSearch.Tag = "top-search";
            this.btnSearch.Text = "Search customers, OR numbers, items";
            this.btnSearch.Name = "btnSearch";
            this.btnSearch.Click += new System.EventHandler(this.btnSearch_Click);
            // 
            // btnBell
            // 
            this.btnBell.Anchor = ((System.Windows.Forms.AnchorStyles)(System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right));
            this.btnBell.Location = new System.Drawing.Point(960, 11);
            this.btnBell.Size = new System.Drawing.Size(34, 34);
            this.btnBell.Tag = "bell";
            this.btnBell.Text = "";
            this.btnBell.Name = "btnBell";
            this.btnBell.Click += new System.EventHandler(this.btnBell_Click);
            // 
            // pnlSidebar
            // 
            this.pnlSidebar.Controls.Add(this.picMark);
            this.pnlSidebar.Controls.Add(this.lblWordmark);
            this.pnlSidebar.Controls.Add(this.lblStore);
            this.pnlSidebar.Controls.Add(this.cboBranchSwitch);
            this.pnlSidebar.Controls.Add(this.lblBranchPill);
            this.pnlSidebar.Controls.Add(this.btnCollapse);
            this.pnlSidebar.Controls.Add(this.txtNavSearch);
            this.pnlSidebar.Controls.Add(this.flpTiles);
            this.pnlSidebar.Controls.Add(this.lblShortcuts);
            this.pnlSidebar.Controls.Add(this.flpShortcuts);
            this.pnlSidebar.Controls.Add(this.lblInsights);
            this.pnlSidebar.Controls.Add(this.flpInsights);
            this.pnlSidebar.Controls.Add(this.pnlPlan);
            this.pnlSidebar.Controls.Add(this.pnlUser);
            this.pnlSidebar.Dock = System.Windows.Forms.DockStyle.Left;
            this.pnlSidebar.Location = new System.Drawing.Point(0, 0);
            this.pnlSidebar.Size = new System.Drawing.Size(200, 760);
            this.pnlSidebar.Tag = "sidebar";
            this.pnlSidebar.Name = "pnlSidebar";
            // 
            // picMark
            // 
            this.picMark.Location = new System.Drawing.Point(14, 16);
            this.picMark.Size = new System.Drawing.Size(28, 28);
            this.picMark.Tag = "mark";
            this.picMark.Name = "picMark";
            // 
            // lblWordmark
            // 
            this.lblWordmark.AutoSize = true;
            this.lblWordmark.Location = new System.Drawing.Point(50, 12);
            this.lblWordmark.Size = new System.Drawing.Size(56, 17);
            this.lblWordmark.Tag = "wordmark";
            this.lblWordmark.Text = "aperture";
            this.lblWordmark.Name = "lblWordmark";
            // 
            // lblStore
            // 
            this.lblStore.Location = new System.Drawing.Point(51, 31);
            this.lblStore.Size = new System.Drawing.Size(136, 16);
            this.lblStore.Tag = "subtitle";
            this.lblStore.Text = "Store";
            this.lblStore.AutoEllipsis = true;
            this.lblStore.Name = "lblStore";
            // 
            // btnCollapse
            // 
            this.btnCollapse.Location = new System.Drawing.Point(194, 18);
            this.btnCollapse.Size = new System.Drawing.Size(26, 26);
            this.btnCollapse.Tag = "collapse";
            this.btnCollapse.Text = "";
            this.btnCollapse.Name = "btnCollapse";
            this.btnCollapse.Click += new System.EventHandler(this.btnCollapse_Click);
            // 
            // txtNavSearch
            // 
            this.txtNavSearch.AccessibleDescription = "Search";
            this.txtNavSearch.Location = new System.Drawing.Point(42, 66);
            this.txtNavSearch.Size = new System.Drawing.Size(116, 25);
            this.txtNavSearch.Tag = "nav-search";
            this.txtNavSearch.Name = "txtNavSearch";
            this.txtNavSearch.KeyDown += new System.Windows.Forms.KeyEventHandler(this.txtNavSearch_KeyDown);
            // 
            // flpTiles
            // 
            this.flpTiles.Controls.Add(this.navHome);
            this.flpTiles.Controls.Add(this.navFollowUps);
            this.flpTiles.Controls.Add(this.navCustomers);
            this.flpTiles.Controls.Add(this.navTransactions);
            this.flpTiles.Controls.Add(this.navInteractions);
            this.flpTiles.Controls.Add(this.navItemAvailability);
            this.flpTiles.Controls.Add(this.navUsers);
            this.flpTiles.Controls.Add(this.navStoreSettings);
            this.flpTiles.Controls.Add(this.navPlatform);
            this.flpTiles.Location = new System.Drawing.Point(12, 104);
            this.flpTiles.Size = new System.Drawing.Size(208, 186);
            this.flpTiles.Tag = "nav-tiles";
            this.flpTiles.Name = "flpTiles";
            // 
            // navHome
            // 
            this.navHome.Size = new System.Drawing.Size(208, 34);
            this.navHome.Tag = "nav-row";
            this.navHome.Text = "Home";
            this.navHome.Margin = new System.Windows.Forms.Padding(0, 0, 6, 6);
            this.navHome.Name = "navHome";
            this.navHome.Click += new System.EventHandler(this.nav_Click);
            // 
            // navFollowUps
            // 
            this.navFollowUps.Size = new System.Drawing.Size(208, 34);
            this.navFollowUps.Tag = "nav-row";
            this.navFollowUps.Text = "Follow-ups";
            this.navFollowUps.Margin = new System.Windows.Forms.Padding(0, 0, 0, 6);
            this.navFollowUps.Name = "navFollowUps";
            this.navFollowUps.Click += new System.EventHandler(this.nav_Click);
            // 
            // navCustomers
            // 
            this.navCustomers.Size = new System.Drawing.Size(208, 34);
            this.navCustomers.Tag = "nav-row";
            this.navCustomers.Text = "Customers";
            this.navCustomers.Margin = new System.Windows.Forms.Padding(0, 0, 6, 6);
            this.navCustomers.Name = "navCustomers";
            this.navCustomers.Click += new System.EventHandler(this.nav_Click);
            // 
            // navTransactions
            // 
            this.navTransactions.Size = new System.Drawing.Size(208, 34);
            this.navTransactions.Tag = "nav-row";
            this.navTransactions.Text = "Sales";
            this.navTransactions.Margin = new System.Windows.Forms.Padding(0, 0, 0, 6);
            this.navTransactions.Name = "navTransactions";
            this.navTransactions.Click += new System.EventHandler(this.nav_Click);
            // 
            // navInteractions
            // 
            this.navInteractions.Size = new System.Drawing.Size(208, 34);
            this.navInteractions.Tag = "nav-row";
            this.navInteractions.Text = "Interactions";
            this.navInteractions.Margin = new System.Windows.Forms.Padding(0, 0, 6, 6);
            this.navInteractions.Name = "navInteractions";
            this.navInteractions.Click += new System.EventHandler(this.nav_Click);
            // 
            // navItemAvailability
            // 
            this.navItemAvailability.Size = new System.Drawing.Size(208, 34);
            this.navItemAvailability.Tag = "nav-row";
            this.navItemAvailability.Text = "Stock";
            this.navItemAvailability.Margin = new System.Windows.Forms.Padding(0, 0, 0, 6);
            this.navItemAvailability.Name = "navItemAvailability";
            this.navItemAvailability.Click += new System.EventHandler(this.nav_Click);
            // 
            // navUsers
            // 
            this.navUsers.Size = new System.Drawing.Size(208, 34);
            this.navUsers.Tag = "nav-row";
            this.navUsers.Text = "Users";
            this.navUsers.Margin = new System.Windows.Forms.Padding(0, 0, 6, 6);
            this.navUsers.Name = "navUsers";
            this.navUsers.Click += new System.EventHandler(this.nav_Click);
            // 
            // navStoreSettings
            // 
            this.navStoreSettings.Size = new System.Drawing.Size(208, 34);
            this.navStoreSettings.Tag = "nav-row";
            this.navStoreSettings.Text = "Store settings";
            this.navStoreSettings.Margin = new System.Windows.Forms.Padding(0, 0, 0, 6);
            this.navStoreSettings.Name = "navStoreSettings";
            this.navStoreSettings.Click += new System.EventHandler(this.nav_Click);
            // 
            // navPlatform
            // 
            this.navPlatform.Size = new System.Drawing.Size(208, 34);
            this.navPlatform.Tag = "nav-row";
            this.navPlatform.Text = "Platform";
            this.navPlatform.Margin = new System.Windows.Forms.Padding(0, 0, 6, 6);
            this.navPlatform.Name = "navPlatform";
            this.navPlatform.Click += new System.EventHandler(this.nav_Click);
            // 
            // lblShortcuts
            // 
            this.lblShortcuts.AutoSize = true;
            this.lblShortcuts.Location = new System.Drawing.Point(18, 302);
            this.lblShortcuts.Size = new System.Drawing.Size(63, 17);
            this.lblShortcuts.Tag = "nav-heading";
            this.lblShortcuts.Text = "Shortcuts";
            this.lblShortcuts.Name = "lblShortcuts";
            // 
            // flpShortcuts
            // 
            this.flpShortcuts.Controls.Add(this.btnOverdue);
            this.flpShortcuts.Controls.Add(this.btnReadyToCall);
            this.flpShortcuts.Controls.Add(this.btnFollowUpInquiries);
            this.flpShortcuts.FlowDirection = System.Windows.Forms.FlowDirection.TopDown;
            this.flpShortcuts.Location = new System.Drawing.Point(12, 322);
            this.flpShortcuts.Size = new System.Drawing.Size(208, 90);
            this.flpShortcuts.Tag = "nav-list";
            this.flpShortcuts.WrapContents = false;
            this.flpShortcuts.Name = "flpShortcuts";
            // 
            // btnOverdue
            // 
            this.btnOverdue.Size = new System.Drawing.Size(208, 28);
            this.btnOverdue.Tag = "nav-shortcut";
            this.btnOverdue.Text = "Overdue complaints";
            this.btnOverdue.Margin = new System.Windows.Forms.Padding(0);
            this.btnOverdue.Name = "btnOverdue";
            this.btnOverdue.Click += new System.EventHandler(this.btnShortcut_Click);
            // 
            // btnReadyToCall
            // 
            this.btnReadyToCall.Size = new System.Drawing.Size(208, 28);
            this.btnReadyToCall.Tag = "nav-shortcut";
            this.btnReadyToCall.Text = "Ready to call";
            this.btnReadyToCall.Margin = new System.Windows.Forms.Padding(0);
            this.btnReadyToCall.Name = "btnReadyToCall";
            this.btnReadyToCall.Click += new System.EventHandler(this.btnShortcut_Click);
            // 
            // btnFollowUpInquiries
            // 
            this.btnFollowUpInquiries.Size = new System.Drawing.Size(208, 28);
            this.btnFollowUpInquiries.Tag = "nav-shortcut";
            this.btnFollowUpInquiries.Text = "Inquiries to follow up";
            this.btnFollowUpInquiries.Margin = new System.Windows.Forms.Padding(0);
            this.btnFollowUpInquiries.Name = "btnFollowUpInquiries";
            this.btnFollowUpInquiries.Click += new System.EventHandler(this.btnShortcut_Click);
            // 
            // lblInsights
            // 
            this.lblInsights.AutoSize = true;
            this.lblInsights.Location = new System.Drawing.Point(18, 422);
            this.lblInsights.Size = new System.Drawing.Size(56, 17);
            this.lblInsights.Tag = "nav-heading";
            this.lblInsights.Text = "Insights";
            this.lblInsights.Name = "lblInsights";
            // 
            // flpInsights
            // 
            this.flpInsights.Controls.Add(this.navBusinessIntelligence);
            this.flpInsights.Controls.Add(this.navRetention);
            this.flpInsights.Controls.Add(this.navReports);
            this.flpInsights.FlowDirection = System.Windows.Forms.FlowDirection.TopDown;
            this.flpInsights.Location = new System.Drawing.Point(12, 442);
            this.flpInsights.Size = new System.Drawing.Size(208, 40);
            this.flpInsights.Tag = "nav-list";
            this.flpInsights.WrapContents = false;
            this.flpInsights.Name = "flpInsights";
            // 
            // navBusinessIntelligence
            // 
            this.navBusinessIntelligence.Size = new System.Drawing.Size(208, 34);
            this.navBusinessIntelligence.Tag = "nav-row";
            this.navBusinessIntelligence.Text = "Dashboard";
            this.navBusinessIntelligence.Margin = new System.Windows.Forms.Padding(0, 0, 0, 4);
            this.navBusinessIntelligence.Name = "navBusinessIntelligence";
            this.navBusinessIntelligence.Click += new System.EventHandler(this.nav_Click);
            // 
            // navRetention
            // 
            this.navRetention.Size = new System.Drawing.Size(208, 34);
            this.navRetention.Tag = "nav-row";
            this.navRetention.Text = "Retention";
            this.navRetention.Margin = new System.Windows.Forms.Padding(0, 0, 0, 4);
            this.navRetention.Name = "navRetention";
            this.navRetention.Click += new System.EventHandler(this.nav_Click);
            // 
            // navReports
            // 
            this.navReports.Size = new System.Drawing.Size(208, 34);
            this.navReports.Tag = "nav-row";
            this.navReports.Text = "Reports";
            this.navReports.Margin = new System.Windows.Forms.Padding(0, 0, 0, 4);
            this.navReports.Name = "navReports";
            this.navReports.Click += new System.EventHandler(this.nav_Click);
            // 
            // pnlPlan
            // 
            this.pnlPlan.Controls.Add(this.lblPlanName);
            this.pnlPlan.Controls.Add(this.lblPlanInfo);
            this.pnlPlan.Controls.Add(this.pnlPlanBar);
            this.pnlPlan.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left) | System.Windows.Forms.AnchorStyles.Right));
            this.pnlPlan.Location = new System.Drawing.Point(12, 624);
            this.pnlPlan.Size = new System.Drawing.Size(208, 62);
            this.pnlPlan.Tag = "plan-card";
            this.pnlPlan.Name = "pnlPlan";
            // 
            // lblPlanName
            // 
            this.lblPlanName.AutoSize = true;
            this.lblPlanName.Location = new System.Drawing.Point(11, 9);
            this.lblPlanName.Size = new System.Drawing.Size(70, 17);
            this.lblPlanName.Tag = "field";
            this.lblPlanName.Text = "Basic plan";
            this.lblPlanName.Name = "lblPlanName";
            // 
            // lblPlanInfo
            // 
            this.lblPlanInfo.Location = new System.Drawing.Point(11, 27);
            this.lblPlanInfo.Size = new System.Drawing.Size(186, 16);
            this.lblPlanInfo.Tag = "subtitle";
            this.lblPlanInfo.Text = "Renews";
            this.lblPlanInfo.AutoEllipsis = true;
            this.lblPlanInfo.Name = "lblPlanInfo";
            // 
            // pnlPlanBar
            // 
            this.pnlPlanBar.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left) | System.Windows.Forms.AnchorStyles.Right));
            this.pnlPlanBar.Location = new System.Drawing.Point(11, 48);
            this.pnlPlanBar.Size = new System.Drawing.Size(186, 5);
            this.pnlPlanBar.Tag = "plan-bar";
            this.pnlPlanBar.Name = "pnlPlanBar";
            // 
            // pnlUser
            // 
            this.pnlUser.Controls.Add(this.lblUserName);
            this.pnlUser.Controls.Add(this.lblUserRole);
            this.pnlUser.Controls.Add(this.btnUserMenu);
            this.pnlUser.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left) | System.Windows.Forms.AnchorStyles.Right));
            this.pnlUser.Location = new System.Drawing.Point(12, 698);
            this.pnlUser.Size = new System.Drawing.Size(208, 50);
            this.pnlUser.Tag = "user-card";
            this.pnlUser.Name = "pnlUser";
            // 
            // lblAvatar
            // 
            this.lblAvatar.AccessibleName = "Account menu";
            this.lblAvatar.Anchor = ((System.Windows.Forms.AnchorStyles)(System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right));
            this.lblAvatar.Location = new System.Drawing.Point(1002, 11);
            this.lblAvatar.Size = new System.Drawing.Size(34, 34);
            this.lblAvatar.Tag = "avatar";
            this.lblAvatar.Text = "";
            this.lblAvatar.Name = "lblAvatar";
            // 
            // lblUserName
            // 
            this.lblUserName.Location = new System.Drawing.Point(46, 8);
            this.lblUserName.Size = new System.Drawing.Size(124, 17);
            this.lblUserName.Tag = "field";
            this.lblUserName.Text = "Name";
            this.lblUserName.AutoEllipsis = true;
            this.lblUserName.Name = "lblUserName";
            // 
            // lblUserRole
            // 
            this.lblUserRole.Location = new System.Drawing.Point(46, 26);
            this.lblUserRole.Size = new System.Drawing.Size(124, 15);
            this.lblUserRole.Tag = "subtitle";
            this.lblUserRole.Text = "Role";
            this.lblUserRole.AutoEllipsis = true;
            this.lblUserRole.Name = "lblUserRole";
            // 
            // btnUserMenu
            // 
            this.btnUserMenu.Anchor = ((System.Windows.Forms.AnchorStyles)(System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right));
            this.btnUserMenu.Location = new System.Drawing.Point(176, 13);
            this.btnUserMenu.Size = new System.Drawing.Size(24, 24);
            this.btnUserMenu.Tag = "user-menu";
            this.btnUserMenu.Text = "";
            this.btnUserMenu.Name = "btnUserMenu";
            this.btnUserMenu.Click += new System.EventHandler(this.btnUserMenu_Click);
            // 
            // MainShellForm
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(96F, 96F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi;
            this.ClientSize = new System.Drawing.Size(1280, 760);
            this.MinimumSize = new System.Drawing.Size(1100, 700);
            this.Name = "MainShellForm";
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
            this.Text = "Aperture CRM";
            this.WindowState = System.Windows.Forms.FormWindowState.Maximized;
            this.Controls.Add(this.pnlContent);
            this.Controls.Add(this.pnlSidebar);
            this.pnlContent.ResumeLayout(false);
            this.pnlContent.PerformLayout();
            this.pnlTopBar.ResumeLayout(false);
            this.pnlTopBar.PerformLayout();
            this.pnlSidebar.ResumeLayout(false);
            this.pnlSidebar.PerformLayout();
            this.flpTiles.ResumeLayout(false);
            this.flpShortcuts.ResumeLayout(false);
            this.flpShortcuts.PerformLayout();
            this.flpInsights.ResumeLayout(false);
            this.pnlPlan.ResumeLayout(false);
            this.pnlPlan.PerformLayout();
            this.pnlUser.ResumeLayout(false);
            this.pnlUser.PerformLayout();
            this.ResumeLayout(false);
            this.PerformLayout();
        }

        #endregion

        private System.Windows.Forms.Panel pnlContent;
        private System.Windows.Forms.Panel pnlTopBar;
        private System.Windows.Forms.Label lblCrumb;
        private System.Windows.Forms.Label lblUpdated;
        private System.Windows.Forms.Label lblSyncPill;
        private System.Windows.Forms.Label lnkSyncIssues;
        private System.Windows.Forms.ComboBox cboBranchSwitch;
        private System.Windows.Forms.Label lblBranchPill;
        private System.Windows.Forms.Button btnBell;
        private System.Windows.Forms.Button btnSearch;
        private System.Windows.Forms.Panel pnlSidebar;
        private System.Windows.Forms.Panel picMark;
        private System.Windows.Forms.Label lblWordmark;
        private System.Windows.Forms.Label lblStore;
        private System.Windows.Forms.Button btnCollapse;
        private System.Windows.Forms.TextBox txtNavSearch;
        private System.Windows.Forms.FlowLayoutPanel flpTiles;
        private System.Windows.Forms.Button navHome;
        private System.Windows.Forms.Button navFollowUps;
        private System.Windows.Forms.Button navCustomers;
        private System.Windows.Forms.Button navTransactions;
        private System.Windows.Forms.Button navInteractions;
        private System.Windows.Forms.Button navItemAvailability;
        private System.Windows.Forms.Button navUsers;
        private System.Windows.Forms.Button navStoreSettings;
        private System.Windows.Forms.Button navPlatform;
        private System.Windows.Forms.Label lblShortcuts;
        private System.Windows.Forms.FlowLayoutPanel flpShortcuts;
        private System.Windows.Forms.Button btnOverdue;
        private System.Windows.Forms.Button btnReadyToCall;
        private System.Windows.Forms.Button btnFollowUpInquiries;
        private System.Windows.Forms.Label lblInsights;
        private System.Windows.Forms.FlowLayoutPanel flpInsights;
        private System.Windows.Forms.Button navBusinessIntelligence;
        private System.Windows.Forms.Button navRetention;
        private System.Windows.Forms.Button navReports;
        private System.Windows.Forms.Panel pnlPlan;
        private System.Windows.Forms.Label lblPlanName;
        private System.Windows.Forms.Label lblPlanInfo;
        private System.Windows.Forms.Panel pnlPlanBar;
        private System.Windows.Forms.Panel pnlUser;
        private System.Windows.Forms.Label lblAvatar;
        private System.Windows.Forms.Label lblUserName;
        private System.Windows.Forms.Label lblUserRole;
        private System.Windows.Forms.Button btnUserMenu;
    }
}
