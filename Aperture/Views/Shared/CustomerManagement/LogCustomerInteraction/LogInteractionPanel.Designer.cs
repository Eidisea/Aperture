using Aperture_CRM.Views.Shared.Components;
using Aperture_CRM.Models.AdminClient.StoreAdministration;
using Aperture_CRM.Models.Manager.ReportsAndAnalytics;
using Aperture_CRM.Models.Shared.Auth;
using Aperture_CRM.Models.Shared.Common;
using Aperture_CRM.Models.Shared.MessageStaff;
using Aperture_CRM.Models.Shared.ReportsAndAnalytics;
using Aperture_CRM.Models.SuperAdmin.PlatformAdministration;

namespace Aperture_CRM.Views.Shared.CustomerManagement.LogCustomerInteraction
{
    partial class LogInteractionPanel
    {
        #region Component Designer generated code

        private void InitializeComponent()
        {
            this.flpType = new Aperture_CRM.Views.Shared.Components.ChipGroup();
            this.rbInquiry = new System.Windows.Forms.RadioButton();
            this.rbComplaint = new System.Windows.Forms.RadioButton();
            this.rbFeedback = new System.Windows.Forms.RadioButton();
            this.lblCustomer = new System.Windows.Forms.Label();
            this.cboCustomer = new Aperture_CRM.Views.Shared.Components.SearchPicker();
            this.errCustomer = new System.Windows.Forms.Label();
            this.newContact = new Aperture_CRM.Views.Shared.Components.NewContactBox();
            this.pnlInquiry = new System.Windows.Forms.Panel();
            this.lblCategory = new System.Windows.Forms.Label();
            this.cboCategory = new System.Windows.Forms.ComboBox();
            this.lblItem = new System.Windows.Forms.Label();
            this.cboItem = new Aperture_CRM.Views.Shared.Components.SearchPicker();
            this.lblSubject = new System.Windows.Forms.Label();
            this.txtSubject = new System.Windows.Forms.TextBox();
            this.errSubject = new System.Windows.Forms.Label();
            this.lblChannel = new System.Windows.Forms.Label();
            this.flpChannel = new Aperture_CRM.Views.Shared.Components.ChipGroup();
            this.chipWalkIn = new System.Windows.Forms.RadioButton();
            this.chipPhone = new System.Windows.Forms.RadioButton();
            this.chipChat = new System.Windows.Forms.RadioButton();
            this.chipEmail = new System.Windows.Forms.RadioButton();
            this.lblInquiryStatus = new System.Windows.Forms.Label();
            this.cboInquiryStatus = new System.Windows.Forms.ComboBox();
            this.pnlComplaint = new System.Windows.Forms.Panel();
            this.lblComplaintType = new System.Windows.Forms.Label();
            this.cboComplaintType = new System.Windows.Forms.ComboBox();
            this.errComplaintType = new System.Windows.Forms.Label();
            this.lblPriority = new System.Windows.Forms.Label();
            this.flpPriority = new Aperture_CRM.Views.Shared.Components.ChipGroup();
            this.chipLow = new System.Windows.Forms.RadioButton();
            this.chipMedium = new System.Windows.Forms.RadioButton();
            this.chipHigh = new System.Windows.Forms.RadioButton();
            this.lblWhat = new System.Windows.Forms.Label();
            this.txtWhat = new System.Windows.Forms.TextBox();
            this.errWhat = new System.Windows.Forms.Label();
            this.lblSale = new System.Windows.Forms.Label();
            this.cboSale = new System.Windows.Forms.ComboBox();
            this.pnlComplaintNote = new System.Windows.Forms.Panel();
            this.lblComplaintNote = new System.Windows.Forms.Label();
            this.pnlFeedback = new System.Windows.Forms.Panel();
            this.lblRating = new System.Windows.Forms.Label();
            this.pnlStars = new System.Windows.Forms.Panel();
            this.errRating = new System.Windows.Forms.Label();
            this.lblComment = new System.Windows.Forms.Label();
            this.txtComment = new System.Windows.Forms.TextBox();
            this.flpType.SuspendLayout();
            this.pnlInquiry.SuspendLayout();
            this.pnlComplaint.SuspendLayout();
            this.pnlComplaintNote.SuspendLayout();
            this.pnlFeedback.SuspendLayout();
            this.flpChannel.SuspendLayout();
            this.flpPriority.SuspendLayout();
            this.SuspendLayout();
            // 
            // flpType
            // 
            this.flpType.Controls.Add(this.rbInquiry);
            this.flpType.Controls.Add(this.rbComplaint);
            this.flpType.Controls.Add(this.rbFeedback);
            this.flpType.Size = new System.Drawing.Size(400, 38);
            this.flpType.Tag = "segmented";
            this.flpType.Name = "flpType";
            // 
            // rbInquiry
            // 
            this.rbInquiry.Size = new System.Drawing.Size(130, 30);
            this.rbInquiry.Text = "Inquiry";
            this.rbInquiry.Name = "rbInquiry";
            // 
            // rbComplaint
            // 
            this.rbComplaint.Size = new System.Drawing.Size(130, 30);
            this.rbComplaint.Text = "Complaint";
            this.rbComplaint.Name = "rbComplaint";
            // 
            // rbFeedback
            // 
            this.rbFeedback.Size = new System.Drawing.Size(130, 30);
            this.rbFeedback.Text = "Feedback";
            this.rbFeedback.Name = "rbFeedback";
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
            // pnlInquiry
            // 
            this.pnlInquiry.Controls.Add(this.lblCategory);
            this.pnlInquiry.Controls.Add(this.cboCategory);
            this.pnlInquiry.Controls.Add(this.lblItem);
            this.pnlInquiry.Controls.Add(this.cboItem);
            this.pnlInquiry.Controls.Add(this.lblSubject);
            this.pnlInquiry.Controls.Add(this.txtSubject);
            this.pnlInquiry.Controls.Add(this.errSubject);
            this.pnlInquiry.Controls.Add(this.lblChannel);
            this.pnlInquiry.Controls.Add(this.flpChannel);
            this.pnlInquiry.Controls.Add(this.lblInquiryStatus);
            this.pnlInquiry.Controls.Add(this.cboInquiryStatus);
            this.pnlInquiry.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left) | System.Windows.Forms.AnchorStyles.Right));
            this.pnlInquiry.Location = new System.Drawing.Point(18, 96);
            this.pnlInquiry.Size = new System.Drawing.Size(404, 330);
            this.pnlInquiry.Name = "pnlInquiry";
            // 
            // lblCategory
            // 
            this.lblCategory.AutoSize = true;
            this.lblCategory.Location = new System.Drawing.Point(0, 0);
            this.lblCategory.Size = new System.Drawing.Size(56, 17);
            this.lblCategory.Tag = "field";
            this.lblCategory.Text = "Category";
            this.lblCategory.Name = "lblCategory";
            // 
            // cboCategory
            // 
            this.cboCategory.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left) | System.Windows.Forms.AnchorStyles.Right));
            this.cboCategory.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cboCategory.Location = new System.Drawing.Point(0, 24);
            this.cboCategory.Size = new System.Drawing.Size(404, 25);
            this.cboCategory.Name = "cboCategory";
            // 
            // lblItem
            // 
            this.lblItem.AutoSize = true;
            this.lblItem.Location = new System.Drawing.Point(0, 64);
            this.lblItem.Size = new System.Drawing.Size(105, 17);
            this.lblItem.Tag = "field";
            this.lblItem.Text = "Item (optional)";
            this.lblItem.Name = "lblItem";
            // 
            // cboItem
            // 
            this.cboItem.AccessibleDescription = "Search items";
            this.cboItem.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left) | System.Windows.Forms.AnchorStyles.Right));
            this.cboItem.Location = new System.Drawing.Point(0, 88);
            this.cboItem.Size = new System.Drawing.Size(404, 25);
            this.cboItem.Tag = "picker";
            this.cboItem.Name = "cboItem";
            // 
            // lblSubject
            // 
            this.lblSubject.AutoSize = true;
            this.lblSubject.Location = new System.Drawing.Point(0, 128);
            this.lblSubject.Size = new System.Drawing.Size(105, 17);
            this.lblSubject.Tag = "field";
            this.lblSubject.Text = "What they asked";
            this.lblSubject.Name = "lblSubject";
            // 
            // txtSubject
            // 
            this.txtSubject.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left) | System.Windows.Forms.AnchorStyles.Right));
            this.txtSubject.Location = new System.Drawing.Point(8, 154);
            this.txtSubject.MaxLength = 150;
            this.txtSubject.Size = new System.Drawing.Size(388, 25);
            this.txtSubject.Name = "txtSubject";
            // 
            // errSubject
            // 
            this.errSubject.AutoSize = true;
            this.errSubject.Location = new System.Drawing.Point(0, 182);
            this.errSubject.Size = new System.Drawing.Size(20, 17);
            this.errSubject.Tag = "field-error";
            this.errSubject.Text = "";
            this.errSubject.Name = "errSubject";
            // 
            // lblChannel
            // 
            this.lblChannel.AutoSize = true;
            this.lblChannel.Location = new System.Drawing.Point(0, 202);
            this.lblChannel.Size = new System.Drawing.Size(49, 17);
            this.lblChannel.Tag = "field";
            this.lblChannel.Text = "Channel";
            this.lblChannel.Name = "lblChannel";
            // 
            // flpChannel
            // 
            this.flpChannel.Controls.Add(this.chipWalkIn);
            this.flpChannel.Controls.Add(this.chipPhone);
            this.flpChannel.Controls.Add(this.chipChat);
            this.flpChannel.Controls.Add(this.chipEmail);
            this.flpChannel.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left) | System.Windows.Forms.AnchorStyles.Right));
            this.flpChannel.Location = new System.Drawing.Point(0, 226);
            this.flpChannel.Size = new System.Drawing.Size(404, 36);
            this.flpChannel.Tag = "chips";
            this.flpChannel.Name = "flpChannel";
            // 
            // chipWalkIn
            // 
            this.chipWalkIn.AutoSize = true;
            this.chipWalkIn.Checked = true;
            this.chipWalkIn.Text = "Walk-in";
            this.chipWalkIn.Name = "chipWalkIn";
            // 
            // chipPhone
            // 
            this.chipPhone.AutoSize = true;
            this.chipPhone.Text = "Phone";
            this.chipPhone.Name = "chipPhone";
            // 
            // chipChat
            // 
            this.chipChat.AutoSize = true;
            this.chipChat.Text = "Chat";
            this.chipChat.Name = "chipChat";
            // 
            // chipEmail
            // 
            this.chipEmail.AutoSize = true;
            this.chipEmail.Text = "Email";
            this.chipEmail.Name = "chipEmail";
            // 
            // lblInquiryStatus
            // 
            this.lblInquiryStatus.AutoSize = true;
            this.lblInquiryStatus.Location = new System.Drawing.Point(0, 268);
            this.lblInquiryStatus.Size = new System.Drawing.Size(42, 17);
            this.lblInquiryStatus.Tag = "field";
            this.lblInquiryStatus.Text = "Status";
            this.lblInquiryStatus.Name = "lblInquiryStatus";
            // 
            // cboInquiryStatus
            // 
            this.cboInquiryStatus.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left) | System.Windows.Forms.AnchorStyles.Right));
            this.cboInquiryStatus.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cboInquiryStatus.Location = new System.Drawing.Point(0, 292);
            this.cboInquiryStatus.Size = new System.Drawing.Size(404, 25);
            this.cboInquiryStatus.Name = "cboInquiryStatus";
            // 
            // pnlComplaint
            // 
            this.pnlComplaint.Controls.Add(this.lblComplaintType);
            this.pnlComplaint.Controls.Add(this.cboComplaintType);
            this.pnlComplaint.Controls.Add(this.errComplaintType);
            this.pnlComplaint.Controls.Add(this.lblPriority);
            this.pnlComplaint.Controls.Add(this.flpPriority);
            this.pnlComplaint.Controls.Add(this.lblWhat);
            this.pnlComplaint.Controls.Add(this.txtWhat);
            this.pnlComplaint.Controls.Add(this.errWhat);
            this.pnlComplaint.Controls.Add(this.lblSale);
            this.pnlComplaint.Controls.Add(this.cboSale);
            this.pnlComplaint.Controls.Add(this.pnlComplaintNote);
            this.pnlComplaint.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left) | System.Windows.Forms.AnchorStyles.Right));
            this.pnlComplaint.Location = new System.Drawing.Point(18, 96);
            this.pnlComplaint.Size = new System.Drawing.Size(404, 360);
            this.pnlComplaint.Visible = false;
            this.pnlComplaint.Name = "pnlComplaint";
            // 
            // lblComplaintType
            // 
            this.lblComplaintType.AutoSize = true;
            this.lblComplaintType.Location = new System.Drawing.Point(0, 0);
            this.lblComplaintType.Size = new System.Drawing.Size(98, 17);
            this.lblComplaintType.Tag = "field";
            this.lblComplaintType.Text = "Complaint type";
            this.lblComplaintType.Name = "lblComplaintType";
            // 
            // cboComplaintType
            // 
            this.cboComplaintType.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left) | System.Windows.Forms.AnchorStyles.Right));
            this.cboComplaintType.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cboComplaintType.Location = new System.Drawing.Point(0, 24);
            this.cboComplaintType.Size = new System.Drawing.Size(404, 25);
            this.cboComplaintType.Name = "cboComplaintType";
            // 
            // errComplaintType
            // 
            this.errComplaintType.AutoSize = true;
            this.errComplaintType.Location = new System.Drawing.Point(0, 54);
            this.errComplaintType.Size = new System.Drawing.Size(20, 17);
            this.errComplaintType.Tag = "field-error";
            this.errComplaintType.Text = "";
            this.errComplaintType.Name = "errComplaintType";
            // 
            // lblPriority
            // 
            this.lblPriority.AutoSize = true;
            this.lblPriority.Location = new System.Drawing.Point(0, 74);
            this.lblPriority.Size = new System.Drawing.Size(56, 17);
            this.lblPriority.Tag = "field";
            this.lblPriority.Text = "Priority";
            this.lblPriority.Name = "lblPriority";
            // 
            // flpPriority
            // 
            this.flpPriority.Controls.Add(this.chipLow);
            this.flpPriority.Controls.Add(this.chipMedium);
            this.flpPriority.Controls.Add(this.chipHigh);
            this.flpPriority.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left) | System.Windows.Forms.AnchorStyles.Right));
            this.flpPriority.Location = new System.Drawing.Point(0, 98);
            this.flpPriority.Size = new System.Drawing.Size(404, 36);
            this.flpPriority.Tag = "chips";
            this.flpPriority.Name = "flpPriority";
            // 
            // chipLow
            // 
            this.chipLow.AutoSize = true;
            this.chipLow.Text = "Low";
            this.chipLow.Name = "chipLow";
            // 
            // chipMedium
            // 
            this.chipMedium.AutoSize = true;
            this.chipMedium.Checked = true;
            this.chipMedium.Text = "Medium";
            this.chipMedium.Name = "chipMedium";
            // 
            // chipHigh
            // 
            this.chipHigh.AutoSize = true;
            this.chipHigh.Text = "High";
            this.chipHigh.Name = "chipHigh";
            // 
            // lblWhat
            // 
            this.lblWhat.AutoSize = true;
            this.lblWhat.Location = new System.Drawing.Point(0, 140);
            this.lblWhat.Size = new System.Drawing.Size(91, 17);
            this.lblWhat.Tag = "field";
            this.lblWhat.Text = "What happened";
            this.lblWhat.Name = "lblWhat";
            // 
            // txtWhat
            // 
            this.txtWhat.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left) | System.Windows.Forms.AnchorStyles.Right));
            this.txtWhat.Location = new System.Drawing.Point(4, 168);
            this.txtWhat.MaxLength = 500;
            this.txtWhat.Multiline = true;
            this.txtWhat.Size = new System.Drawing.Size(396, 58);
            this.txtWhat.Name = "txtWhat";
            // 
            // errWhat
            // 
            this.errWhat.AutoSize = true;
            this.errWhat.Location = new System.Drawing.Point(0, 234);
            this.errWhat.Size = new System.Drawing.Size(20, 17);
            this.errWhat.Tag = "field-error";
            this.errWhat.Text = "";
            this.errWhat.Name = "errWhat";
            // 
            // lblSale
            // 
            this.lblSale.AutoSize = true;
            this.lblSale.Location = new System.Drawing.Point(0, 254);
            this.lblSale.Size = new System.Drawing.Size(161, 17);
            this.lblSale.Tag = "field";
            this.lblSale.Text = "Related sale (optional)";
            this.lblSale.Name = "lblSale";
            // 
            // cboSale
            // 
            this.cboSale.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left) | System.Windows.Forms.AnchorStyles.Right));
            this.cboSale.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cboSale.Location = new System.Drawing.Point(0, 278);
            this.cboSale.Size = new System.Drawing.Size(404, 25);
            this.cboSale.Name = "cboSale";
            // 
            // pnlComplaintNote
            // 
            this.pnlComplaintNote.Controls.Add(this.lblComplaintNote);
            this.pnlComplaintNote.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left) | System.Windows.Forms.AnchorStyles.Right));
            this.pnlComplaintNote.Location = new System.Drawing.Point(0, 316);
            this.pnlComplaintNote.Size = new System.Drawing.Size(404, 40);
            this.pnlComplaintNote.Tag = "callout-info";
            this.pnlComplaintNote.Name = "pnlComplaintNote";
            // 
            // lblComplaintNote
            // 
            this.lblComplaintNote.Location = new System.Drawing.Point(10, 4);
            this.lblComplaintNote.Size = new System.Drawing.Size(384, 32);
            this.lblComplaintNote.Text = "Goes to Follow-ups. Staff resolve Low and Medium; a manager resolves High.";
            this.lblComplaintNote.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            this.lblComplaintNote.Name = "lblComplaintNote";
            // 
            // pnlFeedback
            // 
            this.pnlFeedback.Controls.Add(this.lblRating);
            this.pnlFeedback.Controls.Add(this.pnlStars);
            this.pnlFeedback.Controls.Add(this.errRating);
            this.pnlFeedback.Controls.Add(this.lblComment);
            this.pnlFeedback.Controls.Add(this.txtComment);
            this.pnlFeedback.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left) | System.Windows.Forms.AnchorStyles.Right));
            this.pnlFeedback.Location = new System.Drawing.Point(18, 96);
            this.pnlFeedback.Size = new System.Drawing.Size(404, 200);
            this.pnlFeedback.Visible = false;
            this.pnlFeedback.Name = "pnlFeedback";
            // 
            // lblRating
            // 
            this.lblRating.AutoSize = true;
            this.lblRating.Location = new System.Drawing.Point(0, 0);
            this.lblRating.Size = new System.Drawing.Size(42, 17);
            this.lblRating.Tag = "field";
            this.lblRating.Text = "Rating";
            this.lblRating.Name = "lblRating";
            // 
            // pnlStars
            // 
            this.pnlStars.Location = new System.Drawing.Point(0, 24);
            this.pnlStars.Size = new System.Drawing.Size(170, 30);
            this.pnlStars.Tag = "stars";
            this.pnlStars.Name = "pnlStars";
            // 
            // errRating
            // 
            this.errRating.AutoSize = true;
            this.errRating.Location = new System.Drawing.Point(0, 58);
            this.errRating.Size = new System.Drawing.Size(20, 17);
            this.errRating.Tag = "field-error";
            this.errRating.Text = "";
            this.errRating.Name = "errRating";
            // 
            // lblComment
            // 
            this.lblComment.AutoSize = true;
            this.lblComment.Location = new System.Drawing.Point(0, 80);
            this.lblComment.Size = new System.Drawing.Size(126, 17);
            this.lblComment.Tag = "field";
            this.lblComment.Text = "Comment (optional)";
            this.lblComment.Name = "lblComment";
            // 
            // txtComment
            // 
            this.txtComment.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left) | System.Windows.Forms.AnchorStyles.Right));
            this.txtComment.Location = new System.Drawing.Point(4, 108);
            this.txtComment.MaxLength = 500;
            this.txtComment.Multiline = true;
            this.txtComment.Size = new System.Drawing.Size(396, 58);
            this.txtComment.Name = "txtComment";
            // 
            // LogInteractionPanel
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(96F, 96F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi;
            this.Name = "LogInteractionPanel";
            this.flpActions.Controls.Add(this.flpType);
            this.pnlBody.Controls.Add(this.lblCustomer);
            this.pnlBody.Controls.Add(this.cboCustomer);
            this.pnlBody.Controls.Add(this.errCustomer);
            this.pnlBody.Controls.Add(this.newContact);
            this.pnlBody.Controls.Add(this.pnlInquiry);
            this.pnlBody.Controls.Add(this.pnlComplaint);
            this.pnlBody.Controls.Add(this.pnlFeedback);
            this.flpType.ResumeLayout(false);
            this.flpType.PerformLayout();
            this.pnlInquiry.ResumeLayout(false);
            this.pnlInquiry.PerformLayout();
            this.pnlComplaint.ResumeLayout(false);
            this.pnlComplaint.PerformLayout();
            this.pnlComplaintNote.ResumeLayout(false);
            this.pnlComplaintNote.PerformLayout();
            this.pnlFeedback.ResumeLayout(false);
            this.pnlFeedback.PerformLayout();
            this.flpChannel.ResumeLayout(false);
            this.flpChannel.PerformLayout();
            this.flpPriority.ResumeLayout(false);
            this.flpPriority.PerformLayout();
            this.ResumeLayout(false);
            this.PerformLayout();
        }

        #endregion

        private Aperture_CRM.Views.Shared.Components.ChipGroup flpType;
        private System.Windows.Forms.RadioButton rbInquiry;
        private System.Windows.Forms.RadioButton rbComplaint;
        private System.Windows.Forms.RadioButton rbFeedback;
        private System.Windows.Forms.Label lblCustomer;
        private Aperture_CRM.Views.Shared.Components.SearchPicker cboCustomer;
        private System.Windows.Forms.Label errCustomer;
        private Aperture_CRM.Views.Shared.Components.NewContactBox newContact;
        private System.Windows.Forms.Panel pnlInquiry;
        private System.Windows.Forms.Label lblCategory;
        private System.Windows.Forms.ComboBox cboCategory;
        private System.Windows.Forms.Label lblItem;
        private Aperture_CRM.Views.Shared.Components.SearchPicker cboItem;
        private System.Windows.Forms.Label lblSubject;
        private System.Windows.Forms.TextBox txtSubject;
        private System.Windows.Forms.Label errSubject;
        private System.Windows.Forms.Label lblChannel;
        private Aperture_CRM.Views.Shared.Components.ChipGroup flpChannel;
        private System.Windows.Forms.RadioButton chipWalkIn;
        private System.Windows.Forms.RadioButton chipPhone;
        private System.Windows.Forms.RadioButton chipChat;
        private System.Windows.Forms.RadioButton chipEmail;
        private System.Windows.Forms.Label lblInquiryStatus;
        private System.Windows.Forms.ComboBox cboInquiryStatus;
        private System.Windows.Forms.Panel pnlComplaint;
        private System.Windows.Forms.Label lblComplaintType;
        private System.Windows.Forms.ComboBox cboComplaintType;
        private System.Windows.Forms.Label errComplaintType;
        private System.Windows.Forms.Label lblPriority;
        private Aperture_CRM.Views.Shared.Components.ChipGroup flpPriority;
        private System.Windows.Forms.RadioButton chipLow;
        private System.Windows.Forms.RadioButton chipMedium;
        private System.Windows.Forms.RadioButton chipHigh;
        private System.Windows.Forms.Label lblWhat;
        private System.Windows.Forms.TextBox txtWhat;
        private System.Windows.Forms.Label errWhat;
        private System.Windows.Forms.Label lblSale;
        private System.Windows.Forms.ComboBox cboSale;
        private System.Windows.Forms.Panel pnlComplaintNote;
        private System.Windows.Forms.Label lblComplaintNote;
        private System.Windows.Forms.Panel pnlFeedback;
        private System.Windows.Forms.Label lblRating;
        private System.Windows.Forms.Panel pnlStars;
        private System.Windows.Forms.Label errRating;
        private System.Windows.Forms.Label lblComment;
        private System.Windows.Forms.TextBox txtComment;
    }
}
