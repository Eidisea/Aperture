namespace Aperture_CRM.Views.Manager.ReportsAndAnalytics.ManageRetentionActions
{
    partial class ActionPanel
    {
        #region Component Designer generated code

        private void InitializeComponent()
        {
            this.btnCustomer = new System.Windows.Forms.Button();
            this.pnlInfo = new System.Windows.Forms.Panel();
            this.lblSecRisk = new System.Windows.Forms.Label();
            this.lblRisk = new System.Windows.Forms.Label();
            this.lblSecWhy = new System.Windows.Forms.Label();
            this.lblJustification = new System.Windows.Forms.Label();
            this.pnlOutcome = new System.Windows.Forms.Panel();
            this.lblSecOutcome = new System.Windows.Forms.Label();
            this.flpOutcome = new Aperture_CRM.Views.Shared.Components.ChipGroup();
            this.chipRetained = new System.Windows.Forms.RadioButton();
            this.chipNoResponse = new System.Windows.Forms.RadioButton();
            this.chipLost = new System.Windows.Forms.RadioButton();
            this.errOutcome = new System.Windows.Forms.Label();
            this.lblNotes = new System.Windows.Forms.Label();
            this.txtNotes = new System.Windows.Forms.TextBox();
            this.errNotes = new System.Windows.Forms.Label();
            this.pnlOutcome.SuspendLayout();
            this.flpOutcome.SuspendLayout();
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
            // pnlInfo
            // 
            this.pnlInfo.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left) | System.Windows.Forms.AnchorStyles.Right));
            this.pnlInfo.Location = new System.Drawing.Point(18, 16);
            this.pnlInfo.Size = new System.Drawing.Size(404, 120);
            this.pnlInfo.Tag = "kv";
            this.pnlInfo.Name = "pnlInfo";
            // 
            // lblSecRisk
            // 
            this.lblSecRisk.AutoSize = true;
            this.lblSecRisk.Location = new System.Drawing.Point(18, 148);
            this.lblSecRisk.Size = new System.Drawing.Size(147, 17);
            this.lblSecRisk.Tag = "section-label";
            this.lblSecRisk.Text = "Why they were at risk";
            this.lblSecRisk.Name = "lblSecRisk";
            // 
            // lblRisk
            // 
            this.lblRisk.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left) | System.Windows.Forms.AnchorStyles.Right));
            this.lblRisk.Location = new System.Drawing.Point(18, 170);
            this.lblRisk.Size = new System.Drawing.Size(404, 34);
            this.lblRisk.Tag = "hint";
            this.lblRisk.Text = "";
            this.lblRisk.Name = "lblRisk";
            // 
            // lblSecWhy
            // 
            this.lblSecWhy.AutoSize = true;
            this.lblSecWhy.Location = new System.Drawing.Point(18, 214);
            this.lblSecWhy.Size = new System.Drawing.Size(105, 17);
            this.lblSecWhy.Tag = "section-label";
            this.lblSecWhy.Text = "Why this action";
            this.lblSecWhy.Name = "lblSecWhy";
            // 
            // lblJustification
            // 
            this.lblJustification.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left) | System.Windows.Forms.AnchorStyles.Right));
            this.lblJustification.Location = new System.Drawing.Point(18, 236);
            this.lblJustification.Size = new System.Drawing.Size(404, 34);
            this.lblJustification.Text = "";
            this.lblJustification.Name = "lblJustification";
            // 
            // pnlOutcome
            // 
            this.pnlOutcome.Controls.Add(this.lblSecOutcome);
            this.pnlOutcome.Controls.Add(this.flpOutcome);
            this.pnlOutcome.Controls.Add(this.errOutcome);
            this.pnlOutcome.Controls.Add(this.lblNotes);
            this.pnlOutcome.Controls.Add(this.txtNotes);
            this.pnlOutcome.Controls.Add(this.errNotes);
            this.pnlOutcome.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left) | System.Windows.Forms.AnchorStyles.Right));
            this.pnlOutcome.Location = new System.Drawing.Point(18, 286);
            this.pnlOutcome.Size = new System.Drawing.Size(404, 200);
            this.pnlOutcome.Name = "pnlOutcome";
            // 
            // lblSecOutcome
            // 
            this.lblSecOutcome.AutoSize = true;
            this.lblSecOutcome.Location = new System.Drawing.Point(0, 0);
            this.lblSecOutcome.Size = new System.Drawing.Size(98, 17);
            this.lblSecOutcome.Tag = "section-label";
            this.lblSecOutcome.Text = "Record outcome";
            this.lblSecOutcome.Name = "lblSecOutcome";
            // 
            // flpOutcome
            // 
            this.flpOutcome.Controls.Add(this.chipRetained);
            this.flpOutcome.Controls.Add(this.chipNoResponse);
            this.flpOutcome.Controls.Add(this.chipLost);
            this.flpOutcome.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left) | System.Windows.Forms.AnchorStyles.Right));
            this.flpOutcome.Location = new System.Drawing.Point(0, 22);
            this.flpOutcome.Size = new System.Drawing.Size(404, 36);
            this.flpOutcome.Tag = "chips";
            this.flpOutcome.Name = "flpOutcome";
            // 
            // chipRetained
            // 
            this.chipRetained.AutoSize = true;
            this.chipRetained.Text = "Retained";
            this.chipRetained.Name = "chipRetained";
            // 
            // chipNoResponse
            // 
            this.chipNoResponse.AutoSize = true;
            this.chipNoResponse.Text = "No response";
            this.chipNoResponse.Name = "chipNoResponse";
            // 
            // chipLost
            // 
            this.chipLost.AutoSize = true;
            this.chipLost.Text = "Lost";
            this.chipLost.Name = "chipLost";
            // 
            // errOutcome
            // 
            this.errOutcome.AutoSize = true;
            this.errOutcome.Location = new System.Drawing.Point(0, 62);
            this.errOutcome.Size = new System.Drawing.Size(20, 17);
            this.errOutcome.Tag = "field-error";
            this.errOutcome.Text = "";
            this.errOutcome.Name = "errOutcome";
            // 
            // lblNotes
            // 
            this.lblNotes.AutoSize = true;
            this.lblNotes.Location = new System.Drawing.Point(0, 82);
            this.lblNotes.Size = new System.Drawing.Size(35, 17);
            this.lblNotes.Tag = "field";
            this.lblNotes.Text = "Notes";
            this.lblNotes.Name = "lblNotes";
            // 
            // txtNotes
            // 
            this.txtNotes.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left) | System.Windows.Forms.AnchorStyles.Right));
            this.txtNotes.Location = new System.Drawing.Point(4, 108);
            this.txtNotes.MaxLength = 500;
            this.txtNotes.Multiline = true;
            this.txtNotes.Size = new System.Drawing.Size(396, 58);
            this.txtNotes.Name = "txtNotes";
            // 
            // errNotes
            // 
            this.errNotes.AutoSize = true;
            this.errNotes.Location = new System.Drawing.Point(0, 172);
            this.errNotes.Size = new System.Drawing.Size(20, 17);
            this.errNotes.Tag = "field-error";
            this.errNotes.Text = "";
            this.errNotes.Name = "errNotes";
            // 
            // ActionPanel
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(96F, 96F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi;
            this.Name = "ActionPanel";
            this.flpActions.Controls.Add(this.btnCustomer);
            this.pnlBody.Controls.Add(this.pnlInfo);
            this.pnlBody.Controls.Add(this.lblSecRisk);
            this.pnlBody.Controls.Add(this.lblRisk);
            this.pnlBody.Controls.Add(this.lblSecWhy);
            this.pnlBody.Controls.Add(this.lblJustification);
            this.pnlBody.Controls.Add(this.pnlOutcome);
            this.pnlOutcome.ResumeLayout(false);
            this.pnlOutcome.PerformLayout();
            this.flpOutcome.ResumeLayout(false);
            this.flpOutcome.PerformLayout();
            this.ResumeLayout(false);
            this.PerformLayout();
        }

        #endregion

        private System.Windows.Forms.Button btnCustomer;
        private System.Windows.Forms.Panel pnlInfo;
        private System.Windows.Forms.Label lblSecRisk;
        private System.Windows.Forms.Label lblRisk;
        private System.Windows.Forms.Label lblSecWhy;
        private System.Windows.Forms.Label lblJustification;
        private System.Windows.Forms.Panel pnlOutcome;
        private System.Windows.Forms.Label lblSecOutcome;
        private Aperture_CRM.Views.Shared.Components.ChipGroup flpOutcome;
        private System.Windows.Forms.RadioButton chipRetained;
        private System.Windows.Forms.RadioButton chipNoResponse;
        private System.Windows.Forms.RadioButton chipLost;
        private System.Windows.Forms.Label errOutcome;
        private System.Windows.Forms.Label lblNotes;
        private System.Windows.Forms.TextBox txtNotes;
        private System.Windows.Forms.Label errNotes;
    }
}
