namespace Aperture_CRM.Views.Shared
{
    partial class HomeView
    {
        #region Component Designer generated code

        private void InitializeComponent()
        {
            this.btnRecordSale = new System.Windows.Forms.Button();
            this.btnLogInteraction = new System.Windows.Forms.Button();
            this.tlpBody = new System.Windows.Forms.TableLayoutPanel();
            this.pnlNeeds = new System.Windows.Forms.Panel();
            this.dgvNeeds = new System.Windows.Forms.DataGridView();
            this.pnlNeedsFoot = new System.Windows.Forms.Panel();
            this.lblNeedsSort = new System.Windows.Forms.Label();
            this.lblNeedsMore = new System.Windows.Forms.Label();
            this.pnlNeedsHead = new System.Windows.Forms.Panel();
            this.lblNeedsTitle = new System.Windows.Forms.Label();
            this.lblNeedsCount = new System.Windows.Forms.Label();
            this.lblNeedsLink = new System.Windows.Forms.Label();
            this.pnlSales = new System.Windows.Forms.Panel();
            this.dgvSales = new System.Windows.Forms.DataGridView();
            this.pnlSalesFoot = new System.Windows.Forms.Panel();
            this.lblSalesTotalCaption = new System.Windows.Forms.Label();
            this.lblSalesTotal = new System.Windows.Forms.Label();
            this.pnlSalesHead = new System.Windows.Forms.Panel();
            this.lblSalesTitle = new System.Windows.Forms.Label();
            this.lblSalesCount = new System.Windows.Forms.Label();
            this.lblSalesLink = new System.Windows.Forms.Label();
            this.pnlBigNums = new System.Windows.Forms.Panel();
            ((System.ComponentModel.ISupportInitialize)(this.dgvNeeds)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.dgvSales)).BeginInit();
            this.tlpBody.SuspendLayout();
            this.pnlNeeds.SuspendLayout();
            this.pnlNeedsFoot.SuspendLayout();
            this.pnlNeedsHead.SuspendLayout();
            this.pnlSales.SuspendLayout();
            this.pnlSalesFoot.SuspendLayout();
            this.pnlSalesHead.SuspendLayout();
            this.SuspendLayout();
            // 
            // btnRecordSale
            // 
            this.btnRecordSale.Size = new System.Drawing.Size(128, 36);
            this.btnRecordSale.Tag = "primary";
            this.btnRecordSale.Text = "Record sale";
            this.btnRecordSale.Name = "btnRecordSale";
            this.btnRecordSale.Click += new System.EventHandler(this.btnRecordSale_Click);
            // 
            // btnLogInteraction
            // 
            this.btnLogInteraction.Size = new System.Drawing.Size(140, 36);
            this.btnLogInteraction.Tag = "secondary";
            this.btnLogInteraction.Text = "Log interaction";
            this.btnLogInteraction.Name = "btnLogInteraction";
            this.btnLogInteraction.Click += new System.EventHandler(this.btnLogInteraction_Click);
            // 
            // tlpBody
            // 
            this.tlpBody.Controls.Add(this.pnlNeeds, 0, 0);
            this.tlpBody.Controls.Add(this.pnlSales, 1, 0);
            this.tlpBody.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 69F));
            this.tlpBody.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 31F));
            this.tlpBody.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.tlpBody.ColumnCount = 2;
            this.tlpBody.Dock = System.Windows.Forms.DockStyle.Fill;
            this.tlpBody.Location = new System.Drawing.Point(20, 168);
            this.tlpBody.RowCount = 1;
            this.tlpBody.Size = new System.Drawing.Size(860, 412);
            this.tlpBody.Name = "tlpBody";
            // 
            // pnlNeeds
            // 
            this.pnlNeeds.Controls.Add(this.dgvNeeds);
            this.pnlNeeds.Controls.Add(this.pnlNeedsFoot);
            this.pnlNeeds.Controls.Add(this.pnlNeedsHead);
            this.pnlNeeds.Dock = System.Windows.Forms.DockStyle.Fill;
            this.pnlNeeds.Location = new System.Drawing.Point(0, 0);
            this.pnlNeeds.Size = new System.Drawing.Size(590, 412);
            this.pnlNeeds.Tag = "card";
            this.pnlNeeds.Name = "pnlNeeds";
            // 
            // dgvNeeds
            // 
            this.dgvNeeds.AccessibleDescription = "You're all caught up. New follow-ups will appear here.";
            this.dgvNeeds.Dock = System.Windows.Forms.DockStyle.Fill;
            this.dgvNeeds.Location = new System.Drawing.Point(12, 52);
            this.dgvNeeds.Size = new System.Drawing.Size(566, 300);
            this.dgvNeeds.Name = "dgvNeeds";
            this.dgvNeeds.CellClick += new System.Windows.Forms.DataGridViewCellEventHandler(this.dgvNeeds_CellClick);
            // 
            // pnlNeedsFoot
            // 
            this.pnlNeedsFoot.Controls.Add(this.lblNeedsSort);
            this.pnlNeedsFoot.Controls.Add(this.lblNeedsMore);
            this.pnlNeedsFoot.Dock = System.Windows.Forms.DockStyle.Bottom;
            this.pnlNeedsFoot.Location = new System.Drawing.Point(12, 360);
            this.pnlNeedsFoot.Size = new System.Drawing.Size(566, 32);
            this.pnlNeedsFoot.Name = "pnlNeedsFoot";
            // 
            // lblNeedsSort
            // 
            this.lblNeedsSort.AutoSize = true;
            this.lblNeedsSort.Location = new System.Drawing.Point(4, 8);
            this.lblNeedsSort.Size = new System.Drawing.Size(20, 17);
            this.lblNeedsSort.Tag = "hint";
            this.lblNeedsSort.Text = "";
            this.lblNeedsSort.Name = "lblNeedsSort";
            // 
            // lblNeedsMore
            // 
            this.lblNeedsMore.Anchor = ((System.Windows.Forms.AnchorStyles)(System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right));
            this.lblNeedsMore.Location = new System.Drawing.Point(380, 8);
            this.lblNeedsMore.Size = new System.Drawing.Size(182, 18);
            this.lblNeedsMore.Tag = "link";
            this.lblNeedsMore.Text = "";
            this.lblNeedsMore.Name = "lblNeedsMore";
            this.lblNeedsMore.Click += new System.EventHandler(this.lblNeedsMore_Click);
            // 
            // pnlNeedsHead
            // 
            this.pnlNeedsHead.Controls.Add(this.lblNeedsTitle);
            this.pnlNeedsHead.Controls.Add(this.lblNeedsCount);
            this.pnlNeedsHead.Controls.Add(this.lblNeedsLink);
            this.pnlNeedsHead.Dock = System.Windows.Forms.DockStyle.Top;
            this.pnlNeedsHead.Location = new System.Drawing.Point(12, 12);
            this.pnlNeedsHead.Size = new System.Drawing.Size(600, 40);
            this.pnlNeedsHead.Name = "pnlNeedsHead";
            // 
            // lblNeedsTitle
            // 
            this.lblNeedsTitle.AutoSize = true;
            this.lblNeedsTitle.Location = new System.Drawing.Point(4, 10);
            this.lblNeedsTitle.Size = new System.Drawing.Size(105, 17);
            this.lblNeedsTitle.Tag = "card-title";
            this.lblNeedsTitle.Text = "Needs you today";
            this.lblNeedsTitle.Name = "lblNeedsTitle";
            // 
            // lblNeedsCount
            // 
            this.lblNeedsCount.Location = new System.Drawing.Point(150, 11);
            this.lblNeedsCount.Size = new System.Drawing.Size(30, 18);
            this.lblNeedsCount.Tag = "count-chip";
            this.lblNeedsCount.Text = "";
            this.lblNeedsCount.Name = "lblNeedsCount";
            // 
            // lblNeedsLink
            // 
            this.lblNeedsLink.Anchor = ((System.Windows.Forms.AnchorStyles)(System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right));
            this.lblNeedsLink.Location = new System.Drawing.Point(480, 11);
            this.lblNeedsLink.Size = new System.Drawing.Size(116, 18);
            this.lblNeedsLink.Tag = "link";
            this.lblNeedsLink.Text = "Open";
            this.lblNeedsLink.Name = "lblNeedsLink";
            this.lblNeedsLink.Click += new System.EventHandler(this.lblNeedsLink_Click);
            // 
            // pnlSales
            // 
            this.pnlSales.Controls.Add(this.dgvSales);
            this.pnlSales.Controls.Add(this.pnlSalesFoot);
            this.pnlSales.Controls.Add(this.pnlSalesHead);
            this.pnlSales.Dock = System.Windows.Forms.DockStyle.Fill;
            this.pnlSales.Location = new System.Drawing.Point(600, 0);
            this.pnlSales.Size = new System.Drawing.Size(260, 412);
            this.pnlSales.Tag = "card";
            this.pnlSales.Name = "pnlSales";
            // 
            // dgvSales
            // 
            this.dgvSales.AccessibleDescription = "No sales yet today.";
            this.dgvSales.ColumnHeadersVisible = false;
            this.dgvSales.Dock = System.Windows.Forms.DockStyle.Fill;
            this.dgvSales.Location = new System.Drawing.Point(12, 52);
            this.dgvSales.Size = new System.Drawing.Size(236, 300);
            this.dgvSales.Name = "dgvSales";
            this.dgvSales.CellClick += new System.Windows.Forms.DataGridViewCellEventHandler(this.dgvSales_CellClick);
            // 
            // pnlSalesFoot
            // 
            this.pnlSalesFoot.Controls.Add(this.lblSalesTotalCaption);
            this.pnlSalesFoot.Controls.Add(this.lblSalesTotal);
            this.pnlSalesFoot.Dock = System.Windows.Forms.DockStyle.Bottom;
            this.pnlSalesFoot.Location = new System.Drawing.Point(12, 360);
            this.pnlSalesFoot.Size = new System.Drawing.Size(236, 32);
            this.pnlSalesFoot.Name = "pnlSalesFoot";
            // 
            // lblSalesTotalCaption
            // 
            this.lblSalesTotalCaption.AutoSize = true;
            this.lblSalesTotalCaption.Location = new System.Drawing.Point(4, 8);
            this.lblSalesTotalCaption.Size = new System.Drawing.Size(77, 17);
            this.lblSalesTotalCaption.Tag = "hint";
            this.lblSalesTotalCaption.Text = "Total today";
            this.lblSalesTotalCaption.Name = "lblSalesTotalCaption";
            // 
            // lblSalesTotal
            // 
            this.lblSalesTotal.Anchor = ((System.Windows.Forms.AnchorStyles)(System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right));
            this.lblSalesTotal.Location = new System.Drawing.Point(100, 7);
            this.lblSalesTotal.Size = new System.Drawing.Size(132, 20);
            this.lblSalesTotal.Tag = "card-title";
            this.lblSalesTotal.Text = "";
            this.lblSalesTotal.TextAlign = System.Drawing.ContentAlignment.MiddleRight;
            this.lblSalesTotal.Name = "lblSalesTotal";
            // 
            // pnlSalesHead
            // 
            this.pnlSalesHead.Controls.Add(this.lblSalesTitle);
            this.pnlSalesHead.Controls.Add(this.lblSalesCount);
            this.pnlSalesHead.Controls.Add(this.lblSalesLink);
            this.pnlSalesHead.Dock = System.Windows.Forms.DockStyle.Top;
            this.pnlSalesHead.Location = new System.Drawing.Point(12, 12);
            this.pnlSalesHead.Size = new System.Drawing.Size(600, 40);
            this.pnlSalesHead.Name = "pnlSalesHead";
            // 
            // lblSalesTitle
            // 
            this.lblSalesTitle.AutoSize = true;
            this.lblSalesTitle.Location = new System.Drawing.Point(4, 10);
            this.lblSalesTitle.Size = new System.Drawing.Size(91, 17);
            this.lblSalesTitle.Tag = "card-title";
            this.lblSalesTitle.Text = "Today's sales";
            this.lblSalesTitle.Name = "lblSalesTitle";
            // 
            // lblSalesCount
            // 
            this.lblSalesCount.Location = new System.Drawing.Point(150, 11);
            this.lblSalesCount.Size = new System.Drawing.Size(30, 18);
            this.lblSalesCount.Tag = "count-chip";
            this.lblSalesCount.Text = "";
            this.lblSalesCount.Name = "lblSalesCount";
            // 
            // lblSalesLink
            // 
            this.lblSalesLink.Anchor = ((System.Windows.Forms.AnchorStyles)(System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right));
            this.lblSalesLink.Location = new System.Drawing.Point(480, 11);
            this.lblSalesLink.Size = new System.Drawing.Size(116, 18);
            this.lblSalesLink.Tag = "link";
            this.lblSalesLink.Text = "Open";
            this.lblSalesLink.Name = "lblSalesLink";
            this.lblSalesLink.Click += new System.EventHandler(this.lblSalesLink_Click);
            // 
            // pnlBigNums
            // 
            this.pnlBigNums.Dock = System.Windows.Forms.DockStyle.Top;
            this.pnlBigNums.Location = new System.Drawing.Point(20, 80);
            this.pnlBigNums.Size = new System.Drawing.Size(860, 80);
            this.pnlBigNums.Tag = "bignums";
            this.pnlBigNums.Name = "pnlBigNums";
            // 
            // HomeView
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(96F, 96F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi;
            this.lblTitle.Tag = "hero-title";
            this.lblSubtitle.Tag = "hero-subtitle";
            this.lblTitle.Text = "Good morning";
            this.lblSubtitle.Text = "Today";
            this.Name = "HomeView";
            this.Size = new System.Drawing.Size(900, 600);
            this.Controls.Add(this.tlpBody);
            this.Controls.Add(this.pnlBigNums);
            this.flpActions.Controls.Add(this.btnRecordSale);
            this.flpActions.Controls.Add(this.btnLogInteraction);
            ((System.ComponentModel.ISupportInitialize)(this.dgvNeeds)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.dgvSales)).EndInit();
            this.tlpBody.ResumeLayout(false);
            this.pnlNeeds.ResumeLayout(false);
            this.pnlNeeds.PerformLayout();
            this.pnlNeedsFoot.ResumeLayout(false);
            this.pnlNeedsFoot.PerformLayout();
            this.pnlNeedsHead.ResumeLayout(false);
            this.pnlNeedsHead.PerformLayout();
            this.pnlSales.ResumeLayout(false);
            this.pnlSales.PerformLayout();
            this.pnlSalesFoot.ResumeLayout(false);
            this.pnlSalesFoot.PerformLayout();
            this.pnlSalesHead.ResumeLayout(false);
            this.pnlSalesHead.PerformLayout();
            this.ResumeLayout(false);
            this.PerformLayout();
        }

        #endregion

        private System.Windows.Forms.Button btnRecordSale;
        private System.Windows.Forms.Button btnLogInteraction;
        private System.Windows.Forms.TableLayoutPanel tlpBody;
        private System.Windows.Forms.Panel pnlNeeds;
        private System.Windows.Forms.DataGridView dgvNeeds;
        private System.Windows.Forms.Panel pnlNeedsFoot;
        private System.Windows.Forms.Label lblNeedsSort;
        private System.Windows.Forms.Label lblNeedsMore;
        private System.Windows.Forms.Panel pnlNeedsHead;
        private System.Windows.Forms.Label lblNeedsTitle;
        private System.Windows.Forms.Label lblNeedsCount;
        private System.Windows.Forms.Label lblNeedsLink;
        private System.Windows.Forms.Panel pnlSales;
        private System.Windows.Forms.DataGridView dgvSales;
        private System.Windows.Forms.Panel pnlSalesFoot;
        private System.Windows.Forms.Label lblSalesTotalCaption;
        private System.Windows.Forms.Label lblSalesTotal;
        private System.Windows.Forms.Panel pnlSalesHead;
        private System.Windows.Forms.Label lblSalesTitle;
        private System.Windows.Forms.Label lblSalesCount;
        private System.Windows.Forms.Label lblSalesLink;
        private System.Windows.Forms.Panel pnlBigNums;
    }
}
