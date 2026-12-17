using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using Aperture_CRM.Services;
using Aperture_CRM.Themes;
using Aperture_CRM.Views.Shared.Base;
using Aperture_CRM.Views.SuperAdmin.PlatformAdministration.ManageTenantsAndSubscriptions;
using Aperture_CRM.Views.SuperAdmin.PlatformAdministration.ViewMasterDashboard;

namespace Aperture_CRM.Views.Shared
{
    /// <summary>
    /// The Super Admin's shell: one full-width header instead of a sidebar with a single item. The mark and "Aperture
    /// platform" sit on the left, Overview and Tenants &amp; Subscriptions are the header's two tabs, and the Platform screen
    /// shows the chosen one without a tab bar of its own. The store-level search is not shown (there is nothing to search).
    /// </summary>
    public partial class MainShellForm
    {
        private readonly List<Label> _platformTabs = new List<Label>();
        private static readonly string[] PlatformTabKeys = { "Overview", "Tenants" };
        private static readonly string[] PlatformTabNames = { "Overview", "Tenants & Subscriptions" };
        private string _platformTab = "Overview";

        private static bool IsPlatform => Session.Role == Roles.SuperAdmin;

        private void UsePlatformHeader()
        {
            pnlSidebar.Visible = false;
            btnSearch.Visible = false;
            lblCrumb.Visible = false;
            picMark.Parent = pnlTopBar;
            lblStore.Parent = pnlTopBar;
            lblStore.Visible = true;
            for (var i = 0; i < PlatformTabKeys.Length; i++)
            {
                var key = PlatformTabKeys[i];
                var tab = new Label
                {
                    Name = "lnkPlatform" + key, Text = PlatformTabNames[i], AutoSize = false, TextAlign = ContentAlignment.MiddleCenter,
                    Cursor = Cursors.Hand, BackColor = Color.Transparent, AccessibleRole = AccessibleRole.PageTab, AccessibleName = PlatformTabNames[i]
                };
                tab.Click += (s, e) => OpenPlatformTab(key);
                tab.Paint += (s, e) =>
                {
                    if (_platformTab != key) return;
                    using (var b = new SolidBrush(Tokens.Amber))
                        e.Graphics.FillRectangle(b, 0, tab.Height - UiTheme.Px(this, 2), tab.Width, UiTheme.Px(this, 2));
                };
                pnlTopBar.Controls.Add(tab);
                _platformTabs.Add(tab);
            }
            MarkPlatformTab(_platformTab);
        }

        /// <summary>Header layout for the Super Admin: mark, product name, the two tabs; the right side stays as for everyone.</summary>
        private void LayoutPlatformHeader()
        {
            int px(float v) => UiTheme.Px(this, v);
            var h = pnlTopBar.Height;
            picMark.Location = new Point(px(20), (h - picMark.Height) / 2);
            lblStore.Font = UiTheme.Font(Tokens.BodyStrong, this);
            lblStore.ForeColor = Tokens.Text;
            lblStore.AutoSize = true;
            lblStore.Location = new Point(picMark.Right + px(10), (h - lblStore.PreferredHeight) / 2);
            var x = lblStore.Left + lblStore.PreferredWidth + px(28);
            foreach (var tab in _platformTabs)
            {
                tab.Font = UiTheme.Font(Tokens.Body, this);
                var w = TextRenderer.MeasureText(tab.Text, UiTheme.Font(Tokens.BodyStrong, this)).Width + px(20);
                tab.SetBounds(x, 0, w, h);
                x = tab.Right + px(4);
            }
        }

        private void OpenPlatformTab(string key)
        {
            (Open(Feature.Platform) as PlatformView)?.ShowTab(key);
        }

        private void MarkPlatformTab(string key)
        {
            _platformTab = key;
            for (var i = 0; i < _platformTabs.Count; i++)
            {
                var on = PlatformTabKeys[i] == key;
                _platformTabs[i].ForeColor = on ? Tokens.Text : Tokens.Muted;
                _platformTabs[i].Font = UiTheme.Font(on ? Tokens.BodyStrong : Tokens.Body, this);
                _platformTabs[i].Invalidate();
            }
        }

        /// <summary>A newly created Platform screen drops its own tab bar and follows the header's tabs.</summary>
        private void AdoptPlatformView(ViewBase view)
        {
            if (!IsPlatform || !(view is PlatformView platform)) return;
            platform.TabShown += MarkPlatformTab;
            platform.UseTopTabs();
        }
    }
}
