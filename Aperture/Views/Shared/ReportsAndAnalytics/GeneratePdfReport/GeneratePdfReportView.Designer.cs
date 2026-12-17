namespace Aperture_CRM.Views.Shared.ReportsAndAnalytics.GeneratePdfReport
{
    partial class GeneratePdfReportView
    {
        #region Component Designer generated code

        private void InitializeComponent()
        {
            this.pnlForm = new System.Windows.Forms.Panel();
            this.lblReport = new System.Windows.Forms.Label();
            this.flpReport = new Aperture_CRM.Views.Shared.Components.ChipGroup();
            this.chipOperationalReport = new System.Windows.Forms.RadioButton();
            this.chipBIReport = new System.Windows.Forms.RadioButton();
            this.lblReportHelp = new System.Windows.Forms.Label();
            this.lblPeriod = new System.Windows.Forms.Label();
            this.flpPeriod = new Aperture_CRM.Views.Shared.Components.ChipGroup();
            this.chipThisMonth = new System.Windows.Forms.RadioButton();
            this.chipLastMonth = new System.Windows.Forms.RadioButton();
            this.chipThisYear = new System.Windows.Forms.RadioButton();
            this.chipCustom = new System.Windows.Forms.RadioButton();
            this.pnlCustom = new System.Windows.Forms.Panel();
            this.lblFrom = new System.Windows.Forms.Label();
            this.dtpFrom = new System.Windows.Forms.DateTimePicker();
            this.lblTo = new System.Windows.Forms.Label();
            this.dtpTo = new System.Windows.Forms.DateTimePicker();
            this.lblSecPreview = new System.Windows.Forms.Label();
            this.lblPreview = new System.Windows.Forms.Label();
            this.lblPreviewHelp = new System.Windows.Forms.Label();
            this.btnExport = new System.Windows.Forms.Button();
            this.lblMessage = new System.Windows.Forms.Label();
            this.pnlSaved = new System.Windows.Forms.Panel();
            this.lblSaved = new System.Windows.Forms.Label();
            this.lnkOpen = new System.Windows.Forms.Label();
            this.pnlForm.SuspendLayout();
            this.pnlCustom.SuspendLayout();
            this.pnlSaved.SuspendLayout();
            this.flpReport.SuspendLayout();
            this.flpPeriod.SuspendLayout();
            this.SuspendLayout();
            // 
            // pnlForm
            // 
            this.pnlForm.Controls.Add(this.lblReport);
            this.pnlForm.Controls.Add(this.flpReport);
            this.pnlForm.Controls.Add(this.lblReportHelp);
            this.pnlForm.Controls.Add(this.lblPeriod);
            this.pnlForm.Controls.Add(this.flpPeriod);
            this.pnlForm.Controls.Add(this.pnlCustom);
            this.pnlForm.Controls.Add(this.lblSecPreview);
            this.pnlForm.Controls.Add(this.lblPreview);
            this.pnlForm.Controls.Add(this.lblPreviewHelp);
            this.pnlForm.Controls.Add(this.btnExport);
            this.pnlForm.Controls.Add(this.lblMessage);
            this.pnlForm.Controls.Add(this.pnlSaved);
            this.pnlForm.Location = new System.Drawing.Point(20, 96);
            this.pnlForm.Size = new System.Drawing.Size(640, 420);
            this.pnlForm.Tag = "card";
            this.pnlForm.Name = "pnlForm";
            // 
            // lblReport
            // 
            this.lblReport.AutoSize = true;
            this.lblReport.Location = new System.Drawing.Point(24, 20);
            this.lblReport.Size = new System.Drawing.Size(42, 17);
            this.lblReport.Tag = "field";
            this.lblReport.Text = "Report";
            this.lblReport.Name = "lblReport";
            // 
            // flpReport
            // 
            this.flpReport.Controls.Add(this.chipOperationalReport);
            this.flpReport.Controls.Add(this.chipBIReport);
            this.flpReport.Location = new System.Drawing.Point(24, 44);
            this.flpReport.Size = new System.Drawing.Size(592, 36);
            this.flpReport.Tag = "chips";
            this.flpReport.Name = "flpReport";
            // 
            // chipOperationalReport
            // 
            this.chipOperationalReport.AutoSize = true;
            this.chipOperationalReport.Checked = true;
            this.chipOperationalReport.Text = "Operational report";
            this.chipOperationalReport.Name = "chipOperationalReport";
            this.chipOperationalReport.CheckedChanged += new System.EventHandler(this.chip_CheckedChanged);
            // 
            // chipBIReport
            // 
            this.chipBIReport.AutoSize = true;
            this.chipBIReport.Text = "BI report";
            this.chipBIReport.Name = "chipBIReport";
            this.chipBIReport.CheckedChanged += new System.EventHandler(this.chip_CheckedChanged);
            // 
            // lblReportHelp
            // 
            this.lblReportHelp.Location = new System.Drawing.Point(24, 84);
            this.lblReportHelp.Size = new System.Drawing.Size(592, 17);
            this.lblReportHelp.Tag = "hint";
            this.lblReportHelp.Text = "";
            this.lblReportHelp.Name = "lblReportHelp";
            // 
            // lblPeriod
            // 
            this.lblPeriod.AutoSize = true;
            this.lblPeriod.Location = new System.Drawing.Point(24, 112);
            this.lblPeriod.Size = new System.Drawing.Size(42, 17);
            this.lblPeriod.Tag = "field";
            this.lblPeriod.Text = "Period";
            this.lblPeriod.Name = "lblPeriod";
            // 
            // flpPeriod
            // 
            this.flpPeriod.Controls.Add(this.chipThisMonth);
            this.flpPeriod.Controls.Add(this.chipLastMonth);
            this.flpPeriod.Controls.Add(this.chipThisYear);
            this.flpPeriod.Controls.Add(this.chipCustom);
            this.flpPeriod.Location = new System.Drawing.Point(24, 136);
            this.flpPeriod.Size = new System.Drawing.Size(592, 36);
            this.flpPeriod.Tag = "chips";
            this.flpPeriod.Name = "flpPeriod";
            // 
            // chipThisMonth
            // 
            this.chipThisMonth.AutoSize = true;
            this.chipThisMonth.Checked = true;
            this.chipThisMonth.Text = "This month";
            this.chipThisMonth.Name = "chipThisMonth";
            this.chipThisMonth.CheckedChanged += new System.EventHandler(this.chip_CheckedChanged);
            // 
            // chipLastMonth
            // 
            this.chipLastMonth.AutoSize = true;
            this.chipLastMonth.Text = "Last month";
            this.chipLastMonth.Name = "chipLastMonth";
            this.chipLastMonth.CheckedChanged += new System.EventHandler(this.chip_CheckedChanged);
            // 
            // chipThisYear
            // 
            this.chipThisYear.AutoSize = true;
            this.chipThisYear.Text = "This year";
            this.chipThisYear.Name = "chipThisYear";
            this.chipThisYear.CheckedChanged += new System.EventHandler(this.chip_CheckedChanged);
            // 
            // chipCustom
            // 
            this.chipCustom.AutoSize = true;
            this.chipCustom.Text = "Custom";
            this.chipCustom.Name = "chipCustom";
            this.chipCustom.CheckedChanged += new System.EventHandler(this.chip_CheckedChanged);
            // 
            // pnlCustom
            // 
            this.pnlCustom.Controls.Add(this.lblFrom);
            this.pnlCustom.Controls.Add(this.dtpFrom);
            this.pnlCustom.Controls.Add(this.lblTo);
            this.pnlCustom.Controls.Add(this.dtpTo);
            this.pnlCustom.Location = new System.Drawing.Point(24, 178);
            this.pnlCustom.Size = new System.Drawing.Size(592, 56);
            this.pnlCustom.Visible = false;
            this.pnlCustom.Name = "pnlCustom";
            // 
            // lblFrom
            // 
            this.lblFrom.AutoSize = true;
            this.lblFrom.Location = new System.Drawing.Point(0, 0);
            this.lblFrom.Size = new System.Drawing.Size(28, 17);
            this.lblFrom.Tag = "field";
            this.lblFrom.Text = "From";
            this.lblFrom.Name = "lblFrom";
            // 
            // dtpFrom
            // 
            this.dtpFrom.CustomFormat = "MMM d, yyyy";
            this.dtpFrom.Format = System.Windows.Forms.DateTimePickerFormat.Custom;
            this.dtpFrom.Location = new System.Drawing.Point(0, 24);
            this.dtpFrom.Size = new System.Drawing.Size(160, 25);
            this.dtpFrom.Name = "dtpFrom";
            this.dtpFrom.CloseUp += new System.EventHandler(this.dtpRange_CloseUp);
            // 
            // lblTo
            // 
            this.lblTo.AutoSize = true;
            this.lblTo.Location = new System.Drawing.Point(180, 0);
            this.lblTo.Size = new System.Drawing.Size(20, 17);
            this.lblTo.Tag = "field";
            this.lblTo.Text = "To";
            this.lblTo.Name = "lblTo";
            // 
            // dtpTo
            // 
            this.dtpTo.CustomFormat = "MMM d, yyyy";
            this.dtpTo.Format = System.Windows.Forms.DateTimePickerFormat.Custom;
            this.dtpTo.Location = new System.Drawing.Point(180, 24);
            this.dtpTo.Size = new System.Drawing.Size(160, 25);
            this.dtpTo.Name = "dtpTo";
            this.dtpTo.CloseUp += new System.EventHandler(this.dtpRange_CloseUp);
            // 
            // lblSecPreview
            // 
            this.lblSecPreview.AutoSize = true;
            this.lblSecPreview.Location = new System.Drawing.Point(24, 246);
            this.lblSecPreview.Size = new System.Drawing.Size(168, 17);
            this.lblSecPreview.Tag = "section-label";
            this.lblSecPreview.Text = "This report will contain";
            this.lblSecPreview.Name = "lblSecPreview";
            // 
            // lblPreview
            // 
            this.lblPreview.Location = new System.Drawing.Point(24, 270);
            this.lblPreview.Size = new System.Drawing.Size(592, 28);
            this.lblPreview.Tag = "card-title";
            this.lblPreview.Text = "";
            this.lblPreview.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            this.lblPreview.Name = "lblPreview";
            // 
            // lblPreviewHelp
            // 
            this.lblPreviewHelp.Location = new System.Drawing.Point(24, 300);
            this.lblPreviewHelp.Size = new System.Drawing.Size(592, 17);
            this.lblPreviewHelp.Tag = "hint";
            this.lblPreviewHelp.Text = "";
            this.lblPreviewHelp.Name = "lblPreviewHelp";
            // 
            // btnExport
            // 
            this.btnExport.Location = new System.Drawing.Point(24, 332);
            this.btnExport.Size = new System.Drawing.Size(140, 34);
            this.btnExport.Tag = "primary";
            this.btnExport.Text = "Export PDF";
            this.btnExport.Name = "btnExport";
            this.btnExport.Click += new System.EventHandler(this.btnExport_Click);
            // 
            // lblMessage
            // 
            this.lblMessage.Location = new System.Drawing.Point(180, 340);
            this.lblMessage.Size = new System.Drawing.Size(436, 17);
            this.lblMessage.Tag = "message";
            this.lblMessage.Text = "";
            this.lblMessage.Name = "lblMessage";
            // 
            // pnlSaved
            // 
            this.pnlSaved.Controls.Add(this.lblSaved);
            this.pnlSaved.Controls.Add(this.lnkOpen);
            this.pnlSaved.Location = new System.Drawing.Point(24, 376);
            this.pnlSaved.Size = new System.Drawing.Size(592, 40);
            this.pnlSaved.Tag = "callout-info";
            this.pnlSaved.Visible = false;
            this.pnlSaved.Name = "pnlSaved";
            // 
            // lblSaved
            // 
            this.lblSaved.Location = new System.Drawing.Point(10, 4);
            this.lblSaved.Size = new System.Drawing.Size(480, 32);
            this.lblSaved.Text = "Saved to Documents\\Aperture Reports. Editing is locked.";
            this.lblSaved.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            this.lblSaved.Name = "lblSaved";
            // 
            // lnkOpen
            // 
            this.lnkOpen.Location = new System.Drawing.Point(520, 12);
            this.lnkOpen.Size = new System.Drawing.Size(60, 18);
            this.lnkOpen.Tag = "link";
            this.lnkOpen.Text = "Open";
            this.lnkOpen.Name = "lnkOpen";
            this.lnkOpen.Click += new System.EventHandler(this.lnkOpen_Click);
            // 
            // GeneratePdfReportView
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(96F, 96F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi;
            this.lblTitle.Text = "Reports";
            this.lblSubtitle.Text = "PDFs are locked against editing";
            this.Name = "GeneratePdfReportView";
            this.Size = new System.Drawing.Size(1040, 600);
            this.Controls.Add(this.pnlForm);
            this.pnlForm.ResumeLayout(false);
            this.pnlForm.PerformLayout();
            this.pnlCustom.ResumeLayout(false);
            this.pnlCustom.PerformLayout();
            this.pnlSaved.ResumeLayout(false);
            this.pnlSaved.PerformLayout();
            this.flpReport.ResumeLayout(false);
            this.flpReport.PerformLayout();
            this.flpPeriod.ResumeLayout(false);
            this.flpPeriod.PerformLayout();
            this.ResumeLayout(false);
            this.PerformLayout();
        }

        #endregion

        private System.Windows.Forms.Panel pnlForm;
        private System.Windows.Forms.Label lblReport;
        private Aperture_CRM.Views.Shared.Components.ChipGroup flpReport;
        private System.Windows.Forms.RadioButton chipOperationalReport;
        private System.Windows.Forms.RadioButton chipBIReport;
        private System.Windows.Forms.Label lblReportHelp;
        private System.Windows.Forms.Label lblPeriod;
        private Aperture_CRM.Views.Shared.Components.ChipGroup flpPeriod;
        private System.Windows.Forms.RadioButton chipThisMonth;
        private System.Windows.Forms.RadioButton chipLastMonth;
        private System.Windows.Forms.RadioButton chipThisYear;
        private System.Windows.Forms.RadioButton chipCustom;
        private System.Windows.Forms.Panel pnlCustom;
        private System.Windows.Forms.Label lblFrom;
        private System.Windows.Forms.DateTimePicker dtpFrom;
        private System.Windows.Forms.Label lblTo;
        private System.Windows.Forms.DateTimePicker dtpTo;
        private System.Windows.Forms.Label lblSecPreview;
        private System.Windows.Forms.Label lblPreview;
        private System.Windows.Forms.Label lblPreviewHelp;
        private System.Windows.Forms.Button btnExport;
        private System.Windows.Forms.Label lblMessage;
        private System.Windows.Forms.Panel pnlSaved;
        private System.Windows.Forms.Label lblSaved;
        private System.Windows.Forms.Label lnkOpen;
    }
}
