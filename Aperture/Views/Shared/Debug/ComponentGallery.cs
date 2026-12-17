using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using Aperture_CRM.Themes;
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
    /// <summary>
    /// Phase 2 test form, compiled into Debug builds only (the csproj removes Forms\Debug from Release).
    /// Shows one of each shared component with sample data; no API calls. Run: "Aperture CRM.exe --gallery".
    /// </summary>
    public partial class ComponentGallery : Form
    {
        /// <summary>The words of plan section 6, each with the record it belongs to.</summary>
        public static readonly (string Word, string Kind)[] PlanWords =
        {
            ("Contact", null), ("Customer", null), ("Inactive", null),
            ("New", null), ("Active", null), ("At risk", null), ("Lost", null),
            ("Open", "inquiry"), ("Waiting for stock", null), ("Converted", null), ("Closed", null),
            ("Open", "complaint"), ("In progress", null), ("Resolved", null), ("Overdue", null),
            ("Low", null), ("Medium", null), ("High", null),
            ("Recorded", null), ("Voided", null),
            ("In stock", null), ("Low stock", null), ("Out of stock", null),
            ("Waiting", null), ("Contacted", null), ("Sold", null), ("Not interested", null),
            ("Pending", null), ("Retained", null), ("No response", null),
            ("Disabled", null), ("Suspended", null),
        };

        private sealed class SampleRow
        {
            public string CustomerName { get; set; }
            public string ContactNumber { get; set; }
            public string Status { get; set; }
            public string LastSale { get; set; }
            public decimal LifetimeValue { get; set; }
        }

        private static readonly PickItem[] People =
        {
            new PickItem(1, "Bea Ramos", "0917 555 0142 · last sale Oct 24", "Customer") { ShowInitials = true },
            new PickItem(2, "Albert Benitez", "0919 555 0163 · new this month", "Contact") { ShowInitials = true },
            new PickItem(3, "Carla Mendoza", "0920 555 0110 · last sale Nov 8", "Customer") { ShowInitials = true },
            new PickItem(4, "Jun Dela Peña", "0918 555 0190 · waiting for an item", "Contact") { ShowInitials = true },
        };

        public ComponentGallery()
        {
            InitializeComponent();
        }

        /// <summary>The panel open now, if any (the screenshot harness reads it).</summary>
        public GalleryPanel OpenPanel { get; private set; }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            UiTheme.Apply(this);

            BigNumbers.SetBigNums(pnlBigNums, new[]
            {
                new BigNum("₱486k", "Sales this month", "▲ 12% vs October", Trend.Up),
                new BigNum("9", "New customers", "▲ 3 vs October", Trend.Up),
                new BigNum("6", "Open complaints", "2 past the time limit", Trend.Down),
                new BigNum("4", "Waiting for stock", "1 item back in stock"),
            });

            dgvSample.ShowRows(new[]
            {
                new SampleRow { CustomerName = "Bea Ramos", ContactNumber = "0917 555 0142", Status = "Customer", LastSale = "Nov 2", LifetimeValue = 184370m },
                new SampleRow { CustomerName = "Paolo Reyes", ContactNumber = "0906 555 0168", Status = "Customer", LastSale = "Today", LifetimeValue = 10450m },
                new SampleRow { CustomerName = "Ana Lim", ContactNumber = "0919 555 0121", Status = "Customer", LastSale = "Today", LifetimeValue = 52990m },
                new SampleRow { CustomerName = "Rico Tan", ContactNumber = "0945 555 0187", Status = "Contact", LastSale = "—", LifetimeValue = 0m },
                new SampleRow { CustomerName = "Liza Ocampo", ContactNumber = "0927 555 0133", Status = "Inactive", LastSale = "Mar 3", LifetimeValue = 1111.10m },
            },
                new Col(nameof(SampleRow.CustomerName), "Name", weight: 160),
                new Col(nameof(SampleRow.ContactNumber), "Mobile number", weight: 115),
                new Col(nameof(SampleRow.Status), "Status", weight: 95),
                new Col(nameof(SampleRow.LastSale), "Last sale", weight: 90),
                new Col(nameof(SampleRow.LifetimeValue), "Lifetime value", UiBinding.Money, 110));
            if (dgvSample.Rows.Count > 1) dgvSample.Rows[1].Selected = true;

            TimelineView.SetTimeline(pnlTimeline, new[]
            {
                new TimelineEntry("Complaint · repair came back late", "High · logged by Jessa", "Nov 12", "In progress", TimelineDot.Red),
                new TimelineEntry("Sale · OR 1042", "Fujifilm X-T5 body + 1 more · ₱92,990.00", "Nov 2", "Recorded", TimelineDot.Amber),
            }, entry => UiTheme.SetFieldError(txtMobile, null));

            SearchPicker.BindPicker(cboCustomer, (q, ct) => Task.FromResult<IList<PickItem>>(People
                .Where(p => q.Length == 0 || p.Text.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0).ToList()),
                "Add contact", () => Task.FromResult<PickItem>(null));
            SearchPicker.SetPicked(cboCustomer, People[0]);

            ChipGroup.SetChips(flpPayment, new[] { "Cash", "Card", "E-Wallet", "Bank Transfer" }, "Cash");

            txtMobile.Text = "0917 555 014";
            UiTheme.SetFieldError(txtMobile, "Enter the full mobile number: 11 digits, like 0917 555 0142.");

            foreach (var (word, kind) in PlanWords)
            {
                var pill = new Label { Tag = "status-pill", Margin = new Padding(0, 0, UiTheme.Px(this, Tokens.ChipGap), UiTheme.Px(this, Tokens.ChipGap)) };
                flpPills.Controls.Add(pill);
                UiTheme.SetStatus(pill, word, kind);
            }
        }

        /// <summary>Opens the sample side panel over the gallery's content.</summary>
        public GalleryPanel ShowPanel()
        {
            if (OpenPanel != null) return OpenPanel;
            var panel = new GalleryPanel();
            panel.Closed += (s, e) => OpenPanel = null;
            OpenPanel = panel;
            panel.ShowIn(pnlStage);
            return panel;
        }

        private void btnOpenPanel_Click(object sender, EventArgs e) => ShowPanel();
    }
}
