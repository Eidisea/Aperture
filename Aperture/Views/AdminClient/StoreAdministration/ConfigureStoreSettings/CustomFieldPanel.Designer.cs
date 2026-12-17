namespace Aperture_CRM.Views.AdminClient.StoreAdministration.ConfigureStoreSettings
{
    partial class CustomFieldPanel
    {
        #region Component Designer generated code

        private void InitializeComponent()
        {
            this.lblLabel = new System.Windows.Forms.Label();
            this.txtLabel = new System.Windows.Forms.TextBox();
            this.lblLabelHelp = new System.Windows.Forms.Label();
            this.errLabel = new System.Windows.Forms.Label();
            this.lblType = new System.Windows.Forms.Label();
            this.flpType = new Aperture_CRM.Views.Shared.Components.ChipGroup();
            this.chipText = new System.Windows.Forms.RadioButton();
            this.chipNumber = new System.Windows.Forms.RadioButton();
            this.chipDate = new System.Windows.Forms.RadioButton();
            this.chipChoice = new System.Windows.Forms.RadioButton();
            this.pnlChoices = new System.Windows.Forms.Panel();
            this.lblChoices = new System.Windows.Forms.Label();
            this.txtChoices = new System.Windows.Forms.TextBox();
            this.lblChoicesHelp = new System.Windows.Forms.Label();
            this.errChoices = new System.Windows.Forms.Label();
            this.chkRequired = new System.Windows.Forms.CheckBox();
            this.lblRequiredHelp = new System.Windows.Forms.Label();
            this.lblUsage = new System.Windows.Forms.Label();
            this.pnlChoices.SuspendLayout();
            this.flpType.SuspendLayout();
            this.SuspendLayout();
            // 
            // lblLabel
            // 
            this.lblLabel.AutoSize = true;
            this.lblLabel.Location = new System.Drawing.Point(18, 16);
            this.lblLabel.Size = new System.Drawing.Size(35, 17);
            this.lblLabel.Tag = "field";
            this.lblLabel.Text = "Label";
            this.lblLabel.Name = "lblLabel";
            // 
            // txtLabel
            // 
            this.txtLabel.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left) | System.Windows.Forms.AnchorStyles.Right));
            this.txtLabel.Location = new System.Drawing.Point(22, 42);
            this.txtLabel.MaxLength = 60;
            this.txtLabel.Size = new System.Drawing.Size(396, 25);
            this.txtLabel.Name = "txtLabel";
            // 
            // lblLabelHelp
            // 
            this.lblLabelHelp.Location = new System.Drawing.Point(18, 72);
            this.lblLabelHelp.Size = new System.Drawing.Size(404, 17);
            this.lblLabelHelp.Tag = "hint";
            this.lblLabelHelp.Text = "How it reads on Add contact, like Camera system.";
            this.lblLabelHelp.Name = "lblLabelHelp";
            // 
            // errLabel
            // 
            this.errLabel.AutoSize = true;
            this.errLabel.Location = new System.Drawing.Point(18, 90);
            this.errLabel.Size = new System.Drawing.Size(20, 17);
            this.errLabel.Tag = "field-error";
            this.errLabel.Text = "";
            this.errLabel.Name = "errLabel";
            // 
            // lblType
            // 
            this.lblType.AutoSize = true;
            this.lblType.Location = new System.Drawing.Point(18, 112);
            this.lblType.Size = new System.Drawing.Size(28, 17);
            this.lblType.Tag = "field";
            this.lblType.Text = "Type";
            this.lblType.Name = "lblType";
            // 
            // flpType
            // 
            this.flpType.Controls.Add(this.chipText);
            this.flpType.Controls.Add(this.chipNumber);
            this.flpType.Controls.Add(this.chipDate);
            this.flpType.Controls.Add(this.chipChoice);
            this.flpType.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left) | System.Windows.Forms.AnchorStyles.Right));
            this.flpType.Location = new System.Drawing.Point(18, 136);
            this.flpType.Size = new System.Drawing.Size(404, 36);
            this.flpType.Tag = "chips";
            this.flpType.Name = "flpType";
            // 
            // chipText
            // 
            this.chipText.AutoSize = true;
            this.chipText.Checked = true;
            this.chipText.Text = "Text";
            this.chipText.Name = "chipText";
            this.chipText.CheckedChanged += new System.EventHandler(this.chipType_CheckedChanged);
            // 
            // chipNumber
            // 
            this.chipNumber.AutoSize = true;
            this.chipNumber.Text = "Number";
            this.chipNumber.Name = "chipNumber";
            this.chipNumber.CheckedChanged += new System.EventHandler(this.chipType_CheckedChanged);
            // 
            // chipDate
            // 
            this.chipDate.AutoSize = true;
            this.chipDate.Text = "Date";
            this.chipDate.Name = "chipDate";
            this.chipDate.CheckedChanged += new System.EventHandler(this.chipType_CheckedChanged);
            // 
            // chipChoice
            // 
            this.chipChoice.AutoSize = true;
            this.chipChoice.Text = "Choice";
            this.chipChoice.Name = "chipChoice";
            this.chipChoice.CheckedChanged += new System.EventHandler(this.chipType_CheckedChanged);
            // 
            // pnlChoices
            // 
            this.pnlChoices.Controls.Add(this.lblChoices);
            this.pnlChoices.Controls.Add(this.txtChoices);
            this.pnlChoices.Controls.Add(this.lblChoicesHelp);
            this.pnlChoices.Controls.Add(this.errChoices);
            this.pnlChoices.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left) | System.Windows.Forms.AnchorStyles.Right));
            this.pnlChoices.Location = new System.Drawing.Point(18, 180);
            this.pnlChoices.Size = new System.Drawing.Size(404, 150);
            this.pnlChoices.Visible = false;
            this.pnlChoices.Name = "pnlChoices";
            // 
            // lblChoices
            // 
            this.lblChoices.AutoSize = true;
            this.lblChoices.Location = new System.Drawing.Point(0, 0);
            this.lblChoices.Size = new System.Drawing.Size(49, 17);
            this.lblChoices.Tag = "field";
            this.lblChoices.Text = "Choices";
            this.lblChoices.Name = "lblChoices";
            // 
            // txtChoices
            // 
            this.txtChoices.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left) | System.Windows.Forms.AnchorStyles.Right));
            this.txtChoices.Location = new System.Drawing.Point(4, 26);
            this.txtChoices.MaxLength = 400;
            this.txtChoices.Multiline = true;
            this.txtChoices.Size = new System.Drawing.Size(396, 84);
            this.txtChoices.Name = "txtChoices";
            // 
            // lblChoicesHelp
            // 
            this.lblChoicesHelp.Location = new System.Drawing.Point(0, 116);
            this.lblChoicesHelp.Size = new System.Drawing.Size(404, 17);
            this.lblChoicesHelp.Tag = "hint";
            this.lblChoicesHelp.Text = "One per line. Five or fewer show as chips on Add contact.";
            this.lblChoicesHelp.Name = "lblChoicesHelp";
            // 
            // errChoices
            // 
            this.errChoices.AutoSize = true;
            this.errChoices.Location = new System.Drawing.Point(0, 134);
            this.errChoices.Size = new System.Drawing.Size(20, 17);
            this.errChoices.Tag = "field-error";
            this.errChoices.Text = "";
            this.errChoices.Name = "errChoices";
            // 
            // chkRequired
            // 
            this.chkRequired.Location = new System.Drawing.Point(18, 344);
            this.chkRequired.Size = new System.Drawing.Size(200, 28);
            this.chkRequired.Tag = "switch";
            this.chkRequired.Text = "Required";
            this.chkRequired.Name = "chkRequired";
            // 
            // lblRequiredHelp
            // 
            this.lblRequiredHelp.Location = new System.Drawing.Point(18, 376);
            this.lblRequiredHelp.Size = new System.Drawing.Size(404, 17);
            this.lblRequiredHelp.Tag = "hint";
            this.lblRequiredHelp.Text = "Add contact won't save until it is filled in.";
            this.lblRequiredHelp.Name = "lblRequiredHelp";
            // 
            // lblUsage
            // 
            this.lblUsage.Location = new System.Drawing.Point(18, 408);
            this.lblUsage.Size = new System.Drawing.Size(404, 17);
            this.lblUsage.Tag = "hint";
            this.lblUsage.Text = "";
            this.lblUsage.Name = "lblUsage";
            // 
            // CustomFieldPanel
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(96F, 96F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi;
            this.Name = "CustomFieldPanel";
            this.pnlBody.Controls.Add(this.lblLabel);
            this.pnlBody.Controls.Add(this.txtLabel);
            this.pnlBody.Controls.Add(this.lblLabelHelp);
            this.pnlBody.Controls.Add(this.errLabel);
            this.pnlBody.Controls.Add(this.lblType);
            this.pnlBody.Controls.Add(this.flpType);
            this.pnlBody.Controls.Add(this.pnlChoices);
            this.pnlBody.Controls.Add(this.chkRequired);
            this.pnlBody.Controls.Add(this.lblRequiredHelp);
            this.pnlBody.Controls.Add(this.lblUsage);
            this.pnlChoices.ResumeLayout(false);
            this.pnlChoices.PerformLayout();
            this.flpType.ResumeLayout(false);
            this.flpType.PerformLayout();
            this.ResumeLayout(false);
            this.PerformLayout();
        }

        #endregion

        private System.Windows.Forms.Label lblLabel;
        private System.Windows.Forms.TextBox txtLabel;
        private System.Windows.Forms.Label lblLabelHelp;
        private System.Windows.Forms.Label errLabel;
        private System.Windows.Forms.Label lblType;
        private Aperture_CRM.Views.Shared.Components.ChipGroup flpType;
        private System.Windows.Forms.RadioButton chipText;
        private System.Windows.Forms.RadioButton chipNumber;
        private System.Windows.Forms.RadioButton chipDate;
        private System.Windows.Forms.RadioButton chipChoice;
        private System.Windows.Forms.Panel pnlChoices;
        private System.Windows.Forms.Label lblChoices;
        private System.Windows.Forms.TextBox txtChoices;
        private System.Windows.Forms.Label lblChoicesHelp;
        private System.Windows.Forms.Label errChoices;
        private System.Windows.Forms.CheckBox chkRequired;
        private System.Windows.Forms.Label lblRequiredHelp;
        private System.Windows.Forms.Label lblUsage;
    }
}
