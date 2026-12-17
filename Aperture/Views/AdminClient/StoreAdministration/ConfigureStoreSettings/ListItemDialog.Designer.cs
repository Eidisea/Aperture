namespace Aperture_CRM.Views.AdminClient.StoreAdministration.ConfigureStoreSettings
{
    partial class ListItemDialog
    {
        #region Windows Form Designer generated code

        private void InitializeComponent()
        {
            this.lblName = new System.Windows.Forms.Label();
            this.txtName = new System.Windows.Forms.TextBox();
            this.errName = new System.Windows.Forms.Label();
            this.lblKind = new System.Windows.Forms.Label();
            this.flpKind = new Aperture_CRM.Views.Shared.Components.ChipGroup();
            this.chipProduct = new System.Windows.Forms.RadioButton();
            this.chipService = new System.Windows.Forms.RadioButton();
            this.lblKindHelp = new System.Windows.Forms.Label();
            this.flpKind.SuspendLayout();
            this.SuspendLayout();
            // 
            // lblName
            // 
            this.lblName.AutoSize = true;
            this.lblName.Location = new System.Drawing.Point(24, 8);
            this.lblName.Size = new System.Drawing.Size(28, 17);
            this.lblName.Tag = "field";
            this.lblName.Text = "Name";
            this.lblName.Name = "lblName";
            // 
            // txtName
            // 
            this.txtName.Location = new System.Drawing.Point(28, 34);
            this.txtName.MaxLength = 60;
            this.txtName.Size = new System.Drawing.Size(464, 25);
            this.txtName.Name = "txtName";
            // 
            // errName
            // 
            this.errName.AutoSize = true;
            this.errName.Location = new System.Drawing.Point(24, 62);
            this.errName.Size = new System.Drawing.Size(20, 17);
            this.errName.Tag = "field-error";
            this.errName.Text = "";
            this.errName.Name = "errName";
            // 
            // lblKind
            // 
            this.lblKind.AutoSize = true;
            this.lblKind.Location = new System.Drawing.Point(24, 84);
            this.lblKind.Size = new System.Drawing.Size(28, 17);
            this.lblKind.Tag = "field";
            this.lblKind.Text = "Kind";
            this.lblKind.Name = "lblKind";
            // 
            // flpKind
            // 
            this.flpKind.Controls.Add(this.chipProduct);
            this.flpKind.Controls.Add(this.chipService);
            this.flpKind.Location = new System.Drawing.Point(24, 108);
            this.flpKind.Size = new System.Drawing.Size(472, 36);
            this.flpKind.Tag = "chips";
            this.flpKind.Name = "flpKind";
            // 
            // chipProduct
            // 
            this.chipProduct.AutoSize = true;
            this.chipProduct.Checked = true;
            this.chipProduct.Text = "Product";
            this.chipProduct.Name = "chipProduct";
            // 
            // chipService
            // 
            this.chipService.AutoSize = true;
            this.chipService.Text = "Service";
            this.chipService.Name = "chipService";
            // 
            // lblKindHelp
            // 
            this.lblKindHelp.Location = new System.Drawing.Point(24, 148);
            this.lblKindHelp.Size = new System.Drawing.Size(472, 17);
            this.lblKindHelp.Tag = "hint";
            this.lblKindHelp.Text = "A service has no stock: it shows in the sale and inquiry pickers, not in Stock.";
            this.lblKindHelp.Name = "lblKindHelp";
            // 
            // ListItemDialog
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(96F, 96F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi;
            this.ClientSize = new System.Drawing.Size(520, 330);
            this.btnSave.Text = "Save";
            this.lblTitle.Text = "Add category";
            this.lblSubtitle.Text = "Deactivated values stay on old records.";
            this.Name = "ListItemDialog";
            this.Text = "Store settings";
            this.pnlFields.Controls.Add(this.lblName);
            this.pnlFields.Controls.Add(this.txtName);
            this.pnlFields.Controls.Add(this.errName);
            this.pnlFields.Controls.Add(this.lblKind);
            this.pnlFields.Controls.Add(this.flpKind);
            this.pnlFields.Controls.Add(this.lblKindHelp);
            this.flpKind.ResumeLayout(false);
            this.flpKind.PerformLayout();
            this.ResumeLayout(false);
            this.PerformLayout();
        }

        #endregion

        private System.Windows.Forms.Label lblName;
        private System.Windows.Forms.TextBox txtName;
        private System.Windows.Forms.Label errName;
        private System.Windows.Forms.Label lblKind;
        private Aperture_CRM.Views.Shared.Components.ChipGroup flpKind;
        private System.Windows.Forms.RadioButton chipProduct;
        private System.Windows.Forms.RadioButton chipService;
        private System.Windows.Forms.Label lblKindHelp;
    }
}
