using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using Aperture_CRM.Services;
using Aperture_CRM.Themes;
using Aperture_CRM.Views.Shared.Components;

namespace Aperture_CRM.Views.Shared
{
    /// <summary>
    /// The sidebar's two ends and the signed-in user in the header. At the top, Aperture's mark and wordmark (the product);
    /// at the bottom, a compact workspace card for the store the user works in: its name, the branch (a switcher where the
    /// role can change it), a quiet plan line and a settings button for who can open Store settings. The header's right end
    /// shows "Name · Role" beside the avatar. Built in code at load; the designer file is unchanged.
    /// </summary>
    public partial class MainShellForm
    {
        private Panel _workspace;
        private Label _planLine;
        private Label _workspaceSettings;   // a Label: the theme restyles every Button

        /// <summary>The name and role beside the avatar (both open the account menu, as the avatar does).</summary>
        private void UseProfileLine()
        {
            foreach (var l in new[] { lblUserName, lblUserRole })
            {
                l.Parent?.Controls.Remove(l);
                pnlTopBar.Controls.Add(l);
                l.AutoSize = true;
                l.AutoEllipsis = false;
                l.Anchor = AnchorStyles.Top | AnchorStyles.Right;   // move with the avatar when the top bar resizes
                l.Visible = true;
                l.Cursor = Cursors.Hand;
                l.BackColor = Color.Transparent;
                l.Click += (s, e) => ShowUserMenu();
                // the theme and the branch list can change the text or font after the first layout: keep it beside the avatar
                l.SizeChanged += (s, e) => { if (IsHandleCreated) LayoutTopBar(); };
            }
            lblUserName.Font = UiTheme.Font(Tokens.BodyStrong, this);
            lblUserName.ForeColor = Tokens.Text;
            lblUserRole.Font = UiTheme.Font(Tokens.Body, this);
            lblUserRole.ForeColor = Tokens.Muted;
            lblUserRole.Text = "· " + RoleLine();
        }

        private string RoleLine() => Session.Role == Roles.SuperAdmin ? "Super Admin" : RoleName(Session.Role);

        /// <summary>Places the name and role right of <paramref name="right"/>'s left edge; returns where they start.</summary>
        private int LayoutProfileLine(int right)
        {
            if (lblUserName.Parent != pnlTopBar) return right;
            int px(float v) => UiTheme.Px(this, v);
            var gap = px(8);
            lblUserRole.Location = new Point(right - gap - lblUserRole.Width, (pnlTopBar.Height - lblUserRole.Height) / 2);
            lblUserName.Location = new Point(lblUserRole.Left - px(2) - lblUserName.Width, (pnlTopBar.Height - lblUserName.Height) / 2);
            return lblUserName.Left;
        }

        /// <summary>The workspace card: the store's name, its branch line and plan, and the settings button.</summary>
        private void BuildWorkspace()
        {
            _workspace = new Panel { Name = "pnlWorkspace", BackColor = Tokens.Page, AccessibleName = "Store workspace" };
            _workspace.Paint += (s, e) =>
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                var r = new Rectangle(0, 0, _workspace.Width - 1, _workspace.Height - 1);
                var d = UiTheme.Px(this, Tokens.RControl) * 2;
                using (var path = new GraphicsPath())
                using (var pen = new Pen(Tokens.Line))
                {
                    path.AddArc(r.Left, r.Top, d, d, 180, 90);
                    path.AddArc(r.Right - d, r.Top, d, d, 270, 90);
                    path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
                    path.AddArc(r.Left, r.Bottom - d, d, d, 90, 90);
                    path.CloseFigure();
                    e.Graphics.DrawPath(pen, path);
                }
            };
            foreach (var l in new Control[] { lblStore, lblBranchPill })
            {
                l.Parent?.Controls.Remove(l);
                _workspace.Controls.Add(l);
                l.BackColor = Tokens.Page;
            }
            lblStore.AutoEllipsis = true;
            lblBranchPill.AutoEllipsis = true;
            lblBranchPill.Font = UiTheme.Font(Tokens.Body, this);
            lblBranchPill.ForeColor = Tokens.TextLabel;

            _planLine = new Label { Name = "lblPlanLine", AutoEllipsis = true, BackColor = Tokens.Page, ForeColor = Tokens.Muted, Font = UiTheme.Font(Tokens.Label, this) };
            _planLine.Text = PlanLine();
            _workspace.Controls.Add(_planLine);
            var tips = new ToolTip();
            if (Session.SubscriptionEnd != null) tips.SetToolTip(_planLine, $"{PlanName(Session.PlanCode)} plan, renews {Session.SubscriptionEnd.Value:MMMM d, yyyy}");
            tips.SetToolTip(lblStore, Session.CompanyName);

