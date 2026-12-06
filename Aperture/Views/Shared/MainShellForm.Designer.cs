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
            this.pnlSidebar = new System.Windows.Forms.Panel();
            this.picMark = new System.Windows.Forms.Panel();
            this.lblWordmark = new System.Windows.Forms.Label();
            this.lblStore = new System.Windows.Forms.Label();
            this.btnCollapse = new System.Windows.Forms.Button();
            this.txtNavSearch = new System.Windows.Forms.TextBox();
            this.tlpTiles = new System.Windows.Forms.TableLayoutPanel();
            this.lblShortcuts = new System.Windows.Forms.Label();
            this.flpShortcuts = new System.Windows.Forms.FlowLayoutPanel();
            this.btnOverdue = new System.Windows.Forms.Button();
            this.btnReadyToCall = new System.Windows.Forms.Button();
            this.btnFollowUpInquiries = new System.Windows.Forms.Button();
            this.lblInsights = new System.Windows.Forms.Label();
            this.flpInsights = new System.Windows.Forms.FlowLayoutPanel();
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
            this.flpShortcuts.SuspendLayout();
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
            this.pnlTopBar.Dock = System.Windows.Forms.DockStyle.Top;
            this.pnlTopBar.Location = new System.Drawing.Point(0, 0);
            this.pnlTopBar.Size = new System.Drawing.Size(1048, 44);
            this.pnlTopBar.Tag = "topbar";
            this.pnlTopBar.Name = "pnlTopBar";
            // 
            // lblCrumb
            // 
            this.lblCrumb.Location = new System.Drawing.Point(20, 13);
            this.lblCrumb.Size = new System.Drawing.Size(480, 18);
            this.lblCrumb.Tag = "crumb";
            this.lblCrumb.Text = "Home";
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
            // btnBell
            // 
            this.btnBell.Anchor = ((System.Windows.Forms.AnchorStyles)(System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right));
            this.btnBell.Location = new System.Drawing.Point(1004, 8);
            this.btnBell.Size = new System.Drawing.Size(28, 28);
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
            this.pnlSidebar.Controls.Add(this.btnCollapse);
            this.pnlSidebar.Controls.Add(this.txtNavSearch);
            this.pnlSidebar.Controls.Add(this.tlpTiles);
            this.pnlSidebar.Controls.Add(this.lblShortcuts);
            this.pnlSidebar.Controls.Add(this.flpShortcuts);
            this.pnlSidebar.Controls.Add(this.lblInsights);
            this.pnlSidebar.Controls.Add(this.flpInsights);
            this.pnlSidebar.Controls.Add(this.pnlPlan);
            this.pnlSidebar.Controls.Add(this.pnlUser);
            this.pnlSidebar.Dock = System.Windows.Forms.DockStyle.Left;
            this.pnlSidebar.Location = new System.Drawing.Point(0, 0);
            this.pnlSidebar.Size = new System.Drawing.Size(232, 760);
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
            // tlpTiles
            // 
            this.tlpTiles.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 50F));
            this.tlpTiles.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 50F));
            this.tlpTiles.ColumnCount = 2;
            this.tlpTiles.Location = new System.Drawing.Point(12, 104);
            this.tlpTiles.RowCount = 3;
            this.tlpTiles.Size = new System.Drawing.Size(208, 186);
            this.tlpTiles.Tag = "nav-tiles";
            this.tlpTiles.Name = "tlpTiles";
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
            this.flpInsights.FlowDirection = System.Windows.Forms.FlowDirection.TopDown;
            this.flpInsights.Location = new System.Drawing.Point(12, 442);
            this.flpInsights.Size = new System.Drawing.Size(208, 40);
            this.flpInsights.Tag = "nav-list";
            this.flpInsights.WrapContents = false;
            this.flpInsights.Name = "flpInsights";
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
            this.pnlUser.Controls.Add(this.lblAvatar);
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
            this.lblAvatar.Location = new System.Drawing.Point(10, 11);
            this.lblAvatar.Size = new System.Drawing.Size(28, 28);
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
            this.flpShortcuts.ResumeLayout(false);
            this.flpShortcuts.PerformLayout();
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
        private System.Windows.Forms.Button btnBell;
        private System.Windows.Forms.Panel pnlSidebar;
        private System.Windows.Forms.Panel picMark;
        private System.Windows.Forms.Label lblWordmark;
        private System.Windows.Forms.Label lblStore;
        private System.Windows.Forms.Button btnCollapse;
        private System.Windows.Forms.TextBox txtNavSearch;
        private System.Windows.Forms.TableLayoutPanel tlpTiles;
        private System.Windows.Forms.Label lblShortcuts;
        private System.Windows.Forms.FlowLayoutPanel flpShortcuts;
        private System.Windows.Forms.Button btnOverdue;
        private System.Windows.Forms.Button btnReadyToCall;
        private System.Windows.Forms.Button btnFollowUpInquiries;
        private System.Windows.Forms.Label lblInsights;
        private System.Windows.Forms.FlowLayoutPanel flpInsights;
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
