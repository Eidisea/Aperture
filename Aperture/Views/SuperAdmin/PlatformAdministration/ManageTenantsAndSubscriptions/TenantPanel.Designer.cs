using Aperture_CRM.Views.SuperAdmin.PlatformAdministration.ViewMasterDashboard;
namespace Aperture_CRM.Views.SuperAdmin.PlatformAdministration.ManageTenantsAndSubscriptions
{
    partial class TenantPanel
    {
        #region Component Designer generated code

        private void InitializeComponent()
        {
            this.btnSuspend = new System.Windows.Forms.Button();
            this.btnReactivate = new System.Windows.Forms.Button();
            this.pnlInfo = new System.Windows.Forms.Panel();
            this.pnlEdit = new System.Windows.Forms.Panel();
            this.lblPlan = new System.Windows.Forms.Label();
            this.cboPlan = new System.Windows.Forms.ComboBox();
            this.errPlan = new System.Windows.Forms.Label();
            this.lblSubscriptionStart = new System.Windows.Forms.Label();
            this.dtpSubscriptionStart = new System.Windows.Forms.DateTimePicker();
            this.errSubscriptionStart = new System.Windows.Forms.Label();
            this.lblSubscriptionEnd = new System.Windows.Forms.Label();
            this.dtpSubscriptionEnd = new System.Windows.Forms.DateTimePicker();
            this.errSubscriptionEnd = new System.Windows.Forms.Label();
            this.lblDatesHelp = new System.Windows.Forms.Label();
            this.lblStateNote = new System.Windows.Forms.Label();
            this.pnlEdit.SuspendLayout();
            this.SuspendLayout();
            // 
            // btnSuspend
            // 
            this.btnSuspend.Location = new System.Drawing.Point(0, 0);
            this.btnSuspend.Size = new System.Drawing.Size(130, 32);
            this.btnSuspend.Tag = "danger";
            this.btnSuspend.Text = "Suspend store";
            this.btnSuspend.Name = "btnSuspend";
            this.btnSuspend.Click += new System.EventHandler(this.btnSuspend_Click);
            // 
            // btnReactivate
            // 
            this.btnReactivate.Location = new System.Drawing.Point(0, 0);
            this.btnReactivate.Size = new System.Drawing.Size(140, 32);
            this.btnReactivate.Tag = "secondary";
            this.btnReactivate.Text = "Reactivate store";
            this.btnReactivate.Visible = false;
            this.btnReactivate.Name = "btnReactivate";
            this.btnReactivate.Click += new System.EventHandler(this.btnReactivate_Click);
            // 
            // pnlInfo
            // 
            this.pnlInfo.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left) | System.Windows.Forms.AnchorStyles.Right));
            this.pnlInfo.Location = new System.Drawing.Point(18, 16);
            this.pnlInfo.Size = new System.Drawing.Size(404, 150);
            this.pnlInfo.Tag = "kv";
            this.pnlInfo.Name = "pnlInfo";
            // 
            // pnlEdit
            // 
            this.pnlEdit.Controls.Add(this.lblPlan);
            this.pnlEdit.Controls.Add(this.cboPlan);
            this.pnlEdit.Controls.Add(this.errPlan);
            this.pnlEdit.Controls.Add(this.lblSubscriptionStart);
            this.pnlEdit.Controls.Add(this.dtpSubscriptionStart);
            this.pnlEdit.Controls.Add(this.errSubscriptionStart);
            this.pnlEdit.Controls.Add(this.lblSubscriptionEnd);
            this.pnlEdit.Controls.Add(this.dtpSubscriptionEnd);
            this.pnlEdit.Controls.Add(this.errSubscriptionEnd);
            this.pnlEdit.Controls.Add(this.lblDatesHelp);
            this.pnlEdit.Controls.Add(this.lblStateNote);
            this.pnlEdit.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left) | System.Windows.Forms.AnchorStyles.Right));
            this.pnlEdit.Location = new System.Drawing.Point(0, 182);
            this.pnlEdit.Size = new System.Drawing.Size(440, 250);
            this.pnlEdit.Name = "pnlEdit";
            // 
            // lblPlan
            // 
            this.lblPlan.AutoSize = true;
            this.lblPlan.Location = new System.Drawing.Point(18, 0);
            this.lblPlan.Size = new System.Drawing.Size(30, 17);
            this.lblPlan.Tag = "field";
            this.lblPlan.Text = "Plan";
            this.lblPlan.Name = "lblPlan";
            // 
            // cboPlan
            // 
            this.cboPlan.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left) | System.Windows.Forms.AnchorStyles.Right));
            this.cboPlan.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cboPlan.Location = new System.Drawing.Point(26, 26);
            this.cboPlan.Size = new System.Drawing.Size(388, 25);
            this.cboPlan.Name = "cboPlan";
            // 
            // errPlan
            // 
            this.errPlan.AutoSize = true;
            this.errPlan.Location = new System.Drawing.Point(18, 54);
            this.errPlan.Size = new System.Drawing.Size(20, 17);
            this.errPlan.Tag = "field-error";
            this.errPlan.Text = "";
            this.errPlan.Name = "errPlan";
            // 
            // lblSubscriptionStart
            // 
            this.lblSubscriptionStart.AutoSize = true;
            this.lblSubscriptionStart.Location = new System.Drawing.Point(18, 80);
            this.lblSubscriptionStart.Size = new System.Drawing.Size(40, 17);
            this.lblSubscriptionStart.Tag = "field";
            this.lblSubscriptionStart.Text = "Starts";
            this.lblSubscriptionStart.Name = "lblSubscriptionStart";
            // 
            // dtpSubscriptionStart
            // 
            this.dtpSubscriptionStart.CustomFormat = "MMM d, yyyy";
            this.dtpSubscriptionStart.Format = System.Windows.Forms.DateTimePickerFormat.Custom;
            this.dtpSubscriptionStart.Location = new System.Drawing.Point(26, 106);
            this.dtpSubscriptionStart.Size = new System.Drawing.Size(172, 25);
            this.dtpSubscriptionStart.Name = "dtpSubscriptionStart";
            // 
            // errSubscriptionStart
            // 
            this.errSubscriptionStart.AutoSize = true;
            this.errSubscriptionStart.Location = new System.Drawing.Point(18, 134);
            this.errSubscriptionStart.Size = new System.Drawing.Size(20, 17);
            this.errSubscriptionStart.Tag = "field-error";
            this.errSubscriptionStart.Text = "";
            this.errSubscriptionStart.Name = "errSubscriptionStart";
            // 
            // lblSubscriptionEnd
            // 
            this.lblSubscriptionEnd.AutoSize = true;
            this.lblSubscriptionEnd.Location = new System.Drawing.Point(218, 80);
            this.lblSubscriptionEnd.Size = new System.Drawing.Size(34, 17);
            this.lblSubscriptionEnd.Tag = "field";
            this.lblSubscriptionEnd.Text = "Ends";
            this.lblSubscriptionEnd.Name = "lblSubscriptionEnd";
            // 
            // dtpSubscriptionEnd
            // 
            this.dtpSubscriptionEnd.CustomFormat = "MMM d, yyyy";
            this.dtpSubscriptionEnd.Format = System.Windows.Forms.DateTimePickerFormat.Custom;
            this.dtpSubscriptionEnd.Location = new System.Drawing.Point(226, 106);
            this.dtpSubscriptionEnd.Size = new System.Drawing.Size(188, 25);
            this.dtpSubscriptionEnd.Name = "dtpSubscriptionEnd";
            // 
            // errSubscriptionEnd
            // 
            this.errSubscriptionEnd.AutoSize = true;
            this.errSubscriptionEnd.Location = new System.Drawing.Point(218, 134);
            this.errSubscriptionEnd.Size = new System.Drawing.Size(20, 17);
            this.errSubscriptionEnd.Tag = "field-error";
            this.errSubscriptionEnd.Text = "";
            this.errSubscriptionEnd.Name = "errSubscriptionEnd";
            // 
            // lblDatesHelp
            // 
            this.lblDatesHelp.AutoSize = false;
            this.lblDatesHelp.Location = new System.Drawing.Point(18, 160);
            this.lblDatesHelp.Size = new System.Drawing.Size(404, 34);
            this.lblDatesHelp.Tag = "hint";
            this.lblDatesHelp.Text = "Move the end date forward to renew the subscription.";
            this.lblDatesHelp.Name = "lblDatesHelp";
            // 
            // lblStateNote
            // 
            this.lblStateNote.AutoSize = false;
            this.lblStateNote.Location = new System.Drawing.Point(18, 204);
            this.lblStateNote.Size = new System.Drawing.Size(404, 34);
            this.lblStateNote.Tag = "hint";
            this.lblStateNote.Text = "";
            this.lblStateNote.Name = "lblStateNote";
            // 
            // TenantPanel
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(96F, 96F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi;
            this.Name = "TenantPanel";
            this.flpActions.Controls.Add(this.btnSuspend);
            this.flpActions.Controls.Add(this.btnReactivate);
            this.pnlBody.Controls.Add(this.pnlInfo);
            this.pnlBody.Controls.Add(this.pnlEdit);
            this.pnlEdit.ResumeLayout(false);
            this.pnlEdit.PerformLayout();
            this.ResumeLayout(false);
            this.PerformLayout();
        }

        #endregion

        private System.Windows.Forms.Button btnSuspend;
        private System.Windows.Forms.Button btnReactivate;
        private System.Windows.Forms.Panel pnlInfo;
        private System.Windows.Forms.Panel pnlEdit;
        private System.Windows.Forms.Label lblPlan;
        private System.Windows.Forms.ComboBox cboPlan;
        private System.Windows.Forms.Label errPlan;
        private System.Windows.Forms.Label lblSubscriptionStart;
        private System.Windows.Forms.DateTimePicker dtpSubscriptionStart;
        private System.Windows.Forms.Label errSubscriptionStart;
        private System.Windows.Forms.Label lblSubscriptionEnd;
        private System.Windows.Forms.DateTimePicker dtpSubscriptionEnd;
        private System.Windows.Forms.Label errSubscriptionEnd;
        private System.Windows.Forms.Label lblDatesHelp;
        private System.Windows.Forms.Label lblStateNote;
    }
}
