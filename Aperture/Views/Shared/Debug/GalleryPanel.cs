using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Aperture_CRM.Themes;
using Aperture_CRM.Views.Shared.Base;
using Aperture_CRM.Views.Shared.Components;
using Aperture_CRM.Models.AdminClient.StoreAdministration;
using Aperture_CRM.Models.Manager.ReportsAndAnalytics;
using Aperture_CRM.Models.Shared.Auth;
using Aperture_CRM.Models.Shared.Common;
using Aperture_CRM.Models.Shared.MessageStaff;
using Aperture_CRM.Models.Shared.ReportsAndAnalytics;
using Aperture_CRM.Models.SuperAdmin.PlatformAdministration;

namespace Aperture_CRM.Views.Shared.Debug
{
    /// <summary>Debug builds only: a sample side panel (header pill, actions, picker, chips, field error, timeline).</summary>
    public partial class GalleryPanel : SidePanelBase
    {
        private static readonly TimelineEntry[] History =
        {
            new TimelineEntry("Complaint · repair came back late", "High · logged by Jessa", "Nov 12", "In progress", TimelineDot.Red),
            new TimelineEntry("Sale · OR 1042", "Fujifilm X-T5 body + 1 more · ₱92,990.00", "Nov 2", "Recorded", TimelineDot.Amber),
            new TimelineEntry("Inquiry · XF 56mm f/1.2 availability", "Walk-in", "Oct 28", "Converted"),
        };

        public GalleryPanel()
        {
            InitializeComponent();
            AllowRecordAnother = true;
        }

        protected override Task OnLoadDataAsync()
        {
            SetHeader("Bea Ramos", "Customer", "0917 555 0142 · bea.ramos@example.com · Customer since Mar 2025");
            var bea = new PickItem(1, "Bea Ramos", "0917 555 0142 · last sale Oct 24", "Customer") { ShowInitials = true };
            SearchPicker.BindPicker(cboPCustomer, (q, ct) => Task.FromResult<IList<PickItem>>(new List<PickItem> { bea }), "Add contact",
                () => Task.FromResult<PickItem>(null));
            SearchPicker.SetPicked(cboPCustomer, bea);
            ChipGroup.SetChips(flpPriority, new[] { "Low", "Medium", "High" }, "Medium");
            ChipGroup.SetChips(flpHistory, new[] { "All", "Sales", "Inquiries", "Complaints", "Waitlist" }, "All");
            TimelineView.SetTimeline(pnlHistory, History, entry => { });
            return Task.CompletedTask;
        }

        protected override Task<bool> SaveAsync()
        {
            if (string.IsNullOrWhiteSpace(txtDetails.Text))
                return Task.FromResult(Fail("Describe the complaint (500 characters or fewer).", txtDetails));
            return Task.FromResult(true);
        }

        protected override void ResetForAnother()
        {
            txtDetails.Text = "";
            ChipGroup.SelectChip(flpPriority, "Medium");
        }

        /// <summary>For the screenshot harness: try to save with the details empty, then with details.</summary>
        public void SaveForTest(string details)
        {
            txtDetails.Text = details ?? "";
            btnSave.PerformClick();
        }
    }
}
