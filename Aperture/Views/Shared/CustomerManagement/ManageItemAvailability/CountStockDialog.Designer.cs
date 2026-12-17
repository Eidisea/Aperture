namespace Aperture_CRM.Views.Shared.CustomerManagement.ManageItemAvailability
{
    partial class CountStockDialog
    {
        #region Windows Form Designer generated code

        private void InitializeComponent()
        {
            this.lblItem = new System.Windows.Forms.Label();
            this.cboItem = new Aperture_CRM.Views.Shared.Components.SearchPicker();
            this.errItem = new System.Windows.Forms.Label();
            this.lblCount = new System.Windows.Forms.Label();
            this.nudCount = new System.Windows.Forms.NumericUpDown();
            this.lblHelp = new System.Windows.Forms.Label();
            this.lblNow = new System.Windows.Forms.Label();
            this.pnlWaiting = new System.Windows.Forms.Panel();
            this.lblWaiting = new System.Windows.Forms.Label();
            ((System.ComponentModel.ISupportInitialize)(this.nudCount)).BeginInit();
            this.pnlWaiting.SuspendLayout();
            this.SuspendLayout();
            // 
            // lblItem
            // 
            this.lblItem.AutoSize = true;
            this.lblItem.Location = new System.Drawing.Point(24, 8);
            this.lblItem.Size = new System.Drawing.Size(28, 17);
            this.lblItem.Tag = "field";
            this.lblItem.Text = "Item";
            this.lblItem.Name = "lblItem";
            // 
            // cboItem
            // 
            this.cboItem.AccessibleDescription = "Search items";
            this.cboItem.Location = new System.Drawing.Point(24, 32);
            this.cboItem.Size = new System.Drawing.Size(472, 25);
            this.cboItem.Tag = "picker";
            this.cboItem.Name = "cboItem";
            this.cboItem.SelectedIndexChanged += new System.EventHandler(this.cboItem_SelectedIndexChanged);
            // 
            // errItem
            // 
            this.errItem.AutoSize = true;
            this.errItem.Location = new System.Drawing.Point(24, 62);
            this.errItem.Size = new System.Drawing.Size(20, 17);
            this.errItem.Tag = "field-error";
            this.errItem.Text = "";
            this.errItem.Name = "errItem";
            // 
            // lblCount
            // 
            this.lblCount.AutoSize = true;
            this.lblCount.Location = new System.Drawing.Point(24, 84);
            this.lblCount.Size = new System.Drawing.Size(105, 17);
            this.lblCount.Tag = "field";
            this.lblCount.Text = "Counted on hand";
            this.lblCount.Name = "lblCount";
            // 
            // nudCount
            // 
            this.nudCount.Location = new System.Drawing.Point(24, 108);
            this.nudCount.Maximum = new decimal(new int[] { 100000, 0, 0, 0 });
            this.nudCount.Size = new System.Drawing.Size(140, 25);
            this.nudCount.Name = "nudCount";
            // 
            // lblHelp
            // 
            this.lblHelp.Location = new System.Drawing.Point(24, 140);
            this.lblHelp.Size = new System.Drawing.Size(472, 17);
            this.lblHelp.Tag = "hint";
            this.lblHelp.Text = "Enter what is on the shelf now.";
            this.lblHelp.Name = "lblHelp";
            // 
            // lblNow
            // 
            this.lblNow.Location = new System.Drawing.Point(24, 160);
            this.lblNow.Size = new System.Drawing.Size(472, 17);
            this.lblNow.Tag = "hint";
            this.lblNow.Text = "";
            this.lblNow.Name = "lblNow";
            // 
            // pnlWaiting
            // 
            this.pnlWaiting.Controls.Add(this.lblWaiting);
            this.pnlWaiting.Location = new System.Drawing.Point(24, 188);
            this.pnlWaiting.Size = new System.Drawing.Size(472, 40);
            this.pnlWaiting.Tag = "callout-info";
            this.pnlWaiting.Visible = false;
            this.pnlWaiting.Name = "pnlWaiting";
            // 
            // lblWaiting
            // 
            this.lblWaiting.Location = new System.Drawing.Point(10, 4);
            this.lblWaiting.Size = new System.Drawing.Size(452, 32);
            this.lblWaiting.Text = "";
            this.lblWaiting.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            this.lblWaiting.Name = "lblWaiting";
            // 
            // CountStockDialog
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(96F, 96F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi;
            this.ClientSize = new System.Drawing.Size(520, 380);
            this.btnSave.Text = "Save count";
            this.lblTitle.Text = "Count stock";
            this.lblSubtitle.Text = "After a delivery or a shelf count.";
            this.Name = "CountStockDialog";
            this.Text = "Count stock";
            this.pnlFields.Controls.Add(this.lblItem);
            this.pnlFields.Controls.Add(this.cboItem);
            this.pnlFields.Controls.Add(this.errItem);
            this.pnlFields.Controls.Add(this.lblCount);
            this.pnlFields.Controls.Add(this.nudCount);
            this.pnlFields.Controls.Add(this.lblHelp);
            this.pnlFields.Controls.Add(this.lblNow);
            this.pnlFields.Controls.Add(this.pnlWaiting);
            ((System.ComponentModel.ISupportInitialize)(this.nudCount)).EndInit();
            this.pnlWaiting.ResumeLayout(false);
            this.pnlWaiting.PerformLayout();
            this.ResumeLayout(false);
            this.PerformLayout();
        }

        #endregion

        private System.Windows.Forms.Label lblItem;
        private Aperture_CRM.Views.Shared.Components.SearchPicker cboItem;
        private System.Windows.Forms.Label errItem;
        private System.Windows.Forms.Label lblCount;
        private System.Windows.Forms.NumericUpDown nudCount;
        private System.Windows.Forms.Label lblHelp;
        private System.Windows.Forms.Label lblNow;
        private System.Windows.Forms.Panel pnlWaiting;
        private System.Windows.Forms.Label lblWaiting;
    }
}
