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
            this.colComplaintsCustomer = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colComplaintsWhat = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colComplaintsStatus = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colComplaintsKind = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colComplaintsAge = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colComplaintsAction1 = new System.Windows.Forms.DataGridViewButtonColumn();
            this.colComplaintsAction2 = new System.Windows.Forms.DataGridViewButtonColumn();
            this.lblComplaintsFoot = new System.Windows.Forms.Label();
            this.pnlReady = new System.Windows.Forms.Panel();
            this.lblReadyTitle = new System.Windows.Forms.Label();
            this.lblReadyCount = new System.Windows.Forms.Label();
            this.lblReadyHelp = new System.Windows.Forms.Label();
            this.dgvReady = new System.Windows.Forms.DataGridView();
            this.colReadyCustomer = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colReadyWhat = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colReadyStatus = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colReadyKind = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colReadyAge = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colReadyAction1 = new System.Windows.Forms.DataGridViewButtonColumn();
            this.colReadyAction2 = new System.Windows.Forms.DataGridViewButtonColumn();
            this.lblReadyFoot = new System.Windows.Forms.Label();
            this.pnlInquiries = new System.Windows.Forms.Panel();
            this.lblInquiriesTitle = new System.Windows.Forms.Label();
            this.lblInquiriesCount = new System.Windows.Forms.Label();
            this.lblInquiriesHelp = new System.Windows.Forms.Label();
            this.dgvInquiries = new System.Windows.Forms.DataGridView();
            this.colInquiriesCustomer = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colInquiriesWhat = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colInquiriesStatus = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colInquiriesKind = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colInquiriesAge = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colInquiriesAction1 = new System.Windows.Forms.DataGridViewButtonColumn();
            this.colInquiriesAction2 = new System.Windows.Forms.DataGridViewButtonColumn();
            this.lblInquiriesFoot = new System.Windows.Forms.Label();
            this.pnlRetention = new System.Windows.Forms.Panel();
            this.lblRetentionTitle = new System.Windows.Forms.Label();
            this.lblRetentionCount = new System.Windows.Forms.Label();
            this.lblRetentionHelp = new System.Windows.Forms.Label();
            this.dgvRetention = new System.Windows.Forms.DataGridView();
            this.colRetentionCustomer = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colRetentionWhat = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colRetentionStatus = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colRetentionKind = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colRetentionAge = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colRetentionAction1 = new System.Windows.Forms.DataGridViewButtonColumn();
            this.colRetentionAction2 = new System.Windows.Forms.DataGridViewButtonColumn();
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
            this.dgvComplaints.Columns.AddRange(new System.Windows.Forms.DataGridViewColumn[] {
            this.colComplaintsCustomer,
            this.colComplaintsWhat,
            this.colComplaintsStatus,
            this.colComplaintsKind,
            this.colComplaintsAge,
            this.colComplaintsAction1,
            this.colComplaintsAction2});
            this.dgvComplaints.AccessibleDescription = "Nothing here.";
            this.dgvComplaints.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left) | System.Windows.Forms.AnchorStyles.Right));
            this.dgvComplaints.Location = new System.Drawing.Point(12, 44);
            this.dgvComplaints.Size = new System.Drawing.Size(836, 120);
            this.dgvComplaints.Name = "dgvComplaints";
            this.dgvComplaints.CellClick += new System.Windows.Forms.DataGridViewCellEventHandler(this.dgvGroup_CellClick);
            // 
            // colComplaintsCustomer
            // 
            this.colComplaintsCustomer.DataPropertyName = "CustomerName";
            this.colComplaintsCustomer.FillWeight = 120F;
            this.colComplaintsCustomer.HeaderText = "Customer";
            this.colComplaintsCustomer.MinimumWidth = 120;
            this.colComplaintsCustomer.Name = "colComplaintsCustomer";
            this.colComplaintsCustomer.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            // 
            // colComplaintsWhat
            // 
            this.colComplaintsWhat.DataPropertyName = "What";
            this.colComplaintsWhat.FillWeight = 170F;
            this.colComplaintsWhat.HeaderText = "Complaint";
            this.colComplaintsWhat.MinimumWidth = 140;
            this.colComplaintsWhat.Name = "colComplaintsWhat";
            this.colComplaintsWhat.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            // 
            // colComplaintsStatus
            // 
            this.colComplaintsStatus.DataPropertyName = "Status";
            this.colComplaintsStatus.FillWeight = 80F;
            this.colComplaintsStatus.HeaderText = "Status";
            this.colComplaintsStatus.MinimumWidth = 90;
            this.colComplaintsStatus.Name = "colComplaintsStatus";
            this.colComplaintsStatus.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            // 
            // colComplaintsKind
            // 
            this.colComplaintsKind.DataPropertyName = "Kind";
            this.colComplaintsKind.FillWeight = 100F;
            this.colComplaintsKind.Name = "colComplaintsKind";
            this.colComplaintsKind.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            this.colComplaintsKind.Visible = false;
            // 
            // colComplaintsAge
            // 
            this.colComplaintsAge.DataPropertyName = "Age";
            this.colComplaintsAge.FillWeight = 60F;
            this.colComplaintsAge.HeaderText = "Age";
            this.colComplaintsAge.MinimumWidth = 84;
            this.colComplaintsAge.Name = "colComplaintsAge";
            this.colComplaintsAge.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            // 
            // colComplaintsAction1
            // 
            this.colComplaintsAction1.DataPropertyName = "Action1";
            this.colComplaintsAction1.FillWeight = 70F;
            this.colComplaintsAction1.MinimumWidth = 120;
            this.colComplaintsAction1.Name = "colComplaintsAction1";
            this.colComplaintsAction1.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            // 
            // colComplaintsAction2
            // 
            this.colComplaintsAction2.DataPropertyName = "Action2";
            this.colComplaintsAction2.FillWeight = 70F;
            this.colComplaintsAction2.MinimumWidth = 120;
            this.colComplaintsAction2.Name = "colComplaintsAction2";
            this.colComplaintsAction2.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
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
            this.dgvReady.Columns.AddRange(new System.Windows.Forms.DataGridViewColumn[] {
            this.colReadyCustomer,
            this.colReadyWhat,
            this.colReadyStatus,
            this.colReadyKind,
            this.colReadyAge,
            this.colReadyAction1,
            this.colReadyAction2});
            this.dgvReady.AccessibleDescription = "Nothing here.";
            this.dgvReady.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left) | System.Windows.Forms.AnchorStyles.Right));
            this.dgvReady.Location = new System.Drawing.Point(12, 44);
            this.dgvReady.Size = new System.Drawing.Size(836, 120);
            this.dgvReady.Name = "dgvReady";
            this.dgvReady.CellClick += new System.Windows.Forms.DataGridViewCellEventHandler(this.dgvGroup_CellClick);
            // 
            // colReadyCustomer
            // 
            this.colReadyCustomer.DataPropertyName = "CustomerName";
            this.colReadyCustomer.FillWeight = 120F;
            this.colReadyCustomer.HeaderText = "Customer";
            this.colReadyCustomer.MinimumWidth = 120;
            this.colReadyCustomer.Name = "colReadyCustomer";
            this.colReadyCustomer.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            // 
            // colReadyWhat
            // 
            this.colReadyWhat.DataPropertyName = "What";
            this.colReadyWhat.FillWeight = 170F;
            this.colReadyWhat.HeaderText = "Item";
            this.colReadyWhat.MinimumWidth = 140;
            this.colReadyWhat.Name = "colReadyWhat";
            this.colReadyWhat.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            // 
            // colReadyStatus
            // 
            this.colReadyStatus.DataPropertyName = "Status";
            this.colReadyStatus.FillWeight = 80F;
            this.colReadyStatus.HeaderText = "Status";
            this.colReadyStatus.MinimumWidth = 90;
            this.colReadyStatus.Name = "colReadyStatus";
            this.colReadyStatus.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            // 
            // colReadyKind
            // 
            this.colReadyKind.DataPropertyName = "Kind";
            this.colReadyKind.FillWeight = 100F;
            this.colReadyKind.Name = "colReadyKind";
            this.colReadyKind.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            this.colReadyKind.Visible = false;
            // 
            // colReadyAge
            // 
            this.colReadyAge.DataPropertyName = "Age";
            this.colReadyAge.FillWeight = 60F;
            this.colReadyAge.HeaderText = "Age";
            this.colReadyAge.MinimumWidth = 84;
            this.colReadyAge.Name = "colReadyAge";
            this.colReadyAge.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            // 
            // colReadyAction1
            // 
            this.colReadyAction1.DataPropertyName = "Action1";
            this.colReadyAction1.FillWeight = 70F;
            this.colReadyAction1.MinimumWidth = 120;
            this.colReadyAction1.Name = "colReadyAction1";
            this.colReadyAction1.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            // 
            // colReadyAction2
            // 
            this.colReadyAction2.DataPropertyName = "Action2";
            this.colReadyAction2.FillWeight = 70F;
            this.colReadyAction2.MinimumWidth = 120;
            this.colReadyAction2.Name = "colReadyAction2";
            this.colReadyAction2.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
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
            this.dgvInquiries.Columns.AddRange(new System.Windows.Forms.DataGridViewColumn[] {
            this.colInquiriesCustomer,
            this.colInquiriesWhat,
            this.colInquiriesStatus,
            this.colInquiriesKind,
            this.colInquiriesAge,
            this.colInquiriesAction1,
            this.colInquiriesAction2});
            this.dgvInquiries.AccessibleDescription = "Nothing here.";
            this.dgvInquiries.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left) | System.Windows.Forms.AnchorStyles.Right));
            this.dgvInquiries.Location = new System.Drawing.Point(12, 44);
            this.dgvInquiries.Size = new System.Drawing.Size(836, 120);
            this.dgvInquiries.Name = "dgvInquiries";
            this.dgvInquiries.CellClick += new System.Windows.Forms.DataGridViewCellEventHandler(this.dgvGroup_CellClick);
            // 
            // colInquiriesCustomer
            // 
            this.colInquiriesCustomer.DataPropertyName = "CustomerName";
            this.colInquiriesCustomer.FillWeight = 120F;
            this.colInquiriesCustomer.HeaderText = "Customer";
            this.colInquiriesCustomer.MinimumWidth = 120;
            this.colInquiriesCustomer.Name = "colInquiriesCustomer";
            this.colInquiriesCustomer.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            // 
            // colInquiriesWhat
            // 
            this.colInquiriesWhat.DataPropertyName = "What";
            this.colInquiriesWhat.FillWeight = 170F;
            this.colInquiriesWhat.HeaderText = "Subject";
            this.colInquiriesWhat.MinimumWidth = 140;
            this.colInquiriesWhat.Name = "colInquiriesWhat";
            this.colInquiriesWhat.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            // 
            // colInquiriesStatus
            // 
            this.colInquiriesStatus.DataPropertyName = "Status";
            this.colInquiriesStatus.FillWeight = 80F;
            this.colInquiriesStatus.HeaderText = "Status";
            this.colInquiriesStatus.MinimumWidth = 90;
            this.colInquiriesStatus.Name = "colInquiriesStatus";
            this.colInquiriesStatus.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            // 
            // colInquiriesKind
            // 
            this.colInquiriesKind.DataPropertyName = "Kind";
            this.colInquiriesKind.FillWeight = 100F;
            this.colInquiriesKind.Name = "colInquiriesKind";
            this.colInquiriesKind.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            this.colInquiriesKind.Visible = false;
            // 
            // colInquiriesAge
            // 
            this.colInquiriesAge.DataPropertyName = "Age";
            this.colInquiriesAge.FillWeight = 60F;
            this.colInquiriesAge.HeaderText = "Age";
            this.colInquiriesAge.MinimumWidth = 84;
            this.colInquiriesAge.Name = "colInquiriesAge";
            this.colInquiriesAge.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            // 
            // colInquiriesAction1
            // 
            this.colInquiriesAction1.DataPropertyName = "Action1";
            this.colInquiriesAction1.FillWeight = 70F;
            this.colInquiriesAction1.MinimumWidth = 120;
            this.colInquiriesAction1.Name = "colInquiriesAction1";
            this.colInquiriesAction1.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            // 
            // colInquiriesAction2
            // 
            this.colInquiriesAction2.DataPropertyName = "Action2";
            this.colInquiriesAction2.FillWeight = 70F;
            this.colInquiriesAction2.MinimumWidth = 120;
            this.colInquiriesAction2.Name = "colInquiriesAction2";
            this.colInquiriesAction2.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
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
            this.dgvRetention.Columns.AddRange(new System.Windows.Forms.DataGridViewColumn[] {
            this.colRetentionCustomer,
            this.colRetentionWhat,
            this.colRetentionStatus,
            this.colRetentionKind,
            this.colRetentionAge,
            this.colRetentionAction1,
            this.colRetentionAction2});
            this.dgvRetention.AccessibleDescription = "Nothing here.";
            this.dgvRetention.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left) | System.Windows.Forms.AnchorStyles.Right));
            this.dgvRetention.Location = new System.Drawing.Point(12, 44);
            this.dgvRetention.Size = new System.Drawing.Size(836, 120);
            this.dgvRetention.Name = "dgvRetention";
            this.dgvRetention.CellClick += new System.Windows.Forms.DataGridViewCellEventHandler(this.dgvGroup_CellClick);
            // 
            // colRetentionCustomer
            // 
            this.colRetentionCustomer.DataPropertyName = "CustomerName";
            this.colRetentionCustomer.FillWeight = 120F;
            this.colRetentionCustomer.HeaderText = "Customer";
            this.colRetentionCustomer.MinimumWidth = 120;
            this.colRetentionCustomer.Name = "colRetentionCustomer";
            this.colRetentionCustomer.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            // 
            // colRetentionWhat
            // 
            this.colRetentionWhat.DataPropertyName = "What";
            this.colRetentionWhat.FillWeight = 170F;
            this.colRetentionWhat.HeaderText = "Action";
            this.colRetentionWhat.MinimumWidth = 140;
            this.colRetentionWhat.Name = "colRetentionWhat";
            this.colRetentionWhat.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            // 
            // colRetentionStatus
            // 
            this.colRetentionStatus.DataPropertyName = "Status";
            this.colRetentionStatus.FillWeight = 80F;
            this.colRetentionStatus.HeaderText = "Status";
            this.colRetentionStatus.MinimumWidth = 90;
            this.colRetentionStatus.Name = "colRetentionStatus";
            this.colRetentionStatus.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            // 
            // colRetentionKind
            // 
            this.colRetentionKind.DataPropertyName = "Kind";
            this.colRetentionKind.FillWeight = 100F;
            this.colRetentionKind.Name = "colRetentionKind";
            this.colRetentionKind.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            this.colRetentionKind.Visible = false;
            // 
            // colRetentionAge
            // 
            this.colRetentionAge.DataPropertyName = "Age";
            this.colRetentionAge.FillWeight = 60F;
            this.colRetentionAge.HeaderText = "Age";
            this.colRetentionAge.MinimumWidth = 84;
            this.colRetentionAge.Name = "colRetentionAge";
            this.colRetentionAge.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            // 
            // colRetentionAction1
            // 
            this.colRetentionAction1.DataPropertyName = "Action1";
            this.colRetentionAction1.FillWeight = 70F;
            this.colRetentionAction1.MinimumWidth = 120;
            this.colRetentionAction1.Name = "colRetentionAction1";
            this.colRetentionAction1.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            // 
            // colRetentionAction2
            // 
            this.colRetentionAction2.DataPropertyName = "Action2";
            this.colRetentionAction2.FillWeight = 70F;
            this.colRetentionAction2.MinimumWidth = 120;
            this.colRetentionAction2.Name = "colRetentionAction2";
            this.colRetentionAction2.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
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
        private System.Windows.Forms.DataGridViewTextBoxColumn colComplaintsCustomer;
        private System.Windows.Forms.DataGridViewTextBoxColumn colComplaintsWhat;
        private System.Windows.Forms.DataGridViewTextBoxColumn colComplaintsStatus;
        private System.Windows.Forms.DataGridViewTextBoxColumn colComplaintsKind;
        private System.Windows.Forms.DataGridViewTextBoxColumn colComplaintsAge;
        private System.Windows.Forms.DataGridViewButtonColumn colComplaintsAction1;
        private System.Windows.Forms.DataGridViewButtonColumn colComplaintsAction2;
        private System.Windows.Forms.Label lblComplaintsFoot;
        private System.Windows.Forms.Panel pnlReady;
        private System.Windows.Forms.Label lblReadyTitle;
        private System.Windows.Forms.Label lblReadyCount;
        private System.Windows.Forms.Label lblReadyHelp;
        private System.Windows.Forms.DataGridView dgvReady;
        private System.Windows.Forms.DataGridViewTextBoxColumn colReadyCustomer;
        private System.Windows.Forms.DataGridViewTextBoxColumn colReadyWhat;
        private System.Windows.Forms.DataGridViewTextBoxColumn colReadyStatus;
        private System.Windows.Forms.DataGridViewTextBoxColumn colReadyKind;
        private System.Windows.Forms.DataGridViewTextBoxColumn colReadyAge;
        private System.Windows.Forms.DataGridViewButtonColumn colReadyAction1;
        private System.Windows.Forms.DataGridViewButtonColumn colReadyAction2;
        private System.Windows.Forms.Label lblReadyFoot;
        private System.Windows.Forms.Panel pnlInquiries;
        private System.Windows.Forms.Label lblInquiriesTitle;
        private System.Windows.Forms.Label lblInquiriesCount;
        private System.Windows.Forms.Label lblInquiriesHelp;
        private System.Windows.Forms.DataGridView dgvInquiries;
        private System.Windows.Forms.DataGridViewTextBoxColumn colInquiriesCustomer;
        private System.Windows.Forms.DataGridViewTextBoxColumn colInquiriesWhat;
        private System.Windows.Forms.DataGridViewTextBoxColumn colInquiriesStatus;
        private System.Windows.Forms.DataGridViewTextBoxColumn colInquiriesKind;
        private System.Windows.Forms.DataGridViewTextBoxColumn colInquiriesAge;
        private System.Windows.Forms.DataGridViewButtonColumn colInquiriesAction1;
        private System.Windows.Forms.DataGridViewButtonColumn colInquiriesAction2;
        private System.Windows.Forms.Label lblInquiriesFoot;
        private System.Windows.Forms.Panel pnlRetention;
        private System.Windows.Forms.Label lblRetentionTitle;
        private System.Windows.Forms.Label lblRetentionCount;
        private System.Windows.Forms.Label lblRetentionHelp;
        private System.Windows.Forms.DataGridView dgvRetention;
        private System.Windows.Forms.DataGridViewTextBoxColumn colRetentionCustomer;
        private System.Windows.Forms.DataGridViewTextBoxColumn colRetentionWhat;
        private System.Windows.Forms.DataGridViewTextBoxColumn colRetentionStatus;
        private System.Windows.Forms.DataGridViewTextBoxColumn colRetentionKind;
        private System.Windows.Forms.DataGridViewTextBoxColumn colRetentionAge;
        private System.Windows.Forms.DataGridViewButtonColumn colRetentionAction1;
        private System.Windows.Forms.DataGridViewButtonColumn colRetentionAction2;
        private System.Windows.Forms.Label lblRetentionFoot;
    }
}
