namespace Aperture_CRM.Views.Shared.CustomerManagement.RecordCustomerTransaction
{
    partial class SalePanel
    {
        #region Component Designer generated code

        private void InitializeComponent()
        {
            System.Windows.Forms.DataGridViewCellStyle dataGridViewCellStyle1 = new System.Windows.Forms.DataGridViewCellStyle();
            System.Windows.Forms.DataGridViewCellStyle dataGridViewCellStyle2 = new System.Windows.Forms.DataGridViewCellStyle();
            this.btnVoid = new System.Windows.Forms.Button();
            this.btnCustomer = new System.Windows.Forms.Button();
            this.pnlVoided = new System.Windows.Forms.Panel();
            this.lblVoided = new System.Windows.Forms.Label();
            this.pnlInfo = new System.Windows.Forms.Panel();
            this.lblSecItems = new System.Windows.Forms.Label();
            this.dgvLines = new System.Windows.Forms.DataGridView();
            this.colItem = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colQty = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.colAmount = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.pnlTotal = new System.Windows.Forms.Panel();
            this.lblTotalCaption = new System.Windows.Forms.Label();
            this.lblTotal = new System.Windows.Forms.Label();
            this.lblRecorded = new System.Windows.Forms.Label();
            ((System.ComponentModel.ISupportInitialize)(this.dgvLines)).BeginInit();
            this.pnlVoided.SuspendLayout();
            this.pnlTotal.SuspendLayout();
            this.SuspendLayout();
            // 
            // btnVoid
            // 
            this.btnVoid.Size = new System.Drawing.Size(96, 32);
            this.btnVoid.Tag = "danger";
            this.btnVoid.Text = "Void sale";
            this.btnVoid.Name = "btnVoid";
            this.btnVoid.Click += new System.EventHandler(this.btnVoid_Click);
            // 
            // btnCustomer
            // 
            this.btnCustomer.Size = new System.Drawing.Size(150, 32);
            this.btnCustomer.Tag = "ghost";
            this.btnCustomer.Text = "Open customer";
            this.btnCustomer.Name = "btnCustomer";
            this.btnCustomer.Click += new System.EventHandler(this.btnCustomer_Click);
            // 
            // pnlVoided
            // 
            this.pnlVoided.Controls.Add(this.lblVoided);
            this.pnlVoided.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left) | System.Windows.Forms.AnchorStyles.Right));
            this.pnlVoided.Location = new System.Drawing.Point(18, 16);
            this.pnlVoided.Size = new System.Drawing.Size(404, 40);
            this.pnlVoided.Tag = "callout";
            this.pnlVoided.Visible = false;
            this.pnlVoided.Name = "pnlVoided";
            // 
            // lblVoided
            // 
            this.lblVoided.Location = new System.Drawing.Point(10, 4);
            this.lblVoided.Size = new System.Drawing.Size(384, 32);
            this.lblVoided.Text = "";
            this.lblVoided.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            this.lblVoided.Name = "lblVoided";
            // 
            // pnlInfo
            // 
            this.pnlInfo.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left) | System.Windows.Forms.AnchorStyles.Right));
            this.pnlInfo.Location = new System.Drawing.Point(18, 16);
            this.pnlInfo.Size = new System.Drawing.Size(404, 72);
            this.pnlInfo.Tag = "kv";
            this.pnlInfo.Name = "pnlInfo";
            // 
            // lblSecItems
            // 
            this.lblSecItems.AutoSize = true;
            this.lblSecItems.Location = new System.Drawing.Point(18, 104);
            this.lblSecItems.Size = new System.Drawing.Size(35, 17);
            this.lblSecItems.Tag = "section-label";
            this.lblSecItems.Text = "Items";
            this.lblSecItems.Name = "lblSecItems";
            // 
            // dgvLines
            // 
            this.dgvLines.Columns.AddRange(new System.Windows.Forms.DataGridViewColumn[] {
            this.colItem,
            this.colQty,
            this.colAmount});
            this.dgvLines.AccessibleDescription = "No items on this receipt.";
            this.dgvLines.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left) | System.Windows.Forms.AnchorStyles.Right));
            this.dgvLines.ColumnHeadersVisible = false;
            this.dgvLines.Location = new System.Drawing.Point(18, 126);
            this.dgvLines.Size = new System.Drawing.Size(404, 150);
            this.dgvLines.Name = "dgvLines";
            // 
            // colItem
            // 
            this.colItem.DataPropertyName = "ItemName";
            this.colItem.FillWeight = 220F;
            this.colItem.Name = "colItem";
            this.colItem.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            // 
            // colQty
            // 
            this.colQty.DataPropertyName = "Quantity";
            dataGridViewCellStyle1.Alignment = System.Windows.Forms.DataGridViewContentAlignment.MiddleRight;
            this.colQty.DefaultCellStyle = dataGridViewCellStyle1;
            this.colQty.FillWeight = 40F;
            this.colQty.Name = "colQty";
            this.colQty.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            // 
            // colAmount
            // 
            this.colAmount.DataPropertyName = "Amount";
            dataGridViewCellStyle2.Alignment = System.Windows.Forms.DataGridViewContentAlignment.MiddleRight;
            dataGridViewCellStyle2.Format = "\u20B1#,##0.00";
            this.colAmount.DefaultCellStyle = dataGridViewCellStyle2;
            this.colAmount.FillWeight = 90F;
            this.colAmount.Name = "colAmount";
            this.colAmount.SortMode = System.Windows.Forms.DataGridViewColumnSortMode.NotSortable;
            // 
            // pnlTotal
            // 
            this.pnlTotal.Controls.Add(this.lblTotalCaption);
            this.pnlTotal.Controls.Add(this.lblTotal);
            this.pnlTotal.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left) | System.Windows.Forms.AnchorStyles.Right));
            this.pnlTotal.Location = new System.Drawing.Point(18, 284);
            this.pnlTotal.Size = new System.Drawing.Size(404, 44);
            this.pnlTotal.Tag = "total-row";
            this.pnlTotal.Name = "pnlTotal";
            // 
            // lblTotalCaption
            // 
            this.lblTotalCaption.AutoSize = true;
            this.lblTotalCaption.Location = new System.Drawing.Point(0, 14);
            this.lblTotalCaption.Size = new System.Drawing.Size(35, 17);
            this.lblTotalCaption.Tag = "total-caption";
            this.lblTotalCaption.Text = "Total";
            this.lblTotalCaption.Name = "lblTotalCaption";
            // 
            // lblTotal
            // 
            this.lblTotal.Anchor = ((System.Windows.Forms.AnchorStyles)(System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right));
            this.lblTotal.Location = new System.Drawing.Point(204, 8);
            this.lblTotal.Size = new System.Drawing.Size(200, 28);
            this.lblTotal.Tag = "total-value";
            this.lblTotal.Text = "₱0.00";
            this.lblTotal.TextAlign = System.Drawing.ContentAlignment.MiddleRight;
            this.lblTotal.Name = "lblTotal";
            // 
            // lblRecorded
            // 
            this.lblRecorded.Location = new System.Drawing.Point(18, 336);
            this.lblRecorded.Size = new System.Drawing.Size(404, 34);
            this.lblRecorded.Tag = "hint";
            this.lblRecorded.Text = "";
            this.lblRecorded.Name = "lblRecorded";
            // 
            // SalePanel
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(96F, 96F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi;
            this.Name = "SalePanel";
            this.flpActions.Controls.Add(this.btnVoid);
            this.flpActions.Controls.Add(this.btnCustomer);
            this.pnlBody.Controls.Add(this.pnlVoided);
            this.pnlBody.Controls.Add(this.pnlInfo);
            this.pnlBody.Controls.Add(this.lblSecItems);
            this.pnlBody.Controls.Add(this.dgvLines);
            this.pnlBody.Controls.Add(this.pnlTotal);
            this.pnlBody.Controls.Add(this.lblRecorded);
            ((System.ComponentModel.ISupportInitialize)(this.dgvLines)).EndInit();
            this.pnlVoided.ResumeLayout(false);
            this.pnlVoided.PerformLayout();
            this.pnlTotal.ResumeLayout(false);
            this.pnlTotal.PerformLayout();
            this.ResumeLayout(false);
            this.PerformLayout();
        }

        #endregion

        private System.Windows.Forms.Button btnVoid;
        private System.Windows.Forms.Button btnCustomer;
        private System.Windows.Forms.Panel pnlVoided;
        private System.Windows.Forms.Label lblVoided;
        private System.Windows.Forms.Panel pnlInfo;
        private System.Windows.Forms.Label lblSecItems;
        private System.Windows.Forms.DataGridView dgvLines;
        private System.Windows.Forms.DataGridViewTextBoxColumn colItem;
        private System.Windows.Forms.DataGridViewTextBoxColumn colQty;
        private System.Windows.Forms.DataGridViewTextBoxColumn colAmount;
        private System.Windows.Forms.Panel pnlTotal;
        private System.Windows.Forms.Label lblTotalCaption;
        private System.Windows.Forms.Label lblTotal;
        private System.Windows.Forms.Label lblRecorded;
    }
}
