namespace Aperture_CRM.Views.Shared
{
    partial class FollowUpsView
    {
        #region Component Designer generated code

        private void InitializeComponent()
        {
            this.pnlStack = new System.Windows.Forms.Panel();
            this.pnlTools = new System.Windows.Forms.Panel();
            this.flpScope = new Aperture_CRM.Views.Shared.Components.ChipGroup();
            this.rbMine = new System.Windows.Forms.RadioButton();
            this.rbEveryone = new System.Windows.Forms.RadioButton();
            this.lblToDo = new System.Windows.Forms.Label();
            this.pnlComplaints = new System.Windows.Forms.Panel();
            this.lblComplaintsTitle = new System.Windows.Forms.Label();
            this.lblComplaintsCount = new System.Windows.Forms.Label();
            this.lblComplaintsHelp = new System.Windows.Forms.Label();
            this.dgvComplaints = new System.Windows.Forms.DataGridView();
            this.lblComplaintsFoot = new System.Windows.Forms.Label();
            this.pnlReady = new System.Windows.Forms.Panel();
            this.lblReadyTitle = new System.Windows.Forms.Label();
            this.lblReadyCount = new System.Windows.Forms.Label();
            this.lblReadyHelp = new System.Windows.Forms.Label();
            this.dgvReady = new System.Windows.Forms.DataGridView();
            this.lblReadyFoot = new System.Windows.Forms.Label();
            this.pnlInquiries = new System.Windows.Forms.Panel();
            this.lblInquiriesTitle = new System.Windows.Forms.Label();
            this.lblInquiriesCount = new System.Windows.Forms.Label();
            this.lblInquiriesHelp = new System.Windows.Forms.Label();
            this.dgvInquiries = new System.Windows.Forms.DataGridView();
            this.lblInquiriesFoot = new System.Windows.Forms.Label();
            this.pnlRetention = new System.Windows.Forms.Panel();
            this.lblRetentionTitle = new System.Windows.Forms.Label();
            this.lblRetentionCount = new System.Windows.Forms.Label();
            this.lblRetentionHelp = new System.Windows.Forms.Label();
            this.dgvRetention = new System.Windows.Forms.DataGridView();
            this.lblRetentionFoot = new System.Windows.Forms.Label();
            ((System.ComponentModel.ISupportInitialize)(this.dgvComplaints)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.dgvReady)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.dgvInquiries)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.dgvRetention)).BeginInit();
            this.pnlStack.SuspendLayout();
            this.pnlTools.SuspendLayout();
            this.flpScope.SuspendLayout();
            this.pnlComplaints.SuspendLayout();
            this.pnlReady.SuspendLayout();
            this.pnlInquiries.SuspendLayout();
            this.pnlRetention.SuspendLayout();
            this.SuspendLayout();
            // 
            // pnlStack
            // 
            this.pnlStack.Controls.Add(this.pnlComplaints);
            this.pnlStack.Controls.Add(this.pnlReady);
            this.pnlStack.Controls.Add(this.pnlInquiries);
            this.pnlStack.Controls.Add(this.pnlRetention);
            this.pnlStack.AutoScroll = true;
            this.pnlStack.Dock = System.Windows.Forms.DockStyle.Fill;
            this.pnlStack.Location = new System.Drawing.Point(20, 122);
            this.pnlStack.Size = new System.Drawing.Size(860, 458);
            this.pnlStack.Name = "pnlStack";
            // 
            // pnlTools
            // 
            this.pnlTools.Controls.Add(this.flpScope);
            this.pnlTools.Controls.Add(this.lblToDo);
            this.pnlTools.Dock = System.Windows.Forms.DockStyle.Top;
            this.pnlTools.Location = new System.Drawing.Point(20, 76);
            this.pnlTools.Size = new System.Drawing.Size(860, 46);
            this.pnlTools.Name = "pnlTools";
            // 
            // flpScope
            // 
            this.flpScope.Controls.Add(this.rbMine);
            this.flpScope.Controls.Add(this.rbEveryone);
            this.flpScope.Location = new System.Drawing.Point(8, 6);
            this.flpScope.Size = new System.Drawing.Size(270, 36);
            this.flpScope.Tag = "segmented";
            this.flpScope.WrapContents = false;
            this.flpScope.Name = "flpScope";
            // 
            // rbMine
            // 
            this.rbMine.Size = new System.Drawing.Size(128, 30);
            this.rbMine.Text = "My items only";
            this.rbMine.Name = "rbMine";
            this.rbMine.CheckedChanged += new System.EventHandler(this.rbScope_CheckedChanged);
            // 
            // rbEveryone
            // 
            this.rbEveryone.Size = new System.Drawing.Size(128, 30);
            this.rbEveryone.Text = "Everyone";
            this.rbEveryone.Name = "rbEveryone";
            this.rbEveryone.CheckedChanged += new System.EventHandler(this.rbScope_CheckedChanged);
            // 
            // lblToDo
            // 
            this.lblToDo.Location = new System.Drawing.Point(296, 14);
            this.lblToDo.Size = new System.Drawing.Size(420, 17);
            this.lblToDo.Tag = "hint";
            this.lblToDo.Text = "";
            this.lblToDo.Name = "lblToDo";
            // 
            // pnlComplaints
            // 
            this.pnlComplaints.Controls.Add(this.lblComplaintsTitle);
            this.pnlComplaints.Controls.Add(this.lblComplaintsCount);
            this.pnlComplaints.Controls.Add(this.lblComplaintsHelp);
            this.pnlComplaints.Controls.Add(this.dgvComplaints);
            this.pnlComplaints.Controls.Add(this.lblComplaintsFoot);
            this.pnlComplaints.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left) | System.Windows.Forms.AnchorStyles.Right));
            this.pnlComplaints.Location = new System.Drawing.Point(0, 0);
            this.pnlComplaints.Size = new System.Drawing.Size(860, 200);
            this.pnlComplaints.Tag = "card";
            this.pnlComplaints.Name = "pnlComplaints";
            // 
            // lblComplaintsTitle
            // 
            this.lblComplaintsTitle.AutoSize = true;
            this.lblComplaintsTitle.Location = new System.Drawing.Point(16, 14);
            this.lblComplaintsTitle.Size = new System.Drawing.Size(147, 17);
            this.lblComplaintsTitle.Tag = "card-title";
            this.lblComplaintsTitle.Text = "Complaints to resolve";
            this.lblComplaintsTitle.Name = "lblComplaintsTitle";
            // 
            // lblComplaintsCount
            // 
            this.lblComplaintsCount.Location = new System.Drawing.Point(190, 15);
            this.lblComplaintsCount.Size = new System.Drawing.Size(30, 18);
            this.lblComplaintsCount.Tag = "count-chip";
            this.lblComplaintsCount.Text = "";
            this.lblComplaintsCount.Name = "lblComplaintsCount";
            // 
            // lblComplaintsHelp
            // 
            this.lblComplaintsHelp.Location = new System.Drawing.Point(240, 16);
            this.lblComplaintsHelp.Size = new System.Drawing.Size(360, 17);
            this.lblComplaintsHelp.Tag = "hint";
            this.lblComplaintsHelp.Text = "";
            this.lblComplaintsHelp.Name = "lblComplaintsHelp";
            // 
            // dgvComplaints
            // 
            this.dgvComplaints.AccessibleDescription = "Nothing here.";
            this.dgvComplaints.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left) | System.Windows.Forms.AnchorStyles.Right));
            this.dgvComplaints.Location = new System.Drawing.Point(12, 44);
            this.dgvComplaints.Size = new System.Drawing.Size(836, 120);
            this.dgvComplaints.Name = "dgvComplaints";
            this.dgvComplaints.CellClick += new System.Windows.Forms.DataGridViewCellEventHandler(this.dgvGroup_CellClick);
            // 
            // lblComplaintsFoot
            // 
            this.lblComplaintsFoot.Location = new System.Drawing.Point(16, 174);
            this.lblComplaintsFoot.Size = new System.Drawing.Size(600, 17);
            this.lblComplaintsFoot.Tag = "hint";
            this.lblComplaintsFoot.Text = "";
            this.lblComplaintsFoot.Name = "lblComplaintsFoot";
            // 
            // pnlReady
            // 
            this.pnlReady.Controls.Add(this.lblReadyTitle);
            this.pnlReady.Controls.Add(this.lblReadyCount);
            this.pnlReady.Controls.Add(this.lblReadyHelp);
            this.pnlReady.Controls.Add(this.dgvReady);
            this.pnlReady.Controls.Add(this.lblReadyFoot);
            this.pnlReady.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left) | System.Windows.Forms.AnchorStyles.Right));
            this.pnlReady.Location = new System.Drawing.Point(0, 212);
            this.pnlReady.Size = new System.Drawing.Size(860, 200);
            this.pnlReady.Tag = "card";
            this.pnlReady.Name = "pnlReady";
            // 
            // lblReadyTitle
            // 
            this.lblReadyTitle.AutoSize = true;
            this.lblReadyTitle.Location = new System.Drawing.Point(16, 14);
            this.lblReadyTitle.Size = new System.Drawing.Size(91, 17);
            this.lblReadyTitle.Tag = "card-title";
            this.lblReadyTitle.Text = "Ready to call";
            this.lblReadyTitle.Name = "lblReadyTitle";
            // 
            // lblReadyCount
            // 
            this.lblReadyCount.Location = new System.Drawing.Point(190, 15);
            this.lblReadyCount.Size = new System.Drawing.Size(30, 18);
            this.lblReadyCount.Tag = "count-chip";
            this.lblReadyCount.Text = "";
            this.lblReadyCount.Name = "lblReadyCount";
            // 
            // lblReadyHelp
            // 
            this.lblReadyHelp.Location = new System.Drawing.Point(240, 16);
            this.lblReadyHelp.Size = new System.Drawing.Size(360, 17);
            this.lblReadyHelp.Tag = "hint";
            this.lblReadyHelp.Text = "These items are back in stock";
            this.lblReadyHelp.Name = "lblReadyHelp";
            // 
            // dgvReady
            // 
            this.dgvReady.AccessibleDescription = "Nothing here.";
            this.dgvReady.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left) | System.Windows.Forms.AnchorStyles.Right));
            this.dgvReady.Location = new System.Drawing.Point(12, 44);
            this.dgvReady.Size = new System.Drawing.Size(836, 120);
            this.dgvReady.Name = "dgvReady";
            this.dgvReady.CellClick += new System.Windows.Forms.DataGridViewCellEventHandler(this.dgvGroup_CellClick);
            // 
            // lblReadyFoot
            // 
            this.lblReadyFoot.Location = new System.Drawing.Point(16, 174);
            this.lblReadyFoot.Size = new System.Drawing.Size(600, 17);
            this.lblReadyFoot.Tag = "hint";
            this.lblReadyFoot.Text = "";
            this.lblReadyFoot.Name = "lblReadyFoot";
            // 
            // pnlInquiries
            // 
            this.pnlInquiries.Controls.Add(this.lblInquiriesTitle);
            this.pnlInquiries.Controls.Add(this.lblInquiriesCount);
            this.pnlInquiries.Controls.Add(this.lblInquiriesHelp);
            this.pnlInquiries.Controls.Add(this.dgvInquiries);
            this.pnlInquiries.Controls.Add(this.lblInquiriesFoot);
            this.pnlInquiries.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left) | System.Windows.Forms.AnchorStyles.Right));
            this.pnlInquiries.Location = new System.Drawing.Point(0, 424);
            this.pnlInquiries.Size = new System.Drawing.Size(860, 200);
            this.pnlInquiries.Tag = "card";
            this.pnlInquiries.Name = "pnlInquiries";
            // 
            // lblInquiriesTitle
            // 
            this.lblInquiriesTitle.AutoSize = true;
            this.lblInquiriesTitle.Location = new System.Drawing.Point(16, 14);
            this.lblInquiriesTitle.Size = new System.Drawing.Size(154, 17);
            this.lblInquiriesTitle.Tag = "card-title";
            this.lblInquiriesTitle.Text = "Inquiries to follow up";
            this.lblInquiriesTitle.Name = "lblInquiriesTitle";
            // 
            // lblInquiriesCount
            // 
            this.lblInquiriesCount.Location = new System.Drawing.Point(190, 15);
            this.lblInquiriesCount.Size = new System.Drawing.Size(30, 18);
            this.lblInquiriesCount.Tag = "count-chip";
            this.lblInquiriesCount.Text = "";
            this.lblInquiriesCount.Name = "lblInquiriesCount";
            // 
            // lblInquiriesHelp
            // 
            this.lblInquiriesHelp.Location = new System.Drawing.Point(240, 16);
            this.lblInquiriesHelp.Size = new System.Drawing.Size(360, 17);
            this.lblInquiriesHelp.Tag = "hint";
            this.lblInquiriesHelp.Text = "Still open after 3 days";
            this.lblInquiriesHelp.Name = "lblInquiriesHelp";
            // 
            // dgvInquiries
            // 
            this.dgvInquiries.AccessibleDescription = "Nothing here.";
            this.dgvInquiries.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left) | System.Windows.Forms.AnchorStyles.Right));
            this.dgvInquiries.Location = new System.Drawing.Point(12, 44);
            this.dgvInquiries.Size = new System.Drawing.Size(836, 120);
            this.dgvInquiries.Name = "dgvInquiries";
            this.dgvInquiries.CellClick += new System.Windows.Forms.DataGridViewCellEventHandler(this.dgvGroup_CellClick);
            // 
            // lblInquiriesFoot
            // 
            this.lblInquiriesFoot.Location = new System.Drawing.Point(16, 174);
            this.lblInquiriesFoot.Size = new System.Drawing.Size(600, 17);
            this.lblInquiriesFoot.Tag = "hint";
            this.lblInquiriesFoot.Text = "";
            this.lblInquiriesFoot.Name = "lblInquiriesFoot";
            // 
            // pnlRetention
            // 
            this.pnlRetention.Controls.Add(this.lblRetentionTitle);
            this.pnlRetention.Controls.Add(this.lblRetentionCount);
            this.pnlRetention.Controls.Add(this.lblRetentionHelp);
            this.pnlRetention.Controls.Add(this.dgvRetention);
            this.pnlRetention.Controls.Add(this.lblRetentionFoot);
            this.pnlRetention.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left) | System.Windows.Forms.AnchorStyles.Right));
            this.pnlRetention.Location = new System.Drawing.Point(0, 636);
            this.pnlRetention.Size = new System.Drawing.Size(860, 200);
            this.pnlRetention.Tag = "card";
            this.pnlRetention.Name = "pnlRetention";
            // 
            // lblRetentionTitle
            // 
            this.lblRetentionTitle.AutoSize = true;
            this.lblRetentionTitle.Location = new System.Drawing.Point(16, 14);
            this.lblRetentionTitle.Size = new System.Drawing.Size(147, 17);
            this.lblRetentionTitle.Tag = "card-title";
            this.lblRetentionTitle.Text = "Retention actions due";
            this.lblRetentionTitle.Name = "lblRetentionTitle";
            // 
            // lblRetentionCount
            // 
            this.lblRetentionCount.Location = new System.Drawing.Point(190, 15);
            this.lblRetentionCount.Size = new System.Drawing.Size(30, 18);
            this.lblRetentionCount.Tag = "count-chip";
            this.lblRetentionCount.Text = "";
            this.lblRetentionCount.Name = "lblRetentionCount";
            // 
            // lblRetentionHelp
            // 
            this.lblRetentionHelp.Location = new System.Drawing.Point(240, 16);
            this.lblRetentionHelp.Size = new System.Drawing.Size(360, 17);
            this.lblRetentionHelp.Tag = "hint";
            this.lblRetentionHelp.Text = "Assigned to you, due within 2 days or past";
            this.lblRetentionHelp.Name = "lblRetentionHelp";
            // 
            // dgvRetention
            // 
            this.dgvRetention.AccessibleDescription = "Nothing here.";
            this.dgvRetention.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left) | System.Windows.Forms.AnchorStyles.Right));
            this.dgvRetention.Location = new System.Drawing.Point(12, 44);
            this.dgvRetention.Size = new System.Drawing.Size(836, 120);
            this.dgvRetention.Name = "dgvRetention";
            this.dgvRetention.CellClick += new System.Windows.Forms.DataGridViewCellEventHandler(this.dgvGroup_CellClick);
            // 
            // lblRetentionFoot
            // 
            this.lblRetentionFoot.Location = new System.Drawing.Point(16, 174);
            this.lblRetentionFoot.Size = new System.Drawing.Size(600, 17);
            this.lblRetentionFoot.Tag = "hint";
            this.lblRetentionFoot.Text = "";
            this.lblRetentionFoot.Name = "lblRetentionFoot";
            // 
            // FollowUpsView
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(96F, 96F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi;
            this.lblTitle.Text = "Follow-ups";
            this.lblSubtitle.Text = "Things that need someone to act today";
            this.Name = "FollowUpsView";
            this.Size = new System.Drawing.Size(900, 600);
            this.Controls.Add(this.pnlStack);
            this.Controls.Add(this.pnlTools);
            ((System.ComponentModel.ISupportInitialize)(this.dgvComplaints)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.dgvReady)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.dgvInquiries)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.dgvRetention)).EndInit();
            this.pnlStack.ResumeLayout(false);
            this.pnlStack.PerformLayout();
            this.pnlTools.ResumeLayout(false);
            this.pnlTools.PerformLayout();
            this.flpScope.ResumeLayout(false);
            this.flpScope.PerformLayout();
            this.pnlComplaints.ResumeLayout(false);
            this.pnlComplaints.PerformLayout();
            this.pnlReady.ResumeLayout(false);
            this.pnlReady.PerformLayout();
            this.pnlInquiries.ResumeLayout(false);
            this.pnlInquiries.PerformLayout();
            this.pnlRetention.ResumeLayout(false);
            this.pnlRetention.PerformLayout();
            this.ResumeLayout(false);
            this.PerformLayout();
        }

        #endregion

        private System.Windows.Forms.Panel pnlStack;
        private System.Windows.Forms.Panel pnlTools;
        private Aperture_CRM.Views.Shared.Components.ChipGroup flpScope;
        private System.Windows.Forms.RadioButton rbMine;
        private System.Windows.Forms.RadioButton rbEveryone;
        private System.Windows.Forms.Label lblToDo;
        private System.Windows.Forms.Panel pnlComplaints;
        private System.Windows.Forms.Label lblComplaintsTitle;
        private System.Windows.Forms.Label lblComplaintsCount;
        private System.Windows.Forms.Label lblComplaintsHelp;
        private System.Windows.Forms.DataGridView dgvComplaints;
        private System.Windows.Forms.Label lblComplaintsFoot;
        private System.Windows.Forms.Panel pnlReady;
        private System.Windows.Forms.Label lblReadyTitle;
        private System.Windows.Forms.Label lblReadyCount;
        private System.Windows.Forms.Label lblReadyHelp;
        private System.Windows.Forms.DataGridView dgvReady;
        private System.Windows.Forms.Label lblReadyFoot;
        private System.Windows.Forms.Panel pnlInquiries;
        private System.Windows.Forms.Label lblInquiriesTitle;
        private System.Windows.Forms.Label lblInquiriesCount;
        private System.Windows.Forms.Label lblInquiriesHelp;
        private System.Windows.Forms.DataGridView dgvInquiries;
        private System.Windows.Forms.Label lblInquiriesFoot;
        private System.Windows.Forms.Panel pnlRetention;
        private System.Windows.Forms.Label lblRetentionTitle;
        private System.Windows.Forms.Label lblRetentionCount;
        private System.Windows.Forms.Label lblRetentionHelp;
        private System.Windows.Forms.DataGridView dgvRetention;
        private System.Windows.Forms.Label lblRetentionFoot;
    }
}
