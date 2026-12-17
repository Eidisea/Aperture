namespace Aperture_CRM.Views.AdminClient.StoreAdministration.ConfigureStoreSettings
{
    partial class ConfigureStoreSettingsView
    {
        #region Component Designer generated code

        private void InitializeComponent()
        {
            this.tabSettings = new Aperture_CRM.Views.Shared.Components.TabStrip();
            this.tabCategories = new System.Windows.Forms.TabPage();
            this.editCategories = new Aperture_CRM.Views.AdminClient.StoreAdministration.ConfigureStoreSettings.ListEditor();
            this.tabComplaintTypes = new System.Windows.Forms.TabPage();
            this.editComplaintTypes = new Aperture_CRM.Views.AdminClient.StoreAdministration.ConfigureStoreSettings.ListEditor();
            this.tabFields = new System.Windows.Forms.TabPage();
            this.editFields = new Aperture_CRM.Views.AdminClient.StoreAdministration.ConfigureStoreSettings.ListEditor();
            this.tabRetentionTypes = new System.Windows.Forms.TabPage();
            this.editRetentionTypes = new Aperture_CRM.Views.AdminClient.StoreAdministration.ConfigureStoreSettings.ListEditor();
            this.tabThresholds = new System.Windows.Forms.TabPage();
            this.tabEmail = new System.Windows.Forms.TabPage();
            this.pnlEmail = new Aperture_CRM.Views.AdminClient.StoreAdministration.ConfigureStoreSettings.EmailSettingsPanel();
            this.pnlThresholds = new System.Windows.Forms.Panel();
            this.lblSecFollowUps = new System.Windows.Forms.Label();
            this.lblFollowUp = new System.Windows.Forms.Label();
            this.nudFollowUp = new System.Windows.Forms.NumericUpDown();
            this.lblFollowUpHelp = new System.Windows.Forms.Label();
            this.lblComplaint = new System.Windows.Forms.Label();
            this.nudComplaint = new System.Windows.Forms.NumericUpDown();
            this.lblComplaintHelp = new System.Windows.Forms.Label();
            this.lblSecStock = new System.Windows.Forms.Label();
            this.lblLowStock = new System.Windows.Forms.Label();
            this.nudLowStock = new System.Windows.Forms.NumericUpDown();
            this.lblLowStockHelp = new System.Windows.Forms.Label();
            this.btnSaveThresholds = new System.Windows.Forms.Button();
            this.lblThresholdsMessage = new System.Windows.Forms.Label();
            this.lblSecAtRisk = new System.Windows.Forms.Label();
            this.lblRecency = new System.Windows.Forms.Label();
            this.nudRecency = new System.Windows.Forms.NumericUpDown();
            this.lblRecencyHelp = new System.Windows.Forms.Label();
            this.lblLost = new System.Windows.Forms.Label();
            this.nudLost = new System.Windows.Forms.NumericUpDown();
            this.lblLostHelp = new System.Windows.Forms.Label();
            this.lblMinPurchases = new System.Windows.Forms.Label();
            this.nudMinPurchases = new System.Windows.Forms.NumericUpDown();
            this.lblMinPurchasesHelp = new System.Windows.Forms.Label();
            this.lblDefaultCycle = new System.Windows.Forms.Label();
            this.nudDefaultCycle = new System.Windows.Forms.NumericUpDown();
            this.lblDefaultCycleHelp = new System.Windows.Forms.Label();
            this.lblMinCycle = new System.Windows.Forms.Label();
            this.nudMinCycle = new System.Windows.Forms.NumericUpDown();
            this.lblMinCycleHelp = new System.Windows.Forms.Label();
            this.lblEngagement = new System.Windows.Forms.Label();
            this.nudEngagement = new System.Windows.Forms.NumericUpDown();
            this.lblEngagementHelp = new System.Windows.Forms.Label();
            this.lblRatingWindow = new System.Windows.Forms.Label();
            this.nudRatingWindow = new System.Windows.Forms.NumericUpDown();
            this.lblRatingWindowHelp = new System.Windows.Forms.Label();
            this.lblLowRating = new System.Windows.Forms.Label();
            this.nudLowRating = new System.Windows.Forms.NumericUpDown();
            this.lblLowRatingHelp = new System.Windows.Forms.Label();
            this.lblNewDays = new System.Windows.Forms.Label();
            this.nudNewDays = new System.Windows.Forms.NumericUpDown();
            this.lblNewDaysHelp = new System.Windows.Forms.Label();
            this.lblRiskLive = new System.Windows.Forms.Label();
            ((System.ComponentModel.ISupportInitialize)(this.nudFollowUp)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.nudComplaint)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.nudLowStock)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.nudRecency)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.nudLost)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.nudMinPurchases)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.nudDefaultCycle)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.nudMinCycle)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.nudEngagement)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.nudRatingWindow)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.nudLowRating)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.nudNewDays)).BeginInit();
            this.tabSettings.SuspendLayout();
            this.tabCategories.SuspendLayout();
            this.tabComplaintTypes.SuspendLayout();
            this.tabFields.SuspendLayout();
            this.tabRetentionTypes.SuspendLayout();
            this.tabThresholds.SuspendLayout();
            this.tabEmail.SuspendLayout();
            this.pnlThresholds.SuspendLayout();
            this.SuspendLayout();
            // 
            // tabSettings
            // 
            this.tabSettings.Controls.Add(this.tabCategories);
            this.tabSettings.Controls.Add(this.tabComplaintTypes);
            this.tabSettings.Controls.Add(this.tabFields);
            this.tabSettings.Controls.Add(this.tabRetentionTypes);
            this.tabSettings.Controls.Add(this.tabThresholds);
            this.tabSettings.Controls.Add(this.tabEmail);
            this.tabSettings.Dock = System.Windows.Forms.DockStyle.Fill;
            this.tabSettings.Location = new System.Drawing.Point(20, 76);
            this.tabSettings.Size = new System.Drawing.Size(860, 504);
            this.tabSettings.Name = "tabSettings";
            this.tabSettings.SelectedIndexChanged += new System.EventHandler(this.tabSettings_SelectedIndexChanged);
            // 
            // tabCategories
            // 
            this.tabCategories.Controls.Add(this.editCategories);
            this.tabCategories.Location = new System.Drawing.Point(4, 26);
            this.tabCategories.Padding = new System.Windows.Forms.Padding(0, 12, 0, 0);
            this.tabCategories.Size = new System.Drawing.Size(852, 474);
            this.tabCategories.Text = "Categories";
            this.tabCategories.Name = "tabCategories";
            // 
            // editCategories
            // 
            this.editCategories.Dock = System.Windows.Forms.DockStyle.Fill;
            this.editCategories.Location = new System.Drawing.Point(0, 12);
            this.editCategories.Mode = Aperture_CRM.Models.AdminClient.StoreAdministration.ListEditorMode.Categories;
            this.editCategories.Size = new System.Drawing.Size(852, 462);
            this.editCategories.Name = "editCategories";
            // 
            // tabComplaintTypes
            // 
            this.tabComplaintTypes.Controls.Add(this.editComplaintTypes);
            this.tabComplaintTypes.Location = new System.Drawing.Point(4, 26);
            this.tabComplaintTypes.Padding = new System.Windows.Forms.Padding(0, 12, 0, 0);
            this.tabComplaintTypes.Size = new System.Drawing.Size(852, 474);
            this.tabComplaintTypes.Text = "Complaint types";
            this.tabComplaintTypes.Name = "tabComplaintTypes";
            // 
            // editComplaintTypes
            // 
            this.editComplaintTypes.Dock = System.Windows.Forms.DockStyle.Fill;
            this.editComplaintTypes.Location = new System.Drawing.Point(0, 12);
            this.editComplaintTypes.Mode = Aperture_CRM.Models.AdminClient.StoreAdministration.ListEditorMode.ComplaintTypes;
            this.editComplaintTypes.Size = new System.Drawing.Size(852, 462);
            this.editComplaintTypes.Name = "editComplaintTypes";
            // 
            // tabFields
            // 
            this.tabFields.Controls.Add(this.editFields);
            this.tabFields.Location = new System.Drawing.Point(4, 26);
            this.tabFields.Padding = new System.Windows.Forms.Padding(0, 12, 0, 0);
            this.tabFields.Size = new System.Drawing.Size(852, 474);
            this.tabFields.Text = "Custom fields";
            this.tabFields.Name = "tabFields";
            // 
            // editFields
            // 
            this.editFields.Dock = System.Windows.Forms.DockStyle.Fill;
            this.editFields.Location = new System.Drawing.Point(0, 12);
            this.editFields.Mode = Aperture_CRM.Models.AdminClient.StoreAdministration.ListEditorMode.CustomFields;
            this.editFields.Size = new System.Drawing.Size(852, 462);
            this.editFields.Name = "editFields";
            // 
            // tabRetentionTypes
            // 
            this.tabRetentionTypes.Controls.Add(this.editRetentionTypes);
            this.tabRetentionTypes.Location = new System.Drawing.Point(4, 26);
            this.tabRetentionTypes.Padding = new System.Windows.Forms.Padding(0, 12, 0, 0);
            this.tabRetentionTypes.Size = new System.Drawing.Size(852, 474);
            this.tabRetentionTypes.Text = "Retention actions";
            this.tabRetentionTypes.Name = "tabRetentionTypes";
            // 
            // editRetentionTypes
            // 
            this.editRetentionTypes.Dock = System.Windows.Forms.DockStyle.Fill;
            this.editRetentionTypes.Location = new System.Drawing.Point(0, 12);
            this.editRetentionTypes.Mode = Aperture_CRM.Models.AdminClient.StoreAdministration.ListEditorMode.RetentionActionTypes;
            this.editRetentionTypes.Size = new System.Drawing.Size(852, 462);
            this.editRetentionTypes.Name = "editRetentionTypes";
            // 
            // tabThresholds
            // 
            this.tabThresholds.Controls.Add(this.pnlThresholds);
            this.tabThresholds.Location = new System.Drawing.Point(4, 26);
            this.tabThresholds.Padding = new System.Windows.Forms.Padding(0, 12, 0, 0);
            this.tabThresholds.Size = new System.Drawing.Size(852, 474);
            this.tabThresholds.Text = "Thresholds";
            this.tabThresholds.AutoScroll = true;
            this.tabThresholds.Name = "tabThresholds";
            // 
            // tabEmail
            // 
            this.tabEmail.Controls.Add(this.pnlEmail);
            this.tabEmail.Location = new System.Drawing.Point(4, 26);
            this.tabEmail.Padding = new System.Windows.Forms.Padding(0, 12, 0, 0);
            this.tabEmail.Size = new System.Drawing.Size(852, 474);
            this.tabEmail.Text = "Email";
            this.tabEmail.Name = "tabEmail";
            // 
            // pnlEmail
            // 
            this.pnlEmail.Dock = System.Windows.Forms.DockStyle.Fill;
            this.pnlEmail.Location = new System.Drawing.Point(0, 12);
            this.pnlEmail.Size = new System.Drawing.Size(852, 462);
            this.pnlEmail.Name = "pnlEmail";
            // 
            // pnlThresholds
            // 
            this.pnlThresholds.Controls.Add(this.lblSecFollowUps);
            this.pnlThresholds.Controls.Add(this.lblFollowUp);
            this.pnlThresholds.Controls.Add(this.nudFollowUp);
            this.pnlThresholds.Controls.Add(this.lblFollowUpHelp);
            this.pnlThresholds.Controls.Add(this.lblComplaint);
            this.pnlThresholds.Controls.Add(this.nudComplaint);
            this.pnlThresholds.Controls.Add(this.lblComplaintHelp);
            this.pnlThresholds.Controls.Add(this.lblSecStock);
            this.pnlThresholds.Controls.Add(this.lblLowStock);
            this.pnlThresholds.Controls.Add(this.nudLowStock);
            this.pnlThresholds.Controls.Add(this.lblLowStockHelp);
            this.pnlThresholds.Controls.Add(this.btnSaveThresholds);
            this.pnlThresholds.Controls.Add(this.lblThresholdsMessage);
            this.pnlThresholds.Controls.Add(this.lblSecAtRisk);
            this.pnlThresholds.Controls.Add(this.lblRecency);
            this.pnlThresholds.Controls.Add(this.nudRecency);
            this.pnlThresholds.Controls.Add(this.lblRecencyHelp);
            this.pnlThresholds.Controls.Add(this.lblLost);
            this.pnlThresholds.Controls.Add(this.nudLost);
            this.pnlThresholds.Controls.Add(this.lblLostHelp);
            this.pnlThresholds.Controls.Add(this.lblMinPurchases);
            this.pnlThresholds.Controls.Add(this.nudMinPurchases);
            this.pnlThresholds.Controls.Add(this.lblMinPurchasesHelp);
            this.pnlThresholds.Controls.Add(this.lblDefaultCycle);
            this.pnlThresholds.Controls.Add(this.nudDefaultCycle);
            this.pnlThresholds.Controls.Add(this.lblDefaultCycleHelp);
            this.pnlThresholds.Controls.Add(this.lblMinCycle);
            this.pnlThresholds.Controls.Add(this.nudMinCycle);
            this.pnlThresholds.Controls.Add(this.lblMinCycleHelp);
            this.pnlThresholds.Controls.Add(this.lblEngagement);
            this.pnlThresholds.Controls.Add(this.nudEngagement);
            this.pnlThresholds.Controls.Add(this.lblEngagementHelp);
            this.pnlThresholds.Controls.Add(this.lblRatingWindow);
            this.pnlThresholds.Controls.Add(this.nudRatingWindow);
            this.pnlThresholds.Controls.Add(this.lblRatingWindowHelp);
            this.pnlThresholds.Controls.Add(this.lblLowRating);
            this.pnlThresholds.Controls.Add(this.nudLowRating);
            this.pnlThresholds.Controls.Add(this.lblLowRatingHelp);
            this.pnlThresholds.Controls.Add(this.lblNewDays);
            this.pnlThresholds.Controls.Add(this.nudNewDays);
            this.pnlThresholds.Controls.Add(this.lblNewDaysHelp);
            this.pnlThresholds.Controls.Add(this.lblRiskLive);
            this.pnlThresholds.Location = new System.Drawing.Point(0, 12);
            this.pnlThresholds.Size = new System.Drawing.Size(820, 560);
            this.pnlThresholds.Tag = "card";
            this.pnlThresholds.Name = "pnlThresholds";
            // 
            // lblSecFollowUps
            // 
            this.lblSecFollowUps.AutoSize = true;
            this.lblSecFollowUps.Location = new System.Drawing.Point(24, 20);
            this.lblSecFollowUps.Size = new System.Drawing.Size(70, 17);
            this.lblSecFollowUps.Tag = "section-label";
            this.lblSecFollowUps.Text = "Follow-ups";
            this.lblSecFollowUps.Name = "lblSecFollowUps";
            // 
            // lblFollowUp
            // 
            this.lblFollowUp.AutoSize = true;
            this.lblFollowUp.Location = new System.Drawing.Point(24, 46);
            this.lblFollowUp.Size = new System.Drawing.Size(210, 17);
            this.lblFollowUp.Tag = "field";
            this.lblFollowUp.Text = "Inquiry follow-up after (days)";
            this.lblFollowUp.Name = "lblFollowUp";
            // 
            // nudFollowUp
            // 
            this.nudFollowUp.Location = new System.Drawing.Point(24, 70);
            this.nudFollowUp.Maximum = new decimal(new int[] { 60, 0, 0, 0 });
            this.nudFollowUp.Minimum = new decimal(new int[] { 1, 0, 0, 0 });
            this.nudFollowUp.Size = new System.Drawing.Size(120, 25);
            this.nudFollowUp.Name = "nudFollowUp";
            // 
            // lblFollowUpHelp
            // 
            this.lblFollowUpHelp.Location = new System.Drawing.Point(24, 100);
            this.lblFollowUpHelp.Size = new System.Drawing.Size(240, 34);
            this.lblFollowUpHelp.Tag = "hint";
            this.lblFollowUpHelp.Text = "Open inquiries older than this move to Follow-ups.";
            this.lblFollowUpHelp.Name = "lblFollowUpHelp";
            // 
            // lblComplaint
            // 
            this.lblComplaint.AutoSize = true;
            this.lblComplaint.Location = new System.Drawing.Point(24, 140);
            this.lblComplaint.Size = new System.Drawing.Size(189, 17);
            this.lblComplaint.Tag = "field";
            this.lblComplaint.Text = "Complaint time limit (days)";
            this.lblComplaint.Name = "lblComplaint";
            // 
            // nudComplaint
            // 
            this.nudComplaint.Location = new System.Drawing.Point(24, 164);
            this.nudComplaint.Maximum = new decimal(new int[] { 90, 0, 0, 0 });
            this.nudComplaint.Minimum = new decimal(new int[] { 1, 0, 0, 0 });
            this.nudComplaint.Size = new System.Drawing.Size(120, 25);
            this.nudComplaint.Name = "nudComplaint";
            // 
            // lblComplaintHelp
            // 
            this.lblComplaintHelp.Location = new System.Drawing.Point(24, 194);
            this.lblComplaintHelp.Size = new System.Drawing.Size(240, 34);
            this.lblComplaintHelp.Tag = "hint";
            this.lblComplaintHelp.Text = "Complaints open longer than this show as Overdue.";
            this.lblComplaintHelp.Name = "lblComplaintHelp";
            // 
            // lblSecStock
            // 
            this.lblSecStock.AutoSize = true;
            this.lblSecStock.Location = new System.Drawing.Point(24, 236);
            this.lblSecStock.Size = new System.Drawing.Size(35, 17);
            this.lblSecStock.Tag = "section-label";
            this.lblSecStock.Text = "Stock";
            this.lblSecStock.Name = "lblSecStock";
            // 
            // lblLowStock
            // 
            this.lblLowStock.AutoSize = true;
            this.lblLowStock.Location = new System.Drawing.Point(24, 262);
            this.lblLowStock.Size = new System.Drawing.Size(147, 17);
            this.lblLowStock.Tag = "field";
            this.lblLowStock.Text = "Low stock at or below";
            this.lblLowStock.Name = "lblLowStock";
            // 
            // nudLowStock
            // 
            this.nudLowStock.Location = new System.Drawing.Point(24, 286);
            this.nudLowStock.Maximum = new decimal(new int[] { 1000, 0, 0, 0 });
            this.nudLowStock.Minimum = new decimal(new int[] { 0, 0, 0, 0 });
            this.nudLowStock.Size = new System.Drawing.Size(120, 25);
            this.nudLowStock.Name = "nudLowStock";
            // 
            // lblLowStockHelp
            // 
            this.lblLowStockHelp.Location = new System.Drawing.Point(24, 316);
            this.lblLowStockHelp.Size = new System.Drawing.Size(240, 34);
            this.lblLowStockHelp.Tag = "hint";
            this.lblLowStockHelp.Text = "Items with this many or fewer on hand show Low stock.";
            this.lblLowStockHelp.Name = "lblLowStockHelp";
            // 
            // btnSaveThresholds
            // 
            this.btnSaveThresholds.Location = new System.Drawing.Point(24, 472);
            this.btnSaveThresholds.Size = new System.Drawing.Size(150, 34);
            this.btnSaveThresholds.Tag = "primary";
            this.btnSaveThresholds.Text = "Save thresholds";
            this.btnSaveThresholds.Name = "btnSaveThresholds";
            this.btnSaveThresholds.Click += new System.EventHandler(this.btnSaveThresholds_Click);
            // 
            // lblThresholdsMessage
            // 
            this.lblThresholdsMessage.Location = new System.Drawing.Point(24, 512);
            this.lblThresholdsMessage.Size = new System.Drawing.Size(280, 34);
            this.lblThresholdsMessage.Tag = "message";
            this.lblThresholdsMessage.Text = "";
            this.lblThresholdsMessage.Name = "lblThresholdsMessage";
            // 
            // lblSecAtRisk
            // 
            this.lblSecAtRisk.AutoSize = true;
            this.lblSecAtRisk.Location = new System.Drawing.Point(290, 20);
            this.lblSecAtRisk.Size = new System.Drawing.Size(91, 17);
            this.lblSecAtRisk.Tag = "section-label";
            this.lblSecAtRisk.Text = "At-risk rules";
            this.lblSecAtRisk.Name = "lblSecAtRisk";
            // 
            // lblRecency
            // 
            this.lblRecency.AutoSize = true;
            this.lblRecency.Location = new System.Drawing.Point(290, 46);
            this.lblRecency.Size = new System.Drawing.Size(196, 17);
            this.lblRecency.Tag = "field";
            this.lblRecency.Text = "Overdue after (× usual time)";
            this.lblRecency.Name = "lblRecency";
            // 
            // nudRecency
            // 
            this.nudRecency.DecimalPlaces = 1;
            this.nudRecency.Increment = new decimal(new int[] { 1, 0, 0, 65536 });
            this.nudRecency.Location = new System.Drawing.Point(290, 70);
            this.nudRecency.Maximum = new decimal(new int[] { 10, 0, 0, 0 });
            this.nudRecency.Minimum = new decimal(new int[] { 1, 0, 0, 0 });
            this.nudRecency.Size = new System.Drawing.Size(110, 25);
            this.nudRecency.Name = "nudRecency";
            // 
            // lblRecencyHelp
            // 
            this.lblRecencyHelp.Location = new System.Drawing.Point(290, 100);
            this.lblRecencyHelp.Size = new System.Drawing.Size(240, 34);
            this.lblRecencyHelp.Tag = "hint";
            this.lblRecencyHelp.Text = "Overdue after 1.5 × the customer's usual time between purchases.";
            this.lblRecencyHelp.Name = "lblRecencyHelp";
            // 
            // lblLost
            // 
            this.lblLost.AutoSize = true;
            this.lblLost.Location = new System.Drawing.Point(556, 46);
            this.lblLost.Size = new System.Drawing.Size(175, 17);
            this.lblLost.Tag = "field";
            this.lblLost.Text = "Lost after (× usual time)";
            this.lblLost.Name = "lblLost";
            // 
            // nudLost
            // 
            this.nudLost.DecimalPlaces = 1;
            this.nudLost.Increment = new decimal(new int[] { 1, 0, 0, 65536 });
            this.nudLost.Location = new System.Drawing.Point(556, 70);
            this.nudLost.Maximum = new decimal(new int[] { 10, 0, 0, 0 });
            this.nudLost.Minimum = new decimal(new int[] { 1, 0, 0, 0 });
            this.nudLost.Size = new System.Drawing.Size(110, 25);
            this.nudLost.Name = "nudLost";
            // 
            // lblLostHelp
            // 
            this.lblLostHelp.Location = new System.Drawing.Point(556, 100);
            this.lblLostHelp.Size = new System.Drawing.Size(240, 34);
            this.lblLostHelp.Tag = "hint";
            this.lblLostHelp.Text = "Lost after 3.0 × their usual time between purchases.";
            this.lblLostHelp.Name = "lblLostHelp";
            // 
            // lblMinPurchases
            // 
            this.lblMinPurchases.AutoSize = true;
            this.lblMinPurchases.Location = new System.Drawing.Point(290, 138);
            this.lblMinPurchases.Size = new System.Drawing.Size(189, 17);
            this.lblMinPurchases.Tag = "field";
            this.lblMinPurchases.Text = "Own pattern from (receipts)";
            this.lblMinPurchases.Name = "lblMinPurchases";
            // 
            // nudMinPurchases
            // 
            this.nudMinPurchases.Location = new System.Drawing.Point(290, 162);
            this.nudMinPurchases.Maximum = new decimal(new int[] { 50, 0, 0, 0 });
            this.nudMinPurchases.Minimum = new decimal(new int[] { 2, 0, 0, 0 });
            this.nudMinPurchases.Size = new System.Drawing.Size(110, 25);
            this.nudMinPurchases.Name = "nudMinPurchases";
            // 
            // lblMinPurchasesHelp
            // 
            this.lblMinPurchasesHelp.Location = new System.Drawing.Point(290, 192);
            this.lblMinPurchasesHelp.Size = new System.Drawing.Size(240, 34);
            this.lblMinPurchasesHelp.Tag = "hint";
            this.lblMinPurchasesHelp.Text = "With this many receipts, use the customer's own average gap.";
            this.lblMinPurchasesHelp.Name = "lblMinPurchasesHelp";
            // 
            // lblDefaultCycle
            // 
            this.lblDefaultCycle.AutoSize = true;
            this.lblDefaultCycle.Location = new System.Drawing.Point(556, 138);
            this.lblDefaultCycle.Size = new System.Drawing.Size(175, 17);
            this.lblDefaultCycle.Tag = "field";
            this.lblDefaultCycle.Text = "Default usual time (days)";
            this.lblDefaultCycle.Name = "lblDefaultCycle";
            // 
            // nudDefaultCycle
            // 
            this.nudDefaultCycle.Location = new System.Drawing.Point(556, 162);
            this.nudDefaultCycle.Maximum = new decimal(new int[] { 3650, 0, 0, 0 });
            this.nudDefaultCycle.Minimum = new decimal(new int[] { 1, 0, 0, 0 });
            this.nudDefaultCycle.Size = new System.Drawing.Size(110, 25);
            this.nudDefaultCycle.Name = "nudDefaultCycle";
            // 
            // lblDefaultCycleHelp
            // 
            this.lblDefaultCycleHelp.Location = new System.Drawing.Point(556, 192);
            this.lblDefaultCycleHelp.Size = new System.Drawing.Size(240, 34);
            this.lblDefaultCycleHelp.Tag = "hint";
            this.lblDefaultCycleHelp.Text = "Used when there is no personal or category pattern.";
            this.lblDefaultCycleHelp.Name = "lblDefaultCycleHelp";
            // 
            // lblMinCycle
            // 
            this.lblMinCycle.AutoSize = true;
            this.lblMinCycle.Location = new System.Drawing.Point(290, 230);
            this.lblMinCycle.Size = new System.Drawing.Size(182, 17);
            this.lblMinCycle.Tag = "field";
            this.lblMinCycle.Text = "Shortest usual time (days)";
            this.lblMinCycle.Name = "lblMinCycle";
            // 
            // nudMinCycle
            // 
            this.nudMinCycle.Location = new System.Drawing.Point(290, 254);
            this.nudMinCycle.Maximum = new decimal(new int[] { 3650, 0, 0, 0 });
            this.nudMinCycle.Minimum = new decimal(new int[] { 1, 0, 0, 0 });
            this.nudMinCycle.Size = new System.Drawing.Size(110, 25);
            this.nudMinCycle.Name = "nudMinCycle";
            // 
            // lblMinCycleHelp
            // 
            this.lblMinCycleHelp.Location = new System.Drawing.Point(290, 284);
            this.lblMinCycleHelp.Size = new System.Drawing.Size(240, 34);
            this.lblMinCycleHelp.Tag = "hint";
            this.lblMinCycleHelp.Text = "The usual time is never shorter than this.";
            this.lblMinCycleHelp.Name = "lblMinCycleHelp";
            // 
            // lblEngagement
            // 
            this.lblEngagement.AutoSize = true;
            this.lblEngagement.Location = new System.Drawing.Point(556, 230);
            this.lblEngagement.Size = new System.Drawing.Size(196, 17);
            this.lblEngagement.Tag = "field";
            this.lblEngagement.Text = "Recent contact window (days)";
            this.lblEngagement.Name = "lblEngagement";
            // 
            // nudEngagement
            // 
            this.nudEngagement.Location = new System.Drawing.Point(556, 254);
            this.nudEngagement.Maximum = new decimal(new int[] { 3650, 0, 0, 0 });
            this.nudEngagement.Minimum = new decimal(new int[] { 1, 0, 0, 0 });
            this.nudEngagement.Size = new System.Drawing.Size(110, 25);
            this.nudEngagement.Name = "nudEngagement";
            // 
            // lblEngagementHelp
            // 
            this.lblEngagementHelp.Location = new System.Drawing.Point(556, 284);
            this.lblEngagementHelp.Size = new System.Drawing.Size(240, 34);
            this.lblEngagementHelp.Tag = "hint";
            this.lblEngagementHelp.Text = "Any contact this recent keeps them off Overdue.";
            this.lblEngagementHelp.Name = "lblEngagementHelp";
            // 
            // lblRatingWindow
            // 
            this.lblRatingWindow.AutoSize = true;
            this.lblRatingWindow.Location = new System.Drawing.Point(290, 322);
            this.lblRatingWindow.Size = new System.Drawing.Size(112, 17);
            this.lblRatingWindow.Tag = "field";
            this.lblRatingWindow.Text = "Ratings averaged";
            this.lblRatingWindow.Name = "lblRatingWindow";
            // 
            // nudRatingWindow
            // 
            this.nudRatingWindow.Location = new System.Drawing.Point(290, 346);
            this.nudRatingWindow.Maximum = new decimal(new int[] { 50, 0, 0, 0 });
            this.nudRatingWindow.Minimum = new decimal(new int[] { 1, 0, 0, 0 });
            this.nudRatingWindow.Size = new System.Drawing.Size(110, 25);
            this.nudRatingWindow.Name = "nudRatingWindow";
            // 
            // lblRatingWindowHelp
            // 
            this.lblRatingWindowHelp.Location = new System.Drawing.Point(290, 376);
            this.lblRatingWindowHelp.Size = new System.Drawing.Size(240, 34);
            this.lblRatingWindowHelp.Tag = "hint";
            this.lblRatingWindowHelp.Text = "How many of the latest ratings are averaged.";
            this.lblRatingWindowHelp.Name = "lblRatingWindowHelp";
            // 
            // lblLowRating
            // 
            this.lblLowRating.AutoSize = true;
            this.lblLowRating.Location = new System.Drawing.Point(556, 322);
            this.lblLowRating.Size = new System.Drawing.Size(112, 17);
            this.lblLowRating.Tag = "field";
            this.lblLowRating.Text = "Low rating below";
            this.lblLowRating.Name = "lblLowRating";
            // 
            // nudLowRating
            // 
            this.nudLowRating.DecimalPlaces = 1;
            this.nudLowRating.Increment = new decimal(new int[] { 1, 0, 0, 65536 });
            this.nudLowRating.Location = new System.Drawing.Point(556, 346);
            this.nudLowRating.Maximum = new decimal(new int[] { 5, 0, 0, 0 });
            this.nudLowRating.Minimum = new decimal(new int[] { 1, 0, 0, 0 });
            this.nudLowRating.Size = new System.Drawing.Size(110, 25);
            this.nudLowRating.Name = "nudLowRating";
            // 
            // lblLowRatingHelp
            // 
            this.lblLowRatingHelp.Location = new System.Drawing.Point(556, 376);
            this.lblLowRatingHelp.Size = new System.Drawing.Size(240, 34);
            this.lblLowRatingHelp.Tag = "hint";
            this.lblLowRatingHelp.Text = "At risk when that average is below this.";
            this.lblLowRatingHelp.Name = "lblLowRatingHelp";
            // 
            // lblNewDays
            // 
            this.lblNewDays.AutoSize = true;
            this.lblNewDays.Location = new System.Drawing.Point(290, 414);
            this.lblNewDays.Size = new System.Drawing.Size(161, 17);
            this.lblNewDays.Tag = "field";
            this.lblNewDays.Text = "New customer for (days)";
            this.lblNewDays.Name = "lblNewDays";
            // 
            // nudNewDays
            // 
            this.nudNewDays.Location = new System.Drawing.Point(290, 438);
            this.nudNewDays.Maximum = new decimal(new int[] { 3650, 0, 0, 0 });
            this.nudNewDays.Minimum = new decimal(new int[] { 1, 0, 0, 0 });
            this.nudNewDays.Size = new System.Drawing.Size(110, 25);
            this.nudNewDays.Name = "nudNewDays";
            // 
            // lblNewDaysHelp
            // 
            this.lblNewDaysHelp.Location = new System.Drawing.Point(290, 468);
            this.lblNewDaysHelp.Size = new System.Drawing.Size(240, 34);
            this.lblNewDaysHelp.Tag = "hint";
            this.lblNewDaysHelp.Text = "A first sale within this many days makes them New.";
            this.lblNewDaysHelp.Name = "lblNewDaysHelp";
            // 
            // lblRiskLive
            // 
            this.lblRiskLive.Location = new System.Drawing.Point(556, 414);
            this.lblRiskLive.Size = new System.Drawing.Size(240, 51);
            this.lblRiskLive.Tag = "card-title";
            this.lblRiskLive.Text = "";
            this.lblRiskLive.Name = "lblRiskLive";
            // 
            // ConfigureStoreSettingsView
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(96F, 96F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi;
            this.lblTitle.Text = "Store settings";
            this.lblSubtitle.Text = "Your own lists. Nothing here is built into the system.";
            this.Name = "ConfigureStoreSettingsView";
            this.Size = new System.Drawing.Size(1040, 600);
            this.Controls.Add(this.tabSettings);
            ((System.ComponentModel.ISupportInitialize)(this.nudFollowUp)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.nudComplaint)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.nudLowStock)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.nudRecency)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.nudLost)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.nudMinPurchases)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.nudDefaultCycle)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.nudMinCycle)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.nudEngagement)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.nudRatingWindow)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.nudLowRating)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.nudNewDays)).EndInit();
            this.tabSettings.ResumeLayout(false);
            this.tabCategories.ResumeLayout(false);
            this.tabCategories.PerformLayout();
            this.tabComplaintTypes.ResumeLayout(false);
            this.tabComplaintTypes.PerformLayout();
            this.tabFields.ResumeLayout(false);
            this.tabFields.PerformLayout();
            this.tabRetentionTypes.ResumeLayout(false);
            this.tabRetentionTypes.PerformLayout();
            this.tabThresholds.ResumeLayout(false);
            this.tabEmail.ResumeLayout(false);
            this.tabThresholds.PerformLayout();
            this.pnlThresholds.ResumeLayout(false);
            this.pnlThresholds.PerformLayout();
            this.ResumeLayout(false);
            this.PerformLayout();
        }

        #endregion

        private Aperture_CRM.Views.Shared.Components.TabStrip tabSettings;
        private System.Windows.Forms.TabPage tabCategories;
        private Aperture_CRM.Views.AdminClient.StoreAdministration.ConfigureStoreSettings.ListEditor editCategories;
        private System.Windows.Forms.TabPage tabComplaintTypes;
        private Aperture_CRM.Views.AdminClient.StoreAdministration.ConfigureStoreSettings.ListEditor editComplaintTypes;
        private System.Windows.Forms.TabPage tabFields;
        private Aperture_CRM.Views.AdminClient.StoreAdministration.ConfigureStoreSettings.ListEditor editFields;
        private System.Windows.Forms.TabPage tabRetentionTypes;
        private Aperture_CRM.Views.AdminClient.StoreAdministration.ConfigureStoreSettings.ListEditor editRetentionTypes;
        private System.Windows.Forms.TabPage tabThresholds;
        private System.Windows.Forms.TabPage tabEmail;
        private Aperture_CRM.Views.AdminClient.StoreAdministration.ConfigureStoreSettings.EmailSettingsPanel pnlEmail;
        private System.Windows.Forms.Panel pnlThresholds;
        private System.Windows.Forms.Label lblSecFollowUps;
        private System.Windows.Forms.Label lblFollowUp;
        private System.Windows.Forms.NumericUpDown nudFollowUp;
        private System.Windows.Forms.Label lblFollowUpHelp;
        private System.Windows.Forms.Label lblComplaint;
        private System.Windows.Forms.NumericUpDown nudComplaint;
        private System.Windows.Forms.Label lblComplaintHelp;
        private System.Windows.Forms.Label lblSecStock;
        private System.Windows.Forms.Label lblLowStock;
        private System.Windows.Forms.NumericUpDown nudLowStock;
        private System.Windows.Forms.Label lblLowStockHelp;
        private System.Windows.Forms.Button btnSaveThresholds;
        private System.Windows.Forms.Label lblThresholdsMessage;
        private System.Windows.Forms.Label lblSecAtRisk;
        private System.Windows.Forms.Label lblRecency;
        private System.Windows.Forms.NumericUpDown nudRecency;
        private System.Windows.Forms.Label lblRecencyHelp;
        private System.Windows.Forms.Label lblLost;
        private System.Windows.Forms.NumericUpDown nudLost;
        private System.Windows.Forms.Label lblLostHelp;
        private System.Windows.Forms.Label lblMinPurchases;
        private System.Windows.Forms.NumericUpDown nudMinPurchases;
        private System.Windows.Forms.Label lblMinPurchasesHelp;
        private System.Windows.Forms.Label lblDefaultCycle;
        private System.Windows.Forms.NumericUpDown nudDefaultCycle;
        private System.Windows.Forms.Label lblDefaultCycleHelp;
        private System.Windows.Forms.Label lblMinCycle;
        private System.Windows.Forms.NumericUpDown nudMinCycle;
        private System.Windows.Forms.Label lblMinCycleHelp;
        private System.Windows.Forms.Label lblEngagement;
        private System.Windows.Forms.NumericUpDown nudEngagement;
        private System.Windows.Forms.Label lblEngagementHelp;
        private System.Windows.Forms.Label lblRatingWindow;
        private System.Windows.Forms.NumericUpDown nudRatingWindow;
        private System.Windows.Forms.Label lblRatingWindowHelp;
        private System.Windows.Forms.Label lblLowRating;
        private System.Windows.Forms.NumericUpDown nudLowRating;
        private System.Windows.Forms.Label lblLowRatingHelp;
        private System.Windows.Forms.Label lblNewDays;
        private System.Windows.Forms.NumericUpDown nudNewDays;
        private System.Windows.Forms.Label lblNewDaysHelp;
        private System.Windows.Forms.Label lblRiskLive;
    }
}
