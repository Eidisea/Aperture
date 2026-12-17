namespace Aperture_CRM.Views.Shared.CustomerManagement.LogCustomerInteraction
{
    partial class InteractionPanel
    {
        #region Component Designer generated code

        private void InitializeComponent()
        {
            this.btnCustomer = new System.Windows.Forms.Button();
            this.btnRecordSale = new System.Windows.Forms.Button();
            this.pnlInfo = new System.Windows.Forms.Panel();
            this.lblSecHistory = new System.Windows.Forms.Label();
            this.pnlHistory = new System.Windows.Forms.Panel();
            this.lblSecChange = new System.Windows.Forms.Label();
            this.pnlManagerNote = new System.Windows.Forms.Panel();
            this.lblManagerNote = new System.Windows.Forms.Label();
            this.lblNext = new System.Windows.Forms.Label();
            this.cboNext = new System.Windows.Forms.ComboBox();
            this.lblConvertedReceiptNo = new System.Windows.Forms.Label();
            this.cboConvertedReceiptNo = new System.Windows.Forms.ComboBox();
            this.errConvertedReceiptNo = new System.Windows.Forms.Label();
            this.lblReceiptHelp = new System.Windows.Forms.Label();
            this.lblNotes = new System.Windows.Forms.Label();
            this.txtNotes = new System.Windows.Forms.TextBox();
            this.errNotes = new System.Windows.Forms.Label();
            this.pnlManagerNote.SuspendLayout();
            this.SuspendLayout();
            // 
            // btnCustomer
            // 
            this.btnCustomer.Location = new System.Drawing.Point(0, 0);
            this.btnCustomer.Size = new System.Drawing.Size(160, 32);
            this.btnCustomer.Tag = "ghost";
            this.btnCustomer.Text = "Open customer";
            this.btnCustomer.Name = "btnCustomer";
            this.btnCustomer.Click += new System.EventHandler(this.btnCustomer_Click);
            // 
            // btnRecordSale
            // 
            this.btnRecordSale.Location = new System.Drawing.Point(0, 0);
            this.btnRecordSale.Size = new System.Drawing.Size(112, 32);
            this.btnRecordSale.Tag = "secondary";
            this.btnRecordSale.Text = "Record sale";
            this.btnRecordSale.Name = "btnRecordSale";
            this.btnRecordSale.Click += new System.EventHandler(this.btnRecordSale_Click);
            // 
            // pnlInfo
            // 
            this.pnlInfo.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left) | System.Windows.Forms.AnchorStyles.Right));
            this.pnlInfo.Location = new System.Drawing.Point(18, 16);
            this.pnlInfo.Size = new System.Drawing.Size(404, 96);
            this.pnlInfo.Tag = "kv";
            this.pnlInfo.Name = "pnlInfo";
            // 
            // lblSecHistory
            // 
            this.lblSecHistory.AutoSize = true;
            this.lblSecHistory.Location = new System.Drawing.Point(18, 124);
            this.lblSecHistory.Size = new System.Drawing.Size(49, 17);
            this.lblSecHistory.Tag = "section-label";
            this.lblSecHistory.Text = "History";
            this.lblSecHistory.Name = "lblSecHistory";
            // 
            // pnlHistory
            // 
            this.pnlHistory.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left) | System.Windows.Forms.AnchorStyles.Right));
            this.pnlHistory.Location = new System.Drawing.Point(18, 146);
            this.pnlHistory.Size = new System.Drawing.Size(404, 110);
            this.pnlHistory.Tag = "timeline";
            this.pnlHistory.Name = "pnlHistory";
            // 
            // lblSecChange
            // 
            this.lblSecChange.AutoSize = true;
            this.lblSecChange.Location = new System.Drawing.Point(18, 268);
            this.lblSecChange.Size = new System.Drawing.Size(91, 17);
            this.lblSecChange.Tag = "section-label";
            this.lblSecChange.Text = "Change status";
            this.lblSecChange.Name = "lblSecChange";
            // 
            // pnlManagerNote
            // 
            this.pnlManagerNote.Controls.Add(this.lblManagerNote);
            this.pnlManagerNote.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left) | System.Windows.Forms.AnchorStyles.Right));
            this.pnlManagerNote.Location = new System.Drawing.Point(18, 290);
            this.pnlManagerNote.Size = new System.Drawing.Size(404, 40);
            this.pnlManagerNote.Tag = "callout";
            this.pnlManagerNote.Visible = false;
            this.pnlManagerNote.Name = "pnlManagerNote";
            // 
            // lblManagerNote
            // 
            this.lblManagerNote.Location = new System.Drawing.Point(10, 4);
            this.lblManagerNote.Size = new System.Drawing.Size(384, 32);
            this.lblManagerNote.Text = "Only a manager can resolve a high-priority complaint. Mark it in progress so they see it.";
            this.lblManagerNote.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            this.lblManagerNote.Name = "lblManagerNote";
            // 
            // lblNext
            // 
            this.lblNext.AutoSize = true;
            this.lblNext.Location = new System.Drawing.Point(18, 340);
            this.lblNext.Size = new System.Drawing.Size(70, 17);
            this.lblNext.Tag = "field";
            this.lblNext.Text = "New status";
            this.lblNext.Name = "lblNext";
            // 
            // cboNext
            // 
            this.cboNext.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left) | System.Windows.Forms.AnchorStyles.Right));
            this.cboNext.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cboNext.Location = new System.Drawing.Point(18, 364);
            this.cboNext.Size = new System.Drawing.Size(404, 25);
            this.cboNext.Name = "cboNext";
            this.cboNext.SelectionChangeCommitted += new System.EventHandler(this.cboNext_SelectionChangeCommitted);
            // 
            // lblConvertedReceiptNo
            // 
            this.lblConvertedReceiptNo.AutoSize = true;
            this.lblConvertedReceiptNo.Location = new System.Drawing.Point(18, 402);
            this.lblConvertedReceiptNo.Size = new System.Drawing.Size(150, 17);
            this.lblConvertedReceiptNo.Tag = "field";
            this.lblConvertedReceiptNo.Text = "The sale it became (optional)";
            this.lblConvertedReceiptNo.Visible = false;
            this.lblConvertedReceiptNo.Name = "lblConvertedReceiptNo";
            // 
            // cboConvertedReceiptNo
            // 
            this.cboConvertedReceiptNo.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left) | System.Windows.Forms.AnchorStyles.Right));
            this.cboConvertedReceiptNo.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cboConvertedReceiptNo.Location = new System.Drawing.Point(18, 426);
            this.cboConvertedReceiptNo.Size = new System.Drawing.Size(404, 25);
            this.cboConvertedReceiptNo.Visible = false;
            this.cboConvertedReceiptNo.Name = "cboConvertedReceiptNo";
            this.cboConvertedReceiptNo.SelectionChangeCommitted += new System.EventHandler(this.cboConvertedReceiptNo_SelectionChangeCommitted);
            // 
            // errConvertedReceiptNo
            // 
            this.errConvertedReceiptNo.AutoSize = true;
            this.errConvertedReceiptNo.Location = new System.Drawing.Point(18, 456);
            this.errConvertedReceiptNo.Size = new System.Drawing.Size(20, 17);
            this.errConvertedReceiptNo.Tag = "field-error";
            this.errConvertedReceiptNo.Text = "";
            this.errConvertedReceiptNo.Name = "errConvertedReceiptNo";
            // 
            // lblReceiptHelp
            // 
            this.lblReceiptHelp.Location = new System.Drawing.Point(18, 476);
            this.lblReceiptHelp.Size = new System.Drawing.Size(404, 34);
            this.lblReceiptHelp.Tag = "hint";
            this.lblReceiptHelp.Text = "";
            this.lblReceiptHelp.Visible = false;
            this.lblReceiptHelp.Name = "lblReceiptHelp";
            // 
            // lblNotes
            // 
            this.lblNotes.AutoSize = true;
            this.lblNotes.Location = new System.Drawing.Point(18, 404);
            this.lblNotes.Size = new System.Drawing.Size(112, 17);
            this.lblNotes.Tag = "field";
            this.lblNotes.Text = "Resolution notes";
            this.lblNotes.Name = "lblNotes";
            // 
            // txtNotes
            // 
            this.txtNotes.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left) | System.Windows.Forms.AnchorStyles.Right));
            this.txtNotes.Location = new System.Drawing.Point(22, 432);
            this.txtNotes.MaxLength = 500;
            this.txtNotes.Multiline = true;
            this.txtNotes.Size = new System.Drawing.Size(396, 58);
            this.txtNotes.Name = "txtNotes";
            // 
            // errNotes
            // 
            this.errNotes.AutoSize = true;
            this.errNotes.Location = new System.Drawing.Point(18, 498);
            this.errNotes.Size = new System.Drawing.Size(20, 17);
            this.errNotes.Tag = "field-error";
            this.errNotes.Text = "";
            this.errNotes.Name = "errNotes";
            // 
            // InteractionPanel
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(96F, 96F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi;
            this.Name = "InteractionPanel";
            this.flpActions.Controls.Add(this.btnCustomer);
            this.flpActions.Controls.Add(this.btnRecordSale);
            this.pnlBody.Controls.Add(this.pnlInfo);
            this.pnlBody.Controls.Add(this.lblSecHistory);
            this.pnlBody.Controls.Add(this.pnlHistory);
            this.pnlBody.Controls.Add(this.lblSecChange);
            this.pnlBody.Controls.Add(this.pnlManagerNote);
            this.pnlBody.Controls.Add(this.lblNext);
            this.pnlBody.Controls.Add(this.cboNext);
            this.pnlBody.Controls.Add(this.lblConvertedReceiptNo);
            this.pnlBody.Controls.Add(this.cboConvertedReceiptNo);
            this.pnlBody.Controls.Add(this.errConvertedReceiptNo);
            this.pnlBody.Controls.Add(this.lblReceiptHelp);
            this.pnlBody.Controls.Add(this.lblNotes);
            this.pnlBody.Controls.Add(this.txtNotes);
            this.pnlBody.Controls.Add(this.errNotes);
            this.pnlManagerNote.ResumeLayout(false);
            this.pnlManagerNote.PerformLayout();
            this.ResumeLayout(false);
            this.PerformLayout();
        }

        #endregion

        private System.Windows.Forms.Button btnCustomer;
        private System.Windows.Forms.Button btnRecordSale;
        private System.Windows.Forms.Panel pnlInfo;
        private System.Windows.Forms.Label lblSecHistory;
        private System.Windows.Forms.Panel pnlHistory;
        private System.Windows.Forms.Label lblSecChange;
        private System.Windows.Forms.Panel pnlManagerNote;
        private System.Windows.Forms.Label lblManagerNote;
        private System.Windows.Forms.Label lblNext;
        private System.Windows.Forms.ComboBox cboNext;
        private System.Windows.Forms.Label lblConvertedReceiptNo;
        private System.Windows.Forms.ComboBox cboConvertedReceiptNo;
        private System.Windows.Forms.Label errConvertedReceiptNo;
        private System.Windows.Forms.Label lblReceiptHelp;
        private System.Windows.Forms.Label lblNotes;
        private System.Windows.Forms.TextBox txtNotes;
        private System.Windows.Forms.Label errNotes;
    }
}
