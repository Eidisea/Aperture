using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using Aperture_CRM.Services;
using Aperture_CRM.Themes;
using Aperture_CRM.Views.Shared.Components;
using Aperture_CRM.Models.AdminClient.StoreAdministration;
using Aperture_CRM.Models.Manager.ReportsAndAnalytics;
using Aperture_CRM.Models.Shared.Auth;
using Aperture_CRM.Models.Shared.Common;
using Aperture_CRM.Models.Shared.MessageStaff;
using Aperture_CRM.Models.Shared.ReportsAndAnalytics;
using Aperture_CRM.Models.SuperAdmin.PlatformAdministration;

namespace Aperture_CRM.Views.Shared.Base
{
    /// <summary>
    /// Every record and entry form opens in this (plan 8.5, UI Guide "Planned screens"): a 440 px panel that
    /// slides in from the right over a 30 % veil (560 px for a panel that holds a table: PanelWidth). Header: title, status pill, subtitle, main actions, close ✕.
    /// A scrolling body (pnlBody) that the derived panel fills in its designer. Footer: "Enter saves · Esc
    /// closes", Cancel and Save. After a save the footer shows "Saved" and, when AllowRecordAnother is on,
    /// Record another.
    /// </summary>
    public partial class SidePanelBase : UserControl
    {
        private Control _host, _veil;

        public SidePanelBase()
        {
            InitializeComponent();
            lblStatus2.Visible = false;   // the second pill shows only when a panel sets it
            lblMessage.VisibleChanged += (s, e) => SyncFooter();
            lblMessage.TextChanged += (s, e) => SyncFooter();
            btnSave.TextChanged += (s, e) => FitSave();
        }

        protected bool IsRuntime => !DesignMode && LicenseManager.UsageMode != LicenseUsageMode.Designtime;

        /// <summary>Shows Record another after a save (plan: Record sale, Log interaction, Add contact).</summary>
        [DefaultValue(false)]
        public bool AllowRecordAnother { get; set; }

