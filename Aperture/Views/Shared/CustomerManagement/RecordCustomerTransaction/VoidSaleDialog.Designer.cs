namespace Aperture_CRM.Views.Shared.CustomerManagement.RecordCustomerTransaction
{
    partial class VoidSaleDialog
    {
        #region Windows Form Designer generated code

        private void InitializeComponent()
        {
            this.lblReason = new System.Windows.Forms.Label();
            this.flpReason = new Aperture_CRM.Views.Shared.Components.ChipGroup();
            this.chipWrongItem = new System.Windows.Forms.RadioButton();
            this.chipWrongAmount = new System.Windows.Forms.RadioButton();
            this.chipCustomerReturnedIt = new System.Windows.Forms.RadioButton();
            this.chipDuplicateEntry = new System.Windows.Forms.RadioButton();
            this.chipOther = new System.Windows.Forms.RadioButton();
            this.errReason = new System.Windows.Forms.Label();
            this.lblVoidNote = new System.Windows.Forms.Label();
            this.txtVoidNote = new System.Windows.Forms.TextBox();
            this.errVoidNote = new System.Windows.Forms.Label();
            this.lblHelp = new System.Windows.Forms.Label();
            this.flpReason.SuspendLayout();
            this.SuspendLayout();
            // 
            // lblReason
            // 
            this.lblReason.AutoSize = true;
            this.lblReason.Location = new System.Drawing.Point(24, 8);
            this.lblReason.Size = new System.Drawing.Size(108, 17);
            this.lblReason.Tag = "field";
            this.lblReason.Text = "Why is it voided?";
            this.lblReason.Name = "lblReason";
            // 
            // flpReason
            // 
            this.flpReason.Controls.Add(this.chipWrongItem);
            this.flpReason.Controls.Add(this.chipWrongAmount);
            this.flpReason.Controls.Add(this.chipCustomerReturnedIt);
            this.flpReason.Controls.Add(this.chipDuplicateEntry);
            this.flpReason.Controls.Add(this.chipOther);
            this.flpReason.Location = new System.Drawing.Point(24, 34);
            this.flpReason.Size = new System.Drawing.Size(472, 80);
            this.flpReason.Tag = "chips";
            this.flpReason.Name = "flpReason";
            // 
            // chipWrongItem
            // 
            this.chipWrongItem.AutoSize = true;
            this.chipWrongItem.Text = "Wrong item";
            this.chipWrongItem.Name = "chipWrongItem";
            // 
            // chipWrongAmount
            // 
            this.chipWrongAmount.AutoSize = true;
            this.chipWrongAmount.Text = "Wrong amount";
            this.chipWrongAmount.Name = "chipWrongAmount";
            // 
            // chipCustomerReturnedIt
            // 
            this.chipCustomerReturnedIt.AutoSize = true;
            this.chipCustomerReturnedIt.Text = "Customer returned it";
            this.chipCustomerReturnedIt.Name = "chipCustomerReturnedIt";
            // 
            // chipDuplicateEntry
            // 
            this.chipDuplicateEntry.AutoSize = true;
            this.chipDuplicateEntry.Text = "Duplicate entry";
            this.chipDuplicateEntry.Name = "chipDuplicateEntry";
            // 
            // chipOther
            // 
            this.chipOther.AutoSize = true;
            this.chipOther.Text = "Other";
            this.chipOther.Name = "chipOther";
            // 
            // errReason
            // 
            this.errReason.AutoSize = true;
            this.errReason.Location = new System.Drawing.Point(24, 118);
            this.errReason.Size = new System.Drawing.Size(20, 17);
            this.errReason.Tag = "field-error";
            this.errReason.Text = "";
            this.errReason.Name = "errReason";
            // 
            // lblVoidNote
            // 
            this.lblVoidNote.AutoSize = true;
            this.lblVoidNote.Location = new System.Drawing.Point(24, 142);
            this.lblVoidNote.Size = new System.Drawing.Size(96, 17);
            this.lblVoidNote.Tag = "field";
            this.lblVoidNote.Text = "Note (optional)";
            this.lblVoidNote.Name = "lblVoidNote";
            // 
            // txtVoidNote
            // 
            this.txtVoidNote.AccessibleDescription = "What happened, in a line";
            this.txtVoidNote.Location = new System.Drawing.Point(28, 170);
            this.txtVoidNote.MaxLength = 200;
            this.txtVoidNote.Size = new System.Drawing.Size(464, 25);
            this.txtVoidNote.Name = "txtVoidNote";
            // 
            // errVoidNote
            // 
            this.errVoidNote.AutoSize = true;
            this.errVoidNote.Location = new System.Drawing.Point(24, 200);
            this.errVoidNote.Size = new System.Drawing.Size(20, 17);
            this.errVoidNote.Tag = "field-error";
            this.errVoidNote.Text = "";
            this.errVoidNote.Name = "errVoidNote";
            // 
            // lblHelp
            // 
            this.lblHelp.Location = new System.Drawing.Point(24, 224);
            this.lblHelp.Size = new System.Drawing.Size(472, 17);
            this.lblHelp.Tag = "hint";
            this.lblHelp.Text = "Stock for these items is returned. This can't be undone.";
            this.lblHelp.Name = "lblHelp";
            // 
            // VoidSaleDialog
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(96F, 96F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi;
            this.ClientSize = new System.Drawing.Size(520, 380);
            this.btnSave.Text = "Void sale";
            this.btnSave.Tag = "danger";
            this.btnCancel.Text = "Keep sale";
            this.lblTitle.Text = "Void this sale?";
            this.lblSubtitle.Text = "Sales are never edited. A mistake is voided and recorded again.";
            this.Name = "VoidSaleDialog";
            this.pnlFields.Controls.Add(this.lblReason);
            this.pnlFields.Controls.Add(this.flpReason);
            this.pnlFields.Controls.Add(this.errReason);
            this.pnlFields.Controls.Add(this.lblVoidNote);
            this.pnlFields.Controls.Add(this.txtVoidNote);
            this.pnlFields.Controls.Add(this.errVoidNote);
            this.pnlFields.Controls.Add(this.lblHelp);
            this.flpReason.ResumeLayout(false);
            this.flpReason.PerformLayout();
            this.ResumeLayout(false);
            this.PerformLayout();
        }

        #endregion

        private System.Windows.Forms.Label lblReason;
        private Aperture_CRM.Views.Shared.Components.ChipGroup flpReason;
        private System.Windows.Forms.RadioButton chipWrongItem;
        private System.Windows.Forms.RadioButton chipWrongAmount;
        private System.Windows.Forms.RadioButton chipCustomerReturnedIt;
        private System.Windows.Forms.RadioButton chipDuplicateEntry;
        private System.Windows.Forms.RadioButton chipOther;
        private System.Windows.Forms.Label errReason;
        private System.Windows.Forms.Label lblVoidNote;
        private System.Windows.Forms.TextBox txtVoidNote;
        private System.Windows.Forms.Label errVoidNote;
        private System.Windows.Forms.Label lblHelp;
    }
}