            _workspaceSettings = new Label { Name = "btnWorkspaceSettings", Text = "", AccessibleName = "Store settings", AccessibleRole = AccessibleRole.PushButton };
            _workspaceSettings.Paint += (s, e) =>
            {
                var size = UiTheme.Px(this, 14);
                var b = _workspaceSettings;
                var hot = b.ClientRectangle.Contains(b.PointToClient(Cursor.Position));
                if (hot) using (var bg = new SolidBrush(Tokens.LineStrong)) e.Graphics.FillRectangle(bg, b.ClientRectangle);
                UiTheme.DrawIcon(e.Graphics, Icons.Sliders, new RectangleF((b.Width - size) / 2f, (b.Height - size) / 2f, size, size), hot ? Tokens.Text : Tokens.Muted);
            };
            _workspaceSettings.MouseEnter += (s, e) => _workspaceSettings.Invalidate();
            _workspaceSettings.MouseLeave += (s, e) => _workspaceSettings.Invalidate();
            _workspaceSettings.BackColor = Tokens.Page;
            _workspaceSettings.Cursor = Cursors.Hand;
            _workspaceSettings.Visible = Features.Has(Feature.StoreSettings);
            _workspaceSettings.Click += (s, e) => Open(Feature.StoreSettings);
            new ToolTip().SetToolTip(_workspaceSettings, "Store settings");
            _workspace.Controls.Add(_workspaceSettings);

            pnlSidebar.Controls.Add(_workspace);
            _workspace.BringToFront();

            lblWordmark.Text = "Aperture";
            lblWordmark.AutoSize = false;
            lblWordmark.Font = UiTheme.Font(Tokens.CardTitle, this);
            lblWordmark.ForeColor = Tokens.Text;
            lblWordmark.BackColor = pnlSidebar.BackColor;
        }

        /// <summary>"Premium · renews Nov 2027" (the full date in its tooltip), or the plan alone when the end date is unknown.</summary>
        private string PlanLine()
        {
            if (string.IsNullOrEmpty(Session.PlanCode)) return "";
            var end = Session.SubscriptionEnd;
            return PlanName(Session.PlanCode) + (end == null ? " plan" : $" · renews {end.Value:MMM yyyy}");
        }

        /// <summary>
        /// The sidebar's top (mark, wordmark, fold button) and its workspace card at the bottom; returns the card's top edge
        /// (the nav list stops above it). Collapsed, only the mark stays at the top and the fold button takes the card's place.
        /// </summary>
        private int LayoutSidebarEnds()
        {
            int px(float v) => UiTheme.Px(this, v);
            var side = px(Tokens.SidebarPad);
            var w = pnlSidebar.ClientSize.Width;
            var h = pnlSidebar.ClientSize.Height;

            picMark.Location = new Point(_collapsed ? (w - picMark.Width) / 2 : px(16), px(16));
            btnCollapse.Size = new Size(px(24), px(24));
            btnCollapse.Anchor = AnchorStyles.Top | AnchorStyles.Left;
            lblWordmark.Visible = !_collapsed && _workspace != null;
            if (_workspace == null) return h;
            lblWordmark.SetBounds(picMark.Right + px(10), picMark.Top, w - picMark.Right - px(10) - side - px(28), picMark.Height);
            lblWordmark.TextAlign = ContentAlignment.MiddleLeft;

            if (_collapsed)
            {
                _workspace.Visible = false;
                btnCollapse.Location = new Point((w - btnCollapse.Width) / 2, h - px(16) - btnCollapse.Height);
                return btnCollapse.Top;
            }
            btnCollapse.Location = new Point(w - side - btnCollapse.Width, picMark.Top + (picMark.Height - btnCollapse.Height) / 2);

            // the card's type (set here, as the theme restyles the sidebar after load): name 12 px semibold, branch 12 px, plan 11 px muted
            lblStore.Font = UiTheme.Font(Tokens.BodyStrong, this);
            lblStore.ForeColor = Tokens.Text;
            lblBranchPill.Font = UiTheme.Font(Tokens.Body, this);
            lblBranchPill.ForeColor = Tokens.TextLabel;
            _planLine.Font = UiTheme.Font(Tokens.Label, this);
            _planLine.ForeColor = Tokens.Muted;
            lblWordmark.Font = UiTheme.Font(Tokens.CardTitle, this);
            lblWordmark.ForeColor = Tokens.Text;
            // no fixed height: 10 px top and bottom, 12 px sides, each line as tall as its font, 12 px below the card
            var padY = px(10);
            var pad = px(12);
            var line = TextRenderer.MeasureText("Ag", lblStore.Font).Height + px(1);
            var small = TextRenderer.MeasureText("Ag", _planLine.Font).Height + px(1);
            var cardW = w - side * 2;
            var gear = px(24);
            var inner = cardW - pad * 2;
            lblStore.SetBounds(pad, padY, inner - (_workspaceSettings.Visible ? gear + px(4) : 0), line);
            _workspaceSettings.SetBounds(cardW - pad - gear + px(6), padY - px(3), gear, gear);
            lblBranchPill.SetBounds(pad, lblStore.Bottom + px(2), inner, line);
            lblBranchPill.Visible = Session.CanSwitchBranch || !string.IsNullOrEmpty(Session.BranchName);
            var y = lblBranchPill.Visible ? lblBranchPill.Bottom : lblStore.Bottom;
            _planLine.Visible = _planLine.Text.Length > 0;
            _planLine.SetBounds(pad, y + px(2), inner, small);
            if (_planLine.Visible) y = _planLine.Bottom;
            var cardH = y + padY;
            _workspace.SetBounds(side, h - px(12) - cardH, cardW, cardH);
            _workspace.Visible = true;
            _workspace.Invalidate();
            return _workspace.Top;
        }
    }
}