        /// <summary>True after a successful save, until Record another starts a new one.</summary>
        [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public bool IsSaved { get; private set; }

        /// <summary>What the footer says after a save: "Saved", or the plan's detail ("Sale saved. OR 1042 · ₱92,990.00").</summary>
        protected string SavedMessage { get; set; } = "Saved";

        /// <summary>Raised after every successful save (the list behind refreshes).</summary>
        public event EventHandler Saved;

        /// <summary>Raised when the panel has closed.</summary>
        public event EventHandler Closed;

        /// <summary>The panel's width in logical px: 440, or 560 for a panel that holds a table (Revisions R3, the graph detail).</summary>
        protected virtual int PanelWidth => Tokens.WSidePanel;

        /// <summary>
        /// Set by a panel that opened this one in its place (the graph detail opening a record): the header then shows
        /// a Back button that brings that panel back as it was.
        /// </summary>
        [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public Func<SidePanelBase> BackTo { get; set; }

        /// <summary>The Back button's text ("Back to graph").</summary>
        [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public string BackText { get; set; } = "Back";

        // ---------------- open and close ----------------
        /// <summary>Opens the panel over host (the shell's content area): veil, then the slide-in from the right.</summary>
        public async void ShowIn(Control host)
        {
            if (host == null || _host != null) return;
            _host = host;
            ChartTheme.HideChartTip(host);   // a graph's hover card never stays on top of the panel (Revisions R4)
            var width = UiTheme.Px(host, PanelWidth);
            _veil = SidePanelLook.ShowVeil(host, width);
            Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Right;
            SetBounds(host.ClientSize.Width, 0, width, host.ClientSize.Height);
            ShowBackButton();
            host.Controls.Add(this);
            BringToFront();
            UiTheme.Apply(this);
            LayoutHeader();
            SidePanelLook.SlideIn(this, host.ClientSize.Width - width, FocusFirstField);
            await LoadAsync();
        }

        /// <summary>
        /// U4 (redesign spec, Follow-ups): opens the panel docked at the right of a list, 400 px, with no veil and no
        /// slide, so the list stays in view and usable beside it. The same content, rules and keys as the slide-over.
        /// </summary>
        public async void ShowDocked(Control host, int width = 400)
        {
            if (host == null || _host != null) return;
            _host = host;
            Dock = DockStyle.Right;
            Width = UiTheme.Px(host, width);
            ShowBackButton();
            host.Controls.Add(this);
            SendToBack();   // docked first: the full height at the right, before the list's tool row and the list
            UiTheme.Apply(this);
            LayoutHeader();
            await LoadAsync();
        }

        /// <summary>Docked beside a list (U4) rather than over the screen.</summary>
        public bool IsDocked => Dock == DockStyle.Right;

        private async Task LoadAsync()
        {
            try { await OnLoadDataAsync(); }
            catch (ApiException ex) { Fail(ex.Message); }
        }

        /// <summary>
        /// Replaces this panel with next in the same place, without a new slide or veil (the customer panel
        /// switching to Edit, and back). Returns next.
        /// </summary>
        public async void SwitchTo(SidePanelBase next)
        {
            var host = _host;
            if (host == null || next == null) return;
            next._host = host;
            next._veil = _veil;
            _veil = null;
            _host = null;
            next.Anchor = Anchor;
            if (IsDocked) { next.Dock = DockStyle.Right; next.Width = Width; }   // a docked pane stays docked (U4)
            else
            {
                // each panel keeps its own width (the 560 px graph detail switching to a 440 px record, and back)
                var width = UiTheme.Px(host, next.PanelWidth);
                next.SetBounds(host.ClientSize.Width - width, 0, width, host.ClientSize.Height);
                SidePanelLook.SetVeilPanelWidth(next._veil, width);
            }
            next.ShowBackButton();
            host.Controls.Add(next);
            if (next.IsDocked) next.SendToBack(); else next.BringToFront();
            UiTheme.Apply(next);
            next.LayoutHeader();
            host.Controls.Remove(this);
            Closed?.Invoke(this, EventArgs.Empty);
            Dispose();
            next.FocusFirstField();
            await next.LoadAsync();
        }

        /// <summary>The designer's Back button, first in the header's actions: shown when a panel opened this one in its place.</summary>
        private void ShowBackButton()
        {
            btnBack.Text = "‹ " + BackText;
            btnBack.Visible = BackTo != null;
        }

        private void btnBack_Click(object sender, EventArgs e)
        {
            var back = BackTo?.Invoke();
            if (back != null) SwitchTo(back);
        }

        /// <summary>The area the panel covers (the shell's content), for opening the next panel from this one.</summary>
        protected Control Host => _host;

        /// <summary>Closes the panel and removes the veil.</summary>
        public void ClosePanel()
        {
            var host = _host;
            if (host == null) return;
            _host = null;
            host.Controls.Remove(this);
            if (_veil != null) { host.Controls.Remove(_veil); _veil.Dispose(); _veil = null; }
            Closed?.Invoke(this, EventArgs.Empty);
            host.Focus();
            Dispose();
        }

        // ---------------- for the derived panel ----------------
        /// <summary>Load the panel's record and lists.</summary>
        protected virtual Task OnLoadDataAsync() => Task.CompletedTask;

        /// <summary>Validate and call the API. Return true when it saved.</summary>
        protected virtual Task<bool> SaveAsync() => Task.FromResult(true);

        /// <summary>Record another: empty the fields for the next record (keep what repeats, like the customer).</summary>
        protected virtual void ResetForAnother() { }

        /// <summary>Sets the header: title, status pill (null hides it), subtitle and, for a person, the initials avatar.</summary>
        protected void SetHeader(string title, string status = null, string subtitle = null, string statusKind = null, string avatarName = null)
        {
            lblTitle.Text = title ?? "";
            UiTheme.SetStatus(lblStatus, status, statusKind);
            lblSubtitle.Text = subtitle ?? "";
            lblSubtitle.Visible = !string.IsNullOrEmpty(subtitle);
            lblAvatar.Text = avatarName ?? "";
            lblAvatar.Visible = !string.IsNullOrEmpty(avatarName);
            LayoutHeader();
        }

        /// <summary>A second pill after the first (the customer's segment next to Contact/Customer); null hides it.</summary>
        protected void SetSecondStatus(string status, string statusKind = null)
        {
            UiTheme.SetStatus(lblStatus2, status, statusKind);
            LayoutHeader();
        }

        /// <summary>A panel that only shows a record: no Save; the footer offers Close.</summary>
        protected void SetViewOnly()
        {
            btnSave.Visible = false;
            btnCancel.Text = "Close";
            lblKeys.Text = "[Esc] closes";
            PlaceCancel();
        }

        /// <summary>
        /// A view-only panel with no Close footer: the header's × (and Esc) close it. The footer comes back only to show a
        /// message (an error, "Saved") or when the panel has Save again.
        /// </summary>
        protected bool HideCloseFooter
        {
            get => _hideCloseFooter;
            set { _hideCloseFooter = value; SyncFooter(); }
        }

        private bool _hideCloseFooter;

        /// <summary>An error: under the field when one is given (plan section 7 wording), otherwise in the footer.</summary>
        protected bool Fail(string message, Control field = null)
        {
            if (field != null)
            {
                UiTheme.SetFieldError(field, message);
                field.Focus();
            }
            else UiTheme.ShowMessage(lblMessage, message, isError: true);
            return false;
        }

        /// <summary>
        /// Shows a refused save: an InputException (a client rule) or an ApiException (the server) goes under the field
        /// its Field names (txtName for "name", cboCategory for "categoryId"; map names any other), else in the footer.
        /// Returns false, like Fail.
        /// </summary>
        protected bool ShowError(Exception ex, params (string Field, Control Control)[] map)
        {
            if (ex is ApiException api && api.Errors.Count > 0)
            {
                // RFC 7807 errors: every key the panel has a control for gets its message under that control (FLD-03);
                // keys with no control go to the footer, one line each. The first control with an error takes the focus.
                Control first = null;
                var rest = new List<string>();
                foreach (var e in api.Errors)
                {
                    var at = ControlFor(e.Key, map);
                    if (at == null) { rest.Add(e.Value); continue; }
                    UiTheme.SetFieldError(at, e.Value);
                    if (first == null) first = at;
                }
                UiTheme.ShowMessage(lblMessage, string.Join(Environment.NewLine, rest), isError: true);
                first?.Focus();
                return false;
            }
            var field = (ex as InputException)?.Field ?? (ex as ApiException)?.Field;
            return Fail(ex.Message, string.IsNullOrEmpty(field) ? null : ControlFor(field, map));
        }

        /// <summary>The control a request field belongs to: the map first, then a custom field ("fieldValues.12" is fld12), then by name.</summary>
        private Control ControlFor(string field, (string Field, Control Control)[] map)
        {
            var mapped = map.FirstOrDefault(m => string.Equals(m.Field, field, StringComparison.OrdinalIgnoreCase)).Control;
            if (mapped != null) return mapped;
            if (field.StartsWith("fieldValues.", StringComparison.OrdinalIgnoreCase))
                return Controls.Find("fld" + field.Substring("fieldValues.".Length), true).FirstOrDefault();
            return FieldControl(this, field);
        }

        /// <summary>The control for a request field: its name without the type prefix (txt, cbo, nud…) is the field ("categoryId" also matches cboCategory).</summary>
        private static Control FieldControl(Control root, string field)
        {
            var key = field.EndsWith("Id") ? field.Substring(0, field.Length - 2) : field;
            foreach (Control c in root.Controls)
            {
                var bare = System.Text.RegularExpressions.Regex.Replace(c.Name ?? "", "^[a-z]+", "");
                if (bare.Length > 0 && (bare.Equals(field, StringComparison.OrdinalIgnoreCase) || bare.Equals(key, StringComparison.OrdinalIgnoreCase))) return c;
                var inner = FieldControl(c, field);
                if (inner != null) return inner;
            }
            return null;
        }

        // ---------------- keys: Enter saves, Esc closes ----------------
        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            var focused = FocusedControl();
            if (focused is ComboBox open && open.DroppedDown) return base.ProcessCmdKey(ref msg, keyData);   // the list handles its keys
            if (keyData == Keys.Escape)
            {
                ClosePanel();
                return true;
            }
            if (keyData == Keys.Enter && btnSave.Visible && btnSave.Enabled
                && !(focused is ButtonBase) && !(focused is TextBox box && box.Multiline))
            {
                btnSave.PerformClick();
                return true;
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        private Control FocusedControl()
        {
            Control c = this;
            while (c is ContainerControl cc && cc.ActiveControl != null) c = cc.ActiveControl;
            return c;
        }

        // ---------------- layout ----------------
        /// <summary>The pill sits after the title; the header is as tall as what it shows.</summary>
        /// <summary>A panel can show or hide an action after it opened (Log action); the header lays out again.</summary>
        protected void RelayoutHeader() => LayoutHeader();

        private void LayoutHeader()
        {
            var gap = UiTheme.Px(this, Tokens.S2);
            // with an avatar, the title and subtitle sit to its right; the subtitle wraps before the close button
            var left = lblAvatar.Visible ? lblAvatar.Right + UiTheme.Px(this, 10) : UiTheme.Px(this, Tokens.PanelPadX);
            lblTitle.Left = lblSubtitle.Left = left;
            lblSubtitle.AutoSize = true;
            lblSubtitle.MaximumSize = new System.Drawing.Size(Math.Max(10, btnClose.Left - left - gap), 0);
            if (lblAvatar.Visible) lblAvatar.Top = lblTitle.Top - UiTheme.Px(this, 2);
            // a long title ends in "…" so the pill after it never runs under the close button
            var room = btnClose.Left - gap - left - (lblStatus.Visible ? lblStatus.Width + gap : 0)
                - (lblStatus2.Visible ? lblStatus2.Width + gap : 0);
            lblTitle.AutoSize = true;
            if (lblTitle.Width > room)
            {
                lblTitle.AutoSize = false;
                lblTitle.AutoEllipsis = true;
                lblTitle.Width = Math.Max(UiTheme.Px(this, 60), room);
            }
            lblStatus.Left = lblTitle.Right + gap;
            lblStatus.Top = lblTitle.Top + (lblTitle.Height - lblStatus.Height) / 2;
            lblStatus2.Left = (lblStatus.Visible ? lblStatus.Right : lblTitle.Right) + gap;
            lblStatus2.Top = lblTitle.Top + (lblTitle.Height - lblStatus2.Height) / 2;
            var hasActions = flpActions.Controls.Cast<Control>().Any(c => c.Visible);
            flpActions.Visible = hasActions;
            flpActions.Top = Math.Max(lblSubtitle.Visible ? lblSubtitle.Bottom : lblTitle.Bottom, lblAvatar.Visible ? lblAvatar.Bottom : 0) + UiTheme.Px(this, 10);
            // the actions wrap to a second row rather than run past the panel's edge (a docked pane is narrow)
            flpActions.WrapContents = false;
            var oneRow = flpActions.GetPreferredSize(System.Drawing.Size.Empty);
            var wrap = hasActions && oneRow.Width > flpActions.Width;
            flpActions.WrapContents = wrap;
            flpActions.Height = wrap ? flpActions.GetPreferredSize(new System.Drawing.Size(flpActions.Width, 0)).Height : oneRow.Height;
            var bottom = hasActions ? flpActions.Bottom : lblSubtitle.Visible ? lblSubtitle.Bottom : lblTitle.Bottom;
            pnlHeader.Height = bottom + UiTheme.Px(this, Tokens.S3);
        }

        private void FocusFirstField()
        {
            var first = pnlBody.Controls.Cast<Control>()
                .Where(c => c.Visible && c.Enabled && c.TabStop && (c is TextBoxBase || c is ComboBox || c is NumericUpDown || c is DateTimePicker))
                .OrderBy(c => c.Top).ThenBy(c => c.Left).FirstOrDefault();
            (first ?? (Control)btnSave).Focus();
        }

        // ---------------- save ----------------
        private async void btnSave_Click(object sender, EventArgs e)
        {
            UiTheme.ShowMessage(lblMessage, "", isError: false);
            UiTheme.ClearFieldErrors(pnlBody);
            btnSave.Enabled = false;
            UseWaitCursor = true;
            try
            {
                if (await SaveAsync()) ShowSaved();
            }
            catch (ApiException ex) { ShowError(ex); }   // each field the API names gets its message under the field
            finally
            {
                UseWaitCursor = false;
                if (!IsDisposed) btnSave.Enabled = true;
            }
        }

        /// <summary>"Saved", Record another where allowed, and Cancel becomes Close.</summary>
        private void ShowSaved()
        {
            IsSaved = true;
            UiTheme.ShowMessage(lblMessage, SavedMessage, isError: false);
            btnSave.Visible = false;
            btnAnother.Visible = AllowRecordAnother;
            btnCancel.Text = "Close";
            PlaceCancel();
            Saved?.Invoke(this, EventArgs.Empty);
            (AllowRecordAnother ? btnAnother : btnCancel).Focus();
        }

        /// <summary>After a save that leaves more to do on the same record (the next status): Save shows again.</summary>
        protected void ResumeEditing(string message = null)
        {
            IsSaved = false;
            btnAnother.Visible = false;
            btnSave.Visible = true;
            btnCancel.Text = "Close";
            PlaceCancel();
            UiTheme.ShowMessage(lblMessage, message ?? "", isError: false);
        }

        private void btnAnother_Click(object sender, EventArgs e)
        {
            IsSaved = false;
            ResetForAnother();
            UiTheme.ShowMessage(lblMessage, "", isError: false);
            btnAnother.Visible = false;
            btnSave.Visible = true;
            btnCancel.Text = "Cancel";
            PlaceCancel();
            FocusFirstField();
        }

        /// <summary>A long action ("Mark converted", "Send again") widens Save to the left instead of cutting its text.</summary>
        private void FitSave()
        {
            if (!IsRuntime) return;
            var right = btnSave.Right;
            var width = Math.Max(UiTheme.Px(this, 96), TextRenderer.MeasureText(btnSave.Text, btnSave.Font).Width + UiTheme.Px(this, 32));
            if (width == btnSave.Width) return;
            btnSave.Width = width;
            btnSave.Left = right - width;
            PlaceCancel();
        }

        /// <summary>Cancel (or Close) sits just left of the footer's right button: Save, or Record another after a save.</summary>
        private void PlaceCancel()
        {
            var right = btnAnother.Visible ? btnAnother : btnSave;
            btnCancel.Left = right.Left - UiTheme.Px(this, Tokens.S2) - btnCancel.Width;
            SyncFooter();
        }

        /// <summary>A message ("Saved", or an error) takes the key hint's place on the left and stops short of the buttons.</summary>
        private void SyncFooter()
        {
            var showing = lblMessage.Visible && !string.IsNullOrEmpty(lblMessage.Text);
            if (_hideCloseFooter) pnlFooter.Visible = showing || btnSave.Visible || btnAnother.Visible;
            lblKeys.Visible = !showing && !IsDocked;   // docked (U4) the pane is narrower: the buttons keep their room
            if (!showing) return;
            lblMessage.AutoSize = false;
            lblMessage.Left = lblKeys.Left;
            lblMessage.Width = Math.Max(0, btnCancel.Left - UiTheme.Px(this, Tokens.S2) - lblKeys.Left);
            lblMessage.Height = btnCancel.Height;
            lblMessage.Top = btnCancel.Top;
            lblMessage.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            lblMessage.AutoEllipsis = true;
        }

        private void btnCancel_Click(object sender, EventArgs e) => ClosePanel();

        private void btnClose_Click(object sender, EventArgs e) => ClosePanel();
    }
}
