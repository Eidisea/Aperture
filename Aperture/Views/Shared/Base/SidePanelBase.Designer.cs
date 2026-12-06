namespace Aperture_CRM.Views.Shared.Base
{
    partial class SidePanelBase
    {
        private System.ComponentModel.IContainer components = null;

        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Component Designer generated code

        private void InitializeComponent()
        {
            this.pnlBody = new System.Windows.Forms.Panel();
            this.pnlFooter = new System.Windows.Forms.Panel();
            this.lblKeys = new System.Windows.Forms.Label();
            this.lblMessage = new System.Windows.Forms.Label();
            this.btnAnother = new System.Windows.Forms.Button();
            this.btnCancel = new System.Windows.Forms.Button();
            this.btnSave = new System.Windows.Forms.Button();
            this.pnlHeader = new System.Windows.Forms.Panel();
            this.lblAvatar = new System.Windows.Forms.Label();
            this.lblTitle = new System.Windows.Forms.Label();
            this.lblStatus = new System.Windows.Forms.Label();
            this.lblStatus2 = new System.Windows.Forms.Label();
            this.lblSubtitle = new System.Windows.Forms.Label();
            this.btnClose = new System.Windows.Forms.Button();
            this.flpActions = new System.Windows.Forms.FlowLayoutPanel();
            this.btnBack = new System.Windows.Forms.Button();
            this.pnlFooter.SuspendLayout();
            this.pnlHeader.SuspendLayout();
            this.flpActions.SuspendLayout();
            this.SuspendLayout();
            // 
            // pnlBody
            // 
            this.pnlBody.Dock = System.Windows.Forms.DockStyle.Fill;
            this.pnlBody.Location = new System.Drawing.Point(0, 108);
            this.pnlBody.Size = new System.Drawing.Size(440, 476);
            this.pnlBody.Tag = "panel-body";
            this.pnlBody.AutoScroll = true;
            this.pnlBody.Name = "pnlBody";
            // 
            // pnlFooter
            // 
            this.pnlFooter.Controls.Add(this.lblKeys);
            this.pnlFooter.Controls.Add(this.lblMessage);
            this.pnlFooter.Controls.Add(this.btnAnother);
            this.pnlFooter.Controls.Add(this.btnCancel);
            this.pnlFooter.Controls.Add(this.btnSave);
            this.pnlFooter.Dock = System.Windows.Forms.DockStyle.Bottom;
            this.pnlFooter.Location = new System.Drawing.Point(0, 584);
            this.pnlFooter.Size = new System.Drawing.Size(440, 56);
            this.pnlFooter.Tag = "panel-footer";
            this.pnlFooter.Name = "pnlFooter";
            // 
            // lblKeys
            // 
            this.lblKeys.AutoSize = true;
            this.lblKeys.Location = new System.Drawing.Point(18, 18);
            this.lblKeys.Size = new System.Drawing.Size(196, 17);
            this.lblKeys.Tag = "hint";
            this.lblKeys.Text = "[Enter] saves · [Esc] closes";
            this.lblKeys.Name = "lblKeys";
            // 
            // lblMessage
            // 
            this.lblMessage.AutoSize = true;
            this.lblMessage.Location = new System.Drawing.Point(196, 19);
            this.lblMessage.Size = new System.Drawing.Size(20, 17);
            this.lblMessage.Tag = "message";
            this.lblMessage.Text = "";
            this.lblMessage.Visible = false;
            this.lblMessage.Name = "lblMessage";
            // 
            // btnAnother
            // 
            this.btnAnother.Anchor = ((System.Windows.Forms.AnchorStyles)(System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Right));
            this.btnAnother.Location = new System.Drawing.Point(278, 11);
            this.btnAnother.Size = new System.Drawing.Size(144, 34);
            this.btnAnother.Tag = "secondary";
            this.btnAnother.Text = "Record another";
            this.btnAnother.Visible = false;
            this.btnAnother.Name = "btnAnother";
            this.btnAnother.Click += new System.EventHandler(this.btnAnother_Click);
            // 
            // btnCancel
            // 
            this.btnCancel.Anchor = ((System.Windows.Forms.AnchorStyles)(System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Right));
            this.btnCancel.Location = new System.Drawing.Point(232, 11);
            this.btnCancel.Size = new System.Drawing.Size(88, 34);
            this.btnCancel.Tag = "ghost";
            this.btnCancel.Text = "Cancel";
            this.btnCancel.Name = "btnCancel";
            this.btnCancel.Click += new System.EventHandler(this.btnCancel_Click);
            // 
            // btnSave
            // 
            this.btnSave.Anchor = ((System.Windows.Forms.AnchorStyles)(System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Right));
            this.btnSave.Location = new System.Drawing.Point(326, 11);
            this.btnSave.Size = new System.Drawing.Size(96, 34);
            this.btnSave.Tag = "primary";
            this.btnSave.Text = "Save";
            this.btnSave.Name = "btnSave";
            this.btnSave.Click += new System.EventHandler(this.btnSave_Click);
            // 
            // pnlHeader
            // 
            this.pnlHeader.Controls.Add(this.lblAvatar);
            this.pnlHeader.Controls.Add(this.lblTitle);
            this.pnlHeader.Controls.Add(this.lblStatus);
            this.pnlHeader.Controls.Add(this.lblStatus2);
            this.pnlHeader.Controls.Add(this.lblSubtitle);
            this.pnlHeader.Controls.Add(this.btnClose);
            this.pnlHeader.Controls.Add(this.flpActions);
            this.pnlHeader.Dock = System.Windows.Forms.DockStyle.Top;
            this.pnlHeader.Location = new System.Drawing.Point(0, 0);
            this.pnlHeader.Size = new System.Drawing.Size(440, 108);
            this.pnlHeader.Tag = "panel-header";
            this.pnlHeader.Name = "pnlHeader";
            // 
            // lblAvatar
            // 
            this.lblAvatar.Location = new System.Drawing.Point(18, 14);
            this.lblAvatar.Size = new System.Drawing.Size(36, 36);
            this.lblAvatar.Tag = "avatar";
            this.lblAvatar.Text = "";
            this.lblAvatar.Visible = false;
            this.lblAvatar.Name = "lblAvatar";
            // 
            // lblTitle
            // 
            this.lblTitle.AutoSize = true;
            this.lblTitle.Location = new System.Drawing.Point(18, 16);
            this.lblTitle.Size = new System.Drawing.Size(35, 17);
            this.lblTitle.Tag = "title";
            this.lblTitle.Text = "Title";
            this.lblTitle.Name = "lblTitle";
            // 
            // lblStatus
            // 
            this.lblStatus.Location = new System.Drawing.Point(80, 19);
            this.lblStatus.Size = new System.Drawing.Size(60, 20);
            this.lblStatus.Tag = "status-pill";
            this.lblStatus.Text = "";
            this.lblStatus.Name = "lblStatus";
            // 
            // lblStatus2
            // 
            this.lblStatus2.Location = new System.Drawing.Point(146, 19);
            this.lblStatus2.Size = new System.Drawing.Size(60, 20);
            this.lblStatus2.Tag = "status-pill";
            this.lblStatus2.Text = "";
            this.lblStatus2.Name = "lblStatus2";
            // 
            // lblSubtitle
            // 
            this.lblSubtitle.AutoSize = true;
            this.lblSubtitle.Location = new System.Drawing.Point(18, 42);
            this.lblSubtitle.Size = new System.Drawing.Size(56, 17);
            this.lblSubtitle.Tag = "subtitle";
            this.lblSubtitle.Text = "Subtitle";
            this.lblSubtitle.Name = "lblSubtitle";
            // 
            // btnClose
            // 
            this.btnClose.Anchor = ((System.Windows.Forms.AnchorStyles)(System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right));
            this.btnClose.Location = new System.Drawing.Point(396, 12);
            this.btnClose.Size = new System.Drawing.Size(28, 28);
            this.btnClose.Tag = "close";
            this.btnClose.Text = "✕";
            this.btnClose.Name = "btnClose";
            this.btnClose.Click += new System.EventHandler(this.btnClose_Click);
            // 
            // flpActions
            // 
            this.flpActions.Controls.Add(this.btnBack);
            this.flpActions.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left) | System.Windows.Forms.AnchorStyles.Right));
            this.flpActions.Location = new System.Drawing.Point(18, 66);
            this.flpActions.Size = new System.Drawing.Size(404, 36);
            this.flpActions.WrapContents = false;
            this.flpActions.Name = "flpActions";
            // 
            // btnBack
            // 
            this.btnBack.Size = new System.Drawing.Size(150, 32);
            this.btnBack.TabIndex = 0;
            this.btnBack.Tag = "ghost";
            this.btnBack.Text = "‹ Back";
            this.btnBack.Visible = false;
            this.btnBack.Name = "btnBack";
            this.btnBack.Click += new System.EventHandler(this.btnBack_Click);
            // 
            // SidePanelBase
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(96F, 96F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi;
            this.Name = "SidePanelBase";
            this.Size = new System.Drawing.Size(440, 640);
            this.Tag = "sidepanel";
            this.Controls.Add(this.pnlBody);
            this.Controls.Add(this.pnlFooter);
            this.Controls.Add(this.pnlHeader);
            this.pnlFooter.ResumeLayout(false);
            this.pnlFooter.PerformLayout();
            this.flpActions.ResumeLayout(false);
            this.pnlHeader.ResumeLayout(false);
            this.pnlHeader.PerformLayout();
            this.ResumeLayout(false);
            this.PerformLayout();
        }

        #endregion

        protected System.Windows.Forms.Panel pnlBody;
        protected System.Windows.Forms.Panel pnlFooter;
        protected System.Windows.Forms.Label lblKeys;
        protected System.Windows.Forms.Label lblMessage;
        protected System.Windows.Forms.Button btnAnother;
        protected System.Windows.Forms.Button btnCancel;
        protected System.Windows.Forms.Button btnSave;
        protected System.Windows.Forms.Panel pnlHeader;
        protected System.Windows.Forms.Label lblAvatar;
        protected System.Windows.Forms.Label lblTitle;
        protected System.Windows.Forms.Label lblStatus;
        protected System.Windows.Forms.Label lblStatus2;
        protected System.Windows.Forms.Label lblSubtitle;
        protected System.Windows.Forms.Button btnClose;
        protected System.Windows.Forms.FlowLayoutPanel flpActions;
        private System.Windows.Forms.Button btnBack;
    }
}
