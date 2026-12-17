using Aperture_CRM.Views.Shared.Components;

namespace Aperture_CRM.Views.Shared.CustomerManagement.RecordCustomerTransaction
{
    partial class RecordSalePanel
    {
        #region Component Designer generated code

        private void InitializeComponent()
        {
            this.lblCustomer = new System.Windows.Forms.Label();
            this.cboCustomer = new Aperture_CRM.Views.Shared.Components.SearchPicker();
            this.errCustomer = new System.Windows.Forms.Label();
            this.newContact = new Aperture_CRM.Views.Shared.Components.NewContactBox();
            this.lblReceipt = new System.Windows.Forms.Label();
            this.txtReceipt = new System.Windows.Forms.TextBox();
            this.lblDate = new System.Windows.Forms.Label();
            this.dtpDate = new System.Windows.Forms.DateTimePicker();
            this.lblReceiptHelp = new System.Windows.Forms.Label();
            this.errReceipt = new System.Windows.Forms.Label();
            this.lblPayment = new System.Windows.Forms.Label();
            this.flpPayment = new Aperture_CRM.Views.Shared.Components.ChipGroup();
            this.chipCash = new System.Windows.Forms.RadioButton();
            this.chipCard = new System.Windows.Forms.RadioButton();
            this.chipEWallet = new System.Windows.Forms.RadioButton();
            this.chipBankTransfer = new System.Windows.Forms.RadioButton();
            this.lblSecItems = new System.Windows.Forms.Label();
            this.pnlLineHead = new System.Windows.Forms.Panel();
            this.lblHeadItem = new System.Windows.Forms.Label();
            this.lblHeadQty = new System.Windows.Forms.Label();
            this.lblHeadAmount = new System.Windows.Forms.Label();
            this.pnlLines = new System.Windows.Forms.Panel();
            this.lnkAddItem = new System.Windows.Forms.Label();
            this.errLines = new System.Windows.Forms.Label();
            this.pnlWaitlist = new System.Windows.Forms.Panel();
            this.lblWaitlist = new System.Windows.Forms.Label();
            this.pnlTotal = new System.Windows.Forms.Panel();
            this.lblTotalCaption = new System.Windows.Forms.Label();
            this.lblTotal = new System.Windows.Forms.Label();
            this.pnlLineHead.SuspendLayout();
            this.pnlWaitlist.SuspendLayout();
            this.pnlTotal.SuspendLayout();
            this.flpPayment.SuspendLayout();
            this.SuspendLayout();
            // 
            // lblCustomer
            // 
            this.lblCustomer.AutoSize = true;
            this.lblCustomer.Location = new System.Drawing.Point(18, 16);
            this.lblCustomer.Size = new System.Drawing.Size(56, 17);
            this.lblCustomer.Tag = "field";
            this.lblCustomer.Text = "Customer";
            this.lblCustomer.Name = "lblCustomer";
            // 
            // cboCustomer
            // 
            this.cboCustomer.AccessibleDescription = "Search name or mobile";
            this.cboCustomer.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left) | System.Windows.Forms.AnchorStyles.Right));
            this.cboCustomer.Location = new System.Drawing.Point(18, 40);
            this.cboCustomer.Size = new System.Drawing.Size(404, 25);
            this.cboCustomer.Tag = "picker";
            this.cboCustomer.Name = "cboCustomer";
            // 
            // errCustomer
            // 
            this.errCustomer.AutoSize = true;
            this.errCustomer.Location = new System.Drawing.Point(18, 72);
            this.errCustomer.Size = new System.Drawing.Size(20, 17);
            this.errCustomer.Tag = "field-error";
            this.errCustomer.Text = "";
            this.errCustomer.Name = "errCustomer";
            // 
            // newContact
            // 
            this.newContact.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left) | System.Windows.Forms.AnchorStyles.Right));
            this.newContact.Location = new System.Drawing.Point(18, 76);
            this.newContact.Size = new System.Drawing.Size(404, 158);
            this.newContact.Visible = false;
            this.newContact.Name = "newContact";
            // 
            // lblReceipt
            // 
            this.lblReceipt.AutoSize = true;
            this.lblReceipt.Location = new System.Drawing.Point(18, 96);
            this.lblReceipt.Size = new System.Drawing.Size(98, 17);
            this.lblReceipt.Tag = "field";
            this.lblReceipt.Text = "Receipt number";
            this.lblReceipt.Name = "lblReceipt";
            // 
            // txtReceipt
            // 
            this.txtReceipt.Location = new System.Drawing.Point(26, 122);
            this.txtReceipt.MaxLength = 30;
            this.txtReceipt.Size = new System.Drawing.Size(180, 25);
            this.txtReceipt.Name = "txtReceipt";
            // 
            // lblDate
            // 
            this.lblDate.AutoSize = true;
            this.lblDate.Location = new System.Drawing.Point(226, 96);
            this.lblDate.Size = new System.Drawing.Size(28, 17);
            this.lblDate.Tag = "field";
            this.lblDate.Text = "Date";
            this.lblDate.Name = "lblDate";
            // 
            // dtpDate
            // 
            this.dtpDate.CustomFormat = "MMM d, yyyy";
            this.dtpDate.Format = System.Windows.Forms.DateTimePickerFormat.Custom;
            this.dtpDate.Location = new System.Drawing.Point(226, 120);
            this.dtpDate.Size = new System.Drawing.Size(196, 25);
            this.dtpDate.Name = "dtpDate";
            // 
            // lblReceiptHelp
            // 
            this.lblReceiptHelp.Location = new System.Drawing.Point(18, 152);
            this.lblReceiptHelp.Size = new System.Drawing.Size(404, 17);
            this.lblReceiptHelp.Tag = "hint";
            this.lblReceiptHelp.Text = "The number printed on the receipt. Leave blank and Aperture numbers it.";
            this.lblReceiptHelp.Name = "lblReceiptHelp";
            // 
            // errReceipt
            // 
            this.errReceipt.AutoSize = true;
            this.errReceipt.Location = new System.Drawing.Point(18, 172);
            this.errReceipt.Size = new System.Drawing.Size(20, 17);
            this.errReceipt.Tag = "field-error";
            this.errReceipt.Text = "";
            this.errReceipt.Name = "errReceipt";
            // 
            // lblPayment
            // 
            this.lblPayment.AutoSize = true;
            this.lblPayment.Location = new System.Drawing.Point(18, 196);
            this.lblPayment.Size = new System.Drawing.Size(49, 17);
            this.lblPayment.Tag = "field";
            this.lblPayment.Text = "Payment";
            this.lblPayment.Name = "lblPayment";
            // 
            // flpPayment
            // 
            this.flpPayment.Controls.Add(this.chipCash);
            this.flpPayment.Controls.Add(this.chipCard);
            this.flpPayment.Controls.Add(this.chipEWallet);
            this.flpPayment.Controls.Add(this.chipBankTransfer);
            this.flpPayment.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left) | System.Windows.Forms.AnchorStyles.Right));
            this.flpPayment.Location = new System.Drawing.Point(18, 220);
            this.flpPayment.Size = new System.Drawing.Size(404, 36);
            this.flpPayment.Tag = "chips";
            this.flpPayment.Name = "flpPayment";
            // 
            // chipCash
            // 
            this.chipCash.AutoSize = true;
            this.chipCash.Checked = true;
            this.chipCash.Text = "Cash";
            this.chipCash.Name = "chipCash";
            // 
            // chipCard
            // 
            this.chipCard.AutoSize = true;
            this.chipCard.Text = "Card";
            this.chipCard.Name = "chipCard";
            // 
            // chipEWallet
            // 
            this.chipEWallet.AutoSize = true;
            this.chipEWallet.Text = "E-wallet";
            this.chipEWallet.Name = "chipEWallet";
            // 
            // chipBankTransfer
            // 
            this.chipBankTransfer.AutoSize = true;
            this.chipBankTransfer.Text = "Bank transfer";
            this.chipBankTransfer.Name = "chipBankTransfer";
            // 
            // lblSecItems
            // 
            this.lblSecItems.AutoSize = true;
            this.lblSecItems.Location = new System.Drawing.Point(18, 266);
            this.lblSecItems.Size = new System.Drawing.Size(35, 17);
            this.lblSecItems.Tag = "section-label";
            this.lblSecItems.Text = "Items";
            this.lblSecItems.Name = "lblSecItems";
            // 
            // pnlLineHead
            // 
            this.pnlLineHead.Controls.Add(this.lblHeadItem);
            this.pnlLineHead.Controls.Add(this.lblHeadQty);
            this.pnlLineHead.Controls.Add(this.lblHeadAmount);
            this.pnlLineHead.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left) | System.Windows.Forms.AnchorStyles.Right));
            this.pnlLineHead.Location = new System.Drawing.Point(18, 288);
            this.pnlLineHead.Size = new System.Drawing.Size(404, 18);
            this.pnlLineHead.Name = "pnlLineHead";
            // 
            // lblHeadItem
            // 
            this.lblHeadItem.AutoSize = true;
            this.lblHeadItem.Location = new System.Drawing.Point(0, 0);
            this.lblHeadItem.Size = new System.Drawing.Size(28, 17);
            this.lblHeadItem.Tag = "line-head";
            this.lblHeadItem.Text = "Item";
            this.lblHeadItem.Name = "lblHeadItem";
            // 
            // lblHeadQty
            // 
            this.lblHeadQty.Location = new System.Drawing.Point(246, 0);
            this.lblHeadQty.Size = new System.Drawing.Size(50, 17);
            this.lblHeadQty.Tag = "line-head";
            this.lblHeadQty.Text = "Qty";
            this.lblHeadQty.TextAlign = System.Drawing.ContentAlignment.MiddleRight;
            this.lblHeadQty.Name = "lblHeadQty";
            // 
            // lblHeadAmount
            // 
            this.lblHeadAmount.Location = new System.Drawing.Point(302, 0);
            this.lblHeadAmount.Size = new System.Drawing.Size(80, 17);
            this.lblHeadAmount.Tag = "line-head";
            this.lblHeadAmount.Text = "Amount";
            this.lblHeadAmount.TextAlign = System.Drawing.ContentAlignment.MiddleRight;
            this.lblHeadAmount.Name = "lblHeadAmount";
            // 
            // pnlLines
            // 
            this.pnlLines.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left) | System.Windows.Forms.AnchorStyles.Right));
            this.pnlLines.Location = new System.Drawing.Point(18, 308);
            this.pnlLines.Size = new System.Drawing.Size(404, 44);
            this.pnlLines.Name = "pnlLines";
            // 
            // lnkAddItem
            // 
            this.lnkAddItem.Location = new System.Drawing.Point(18, 360);
            this.lnkAddItem.Size = new System.Drawing.Size(120, 18);
            this.lnkAddItem.Tag = "link";
            this.lnkAddItem.Text = "+ Add item";
            this.lnkAddItem.Name = "lnkAddItem";
            this.lnkAddItem.Click += new System.EventHandler(this.lnkAddItem_Click);
            // 
            // errLines
            // 
            this.errLines.AutoSize = true;
            this.errLines.Location = new System.Drawing.Point(18, 384);
            this.errLines.Size = new System.Drawing.Size(20, 17);
            this.errLines.Tag = "field-error";
            this.errLines.Text = "";
            this.errLines.Name = "errLines";
            // 
            // pnlWaitlist
            // 
            this.pnlWaitlist.Controls.Add(this.lblWaitlist);
            this.pnlWaitlist.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left) | System.Windows.Forms.AnchorStyles.Right));
            this.pnlWaitlist.Location = new System.Drawing.Point(18, 404);
            this.pnlWaitlist.Size = new System.Drawing.Size(404, 40);
            this.pnlWaitlist.Tag = "callout";
            this.pnlWaitlist.Visible = false;
            this.pnlWaitlist.Name = "pnlWaitlist";
            // 
            // lblWaitlist
            // 
            this.lblWaitlist.Location = new System.Drawing.Point(10, 4);
            this.lblWaitlist.Size = new System.Drawing.Size(384, 32);
            this.lblWaitlist.Text = "";
            this.lblWaitlist.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            this.lblWaitlist.Name = "lblWaitlist";
            // 
            // pnlTotal
            // 
            this.pnlTotal.Controls.Add(this.lblTotalCaption);
            this.pnlTotal.Controls.Add(this.lblTotal);
            this.pnlTotal.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left) | System.Windows.Forms.AnchorStyles.Right));
            this.pnlTotal.Location = new System.Drawing.Point(18, 452);
            this.pnlTotal.Size = new System.Drawing.Size(404, 44);
            this.pnlTotal.Tag = "total-row";
            this.pnlTotal.Name = "pnlTotal";
            // 
            // lblTotalCaption
            // 
            this.lblTotalCaption.AutoSize = true;
            this.lblTotalCaption.Location = new System.Drawing.Point(0, 14);
            this.lblTotalCaption.Size = new System.Drawing.Size(98, 17);
            this.lblTotalCaption.Tag = "total-caption";
            this.lblTotalCaption.Text = "Total · 1 line";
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
            // RecordSalePanel
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(96F, 96F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi;
            this.Name = "RecordSalePanel";
            this.pnlBody.Controls.Add(this.lblCustomer);
            this.pnlBody.Controls.Add(this.cboCustomer);
            this.pnlBody.Controls.Add(this.errCustomer);
            this.pnlBody.Controls.Add(this.newContact);
            this.pnlBody.Controls.Add(this.lblReceipt);
            this.pnlBody.Controls.Add(this.txtReceipt);
            this.pnlBody.Controls.Add(this.lblDate);
            this.pnlBody.Controls.Add(this.dtpDate);
            this.pnlBody.Controls.Add(this.lblReceiptHelp);
            this.pnlBody.Controls.Add(this.errReceipt);
            this.pnlBody.Controls.Add(this.lblPayment);
            this.pnlBody.Controls.Add(this.flpPayment);
            this.pnlBody.Controls.Add(this.lblSecItems);
            this.pnlBody.Controls.Add(this.pnlLineHead);
            this.pnlBody.Controls.Add(this.pnlLines);
            this.pnlBody.Controls.Add(this.lnkAddItem);
            this.pnlBody.Controls.Add(this.errLines);
            this.pnlBody.Controls.Add(this.pnlWaitlist);
            this.pnlBody.Controls.Add(this.pnlTotal);
            this.pnlLineHead.ResumeLayout(false);
            this.pnlLineHead.PerformLayout();
            this.pnlWaitlist.ResumeLayout(false);
            this.pnlWaitlist.PerformLayout();
            this.pnlTotal.ResumeLayout(false);
            this.pnlTotal.PerformLayout();
            this.flpPayment.ResumeLayout(false);
            this.flpPayment.PerformLayout();
            this.ResumeLayout(false);
            this.PerformLayout();
        }

        #endregion

        private System.Windows.Forms.Label lblCustomer;
        private Aperture_CRM.Views.Shared.Components.SearchPicker cboCustomer;
        private System.Windows.Forms.Label errCustomer;
        private Aperture_CRM.Views.Shared.Components.NewContactBox newContact;
        private System.Windows.Forms.Label lblReceipt;
        private System.Windows.Forms.TextBox txtReceipt;
        private System.Windows.Forms.Label lblDate;
        private System.Windows.Forms.DateTimePicker dtpDate;
        private System.Windows.Forms.Label lblReceiptHelp;
        private System.Windows.Forms.Label errReceipt;
        private System.Windows.Forms.Label lblPayment;
        private Aperture_CRM.Views.Shared.Components.ChipGroup flpPayment;
        private System.Windows.Forms.RadioButton chipCash;
        private System.Windows.Forms.RadioButton chipCard;
        private System.Windows.Forms.RadioButton chipEWallet;
        private System.Windows.Forms.RadioButton chipBankTransfer;
        private System.Windows.Forms.Label lblSecItems;
        private System.Windows.Forms.Panel pnlLineHead;
        private System.Windows.Forms.Label lblHeadItem;
        private System.Windows.Forms.Label lblHeadQty;
        private System.Windows.Forms.Label lblHeadAmount;
        private System.Windows.Forms.Panel pnlLines;
        private System.Windows.Forms.Label lnkAddItem;
        private System.Windows.Forms.Label errLines;
        private System.Windows.Forms.Panel pnlWaitlist;
        private System.Windows.Forms.Label lblWaitlist;
        private System.Windows.Forms.Panel pnlTotal;
        private System.Windows.Forms.Label lblTotalCaption;
        private System.Windows.Forms.Label lblTotal;
    }
}
