"""Phase 3 designer files: sign-in, the light sidebar shell, Follow-ups (empty), Change password."""
import os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from gen_designer import *

TR = anchor("Top", "Right")
BLR = anchor("Bottom", "Left", "Right")
BL = anchor("Bottom", "Left")
FORM_SELF = [("AutoScaleDimensions", "new System.Drawing.SizeF(96F, 96F)"), ("AutoScaleMode", SWF + "AutoScaleMode.Dpi")]

# ---------------- LoginForm (UI Guide "Sign in", plan 5.1) ----------------
login = [
    C("tlpSplit", "TableLayoutPanel", "this", ("ColumnCount", "2"), ("Dock", DOCK["Fill"]), ("Location", P(0, 0)),
      ("RowCount", "1"), ("Size", S(860, 520)),
      extra=["ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 50F));",
             "ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 50F));",
             "RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100F));"]),
    panel("pnlBrand", "tlpSplit", 0, 0, 430, 520, tag="brand", dock="Fill", cell=(0, 0), margin="new System.Windows.Forms.Padding(0)"),
    panel("picMark", "pnlBrand", 40, 40, 40, 40, tag="mark"),
    label("lblWordmark", "pnlBrand", "aperture", 90, 38, tag="wordmark"),
    label("lblLockupCaption", "pnlBrand", "CRM for camera stores", 92, 68, w=230, h=14, tag="lockup-caption", auto=False),
    label("lblHeadline", "pnlBrand", "Every customer, in focus.", 40, 392, w=340, h=88, tag="title", auto=False, anchor_=BL),
    panel("pnlForm", "tlpSplit", 430, 0, 430, 520, tag="signin", dock="Fill", cell=(1, 0), margin="new System.Windows.Forms.Padding(0)"),
    C("pnlFields", "Panel", "pnlForm", ("Anchor", SWF + "AnchorStyles.None"), ("Location", P(35, 72)), ("Size", S(360, 376))),
    label("lblSignIn", "pnlFields", "Sign in", 0, 0, w=200, h=34, tag="title", auto=False),
    label("lblHint", "pnlFields", "Use the username and password your administrator gave you.", 0, 40, w=360, h=36, tag="subtitle", auto=False),
    label("lblUsername", "pnlFields", "Username", 0, 90, tag="field"),
    textbox("txtUsername", "pnlFields", 12, 119, 336, maxlen=256),
    label("lblPassword", "pnlFields", "Password", 0, 168, tag="field"),
    textbox("txtPassword", "pnlFields", 12, 197, 300, maxlen=128),
    button("btnReveal", "pnlFields", "", 320, 196, 32, "reveal", h=28),
    label("lblError", "pnlFields", "", 0, 238, w=360, h=40, tag="message", auto=False),
    button("btnSignIn", "pnlFields", "Sign in", 0, 282, 360, "primary", h=44, events=[("Click", "btnSignIn_Click")]),
    label("lblForgot", "pnlFields", "Forgot your password? Ask your store administrator.", 0, 340, w=360, h=20, tag="hint", auto=False),
]
for c in login:
    if c["name"] == "txtPassword": c["props"].append(("UseSystemPasswordChar", "true"))
    if c["name"] == "btnReveal": c["props"].append(("TabStop", "false"))
generate("Aperture_CRM.Forms", "LoginForm", "Form", r"Forms\LoginForm.Designer.cs", login,
         FORM_SELF + [("AcceptButton", "this.btnSignIn"), ("ClientSize", S(860, 520)),
                      ("FormBorderStyle", SWF + "FormBorderStyle.FixedSingle"), ("MaximizeBox", "false"),
                      ("Name", Q("LoginForm")), ("StartPosition", SWF + "FormStartPosition.CenterScreen"), ("Text", Q("Aperture CRM"))])

# ---------------- MainShellForm (UI Guide "Shell") ----------------
shell = [
    panel("pnlContent", "this", 232, 0, 1048, 760, dock="Fill"),
    panel("pnlTopBar", "pnlContent", 0, 0, 1048, 44, tag="topbar", dock="Top"),
    label("lblCrumb", "pnlTopBar", "Home", 20, 13, w=480, h=18, tag="crumb", auto=False),
    label("lblUpdated", "pnlTopBar", "✓ Updated just now", 846, 14, w=150, h=16, tag="updated", auto=False, anchor_=TR),
    # Revisions R1: "Offline · 3 waiting to sync" (an amber pill) and the red "2 sync issues" link; MainShellForm places them
    label("lblSyncPill", "pnlTopBar", "", 690, 11, w=150, h=22, tag="status-pill", auto=False, anchor_=TR),
    label("lnkSyncIssues", "pnlTopBar", "", 560, 14, w=120, h=16, tag="sync-issues", auto=False, anchor_=TR),
    button("btnBell", "pnlTopBar", "", 1004, 8, 28, "bell", h=28, anchor_=TR, events=[("Click", "btnBell_Click")]),
    panel("pnlSidebar", "this", 0, 0, 232, 760, tag="sidebar", dock="Left"),
    panel("picMark", "pnlSidebar", 14, 16, 28, 28, tag="mark"),
    label("lblWordmark", "pnlSidebar", "aperture", 50, 12, tag="wordmark"),
    label("lblStore", "pnlSidebar", "Store", 51, 31, w=136, h=16, tag="subtitle", auto=False),
    button("btnCollapse", "pnlSidebar", "", 194, 18, 26, "collapse", h=26, events=[("Click", "btnCollapse_Click")]),
    textbox("txtNavSearch", "pnlSidebar", 42, 66, 116, placeholder="Search", tag="nav-search", events=[("KeyDown", "txtNavSearch_KeyDown")]),
    C("tlpTiles", "TableLayoutPanel", "pnlSidebar", ("ColumnCount", "2"), ("Location", P(12, 104)), ("RowCount", "3"),
      ("Size", S(208, 186)), ("Tag", Q("nav-tiles")),
      extra=["ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 50F));",
             "ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 50F));"]),
    label("lblShortcuts", "pnlSidebar", "Shortcuts", 18, 302, tag="nav-heading"),
    C("flpShortcuts", "FlowLayoutPanel", "pnlSidebar", ("FlowDirection", SWF + "FlowDirection.TopDown"), ("Location", P(12, 322)),
      ("Size", S(208, 90)), ("Tag", Q("nav-list")), ("WrapContents", "false")),
    button("btnOverdue", "flpShortcuts", "Overdue complaints", 0, 0, 208, "nav-shortcut", h=28, events=[("Click", "btnShortcut_Click")]),
    button("btnReadyToCall", "flpShortcuts", "Ready to call", 0, 28, 208, "nav-shortcut", h=28, events=[("Click", "btnShortcut_Click")]),
    button("btnFollowUpInquiries", "flpShortcuts", "Inquiries to follow up", 0, 56, 208, "nav-shortcut", h=28, events=[("Click", "btnShortcut_Click")]),
    label("lblInsights", "pnlSidebar", "Insights", 18, 422, tag="nav-heading"),
    C("flpInsights", "FlowLayoutPanel", "pnlSidebar", ("FlowDirection", SWF + "FlowDirection.TopDown"), ("Location", P(12, 442)),
      ("Size", S(208, 40)), ("Tag", Q("nav-list")), ("WrapContents", "false")),
    panel("pnlPlan", "pnlSidebar", 12, 624, 208, 62, tag="plan-card", anchor_=BLR),
    label("lblPlanName", "pnlPlan", "Basic plan", 11, 9, tag="field"),
    label("lblPlanInfo", "pnlPlan", "Renews", 11, 27, w=186, h=16, tag="subtitle", auto=False),
    panel("pnlPlanBar", "pnlPlan", 11, 48, 186, 5, tag="plan-bar", anchor_=anchor("Top", "Left", "Right")),
    panel("pnlUser", "pnlSidebar", 12, 698, 208, 50, tag="user-card", anchor_=BLR),
    label("lblAvatar", "pnlUser", "", 10, 11, w=28, h=28, tag="avatar", auto=False),
    label("lblUserName", "pnlUser", "Name", 46, 8, w=124, h=17, tag="field", auto=False),
    label("lblUserRole", "pnlUser", "Role", 46, 26, w=124, h=15, tag="subtitle", auto=False),
    button("btnUserMenu", "pnlUser", "", 176, 13, 24, "user-menu", h=24, anchor_=TR, events=[("Click", "btnUserMenu_Click")]),
]
for c in shell:
    if c["name"] in ("lblUserName", "lblUserRole", "lblStore", "lblPlanInfo"): c["props"].append(("AutoEllipsis", "true"))
    if c["parent"] == "flpShortcuts": c["props"] = [p for p in c["props"] if p[0] != "Location"] + [("Margin", "new System.Windows.Forms.Padding(0)")]
generate("Aperture_CRM.Forms", "MainShellForm", "Form", r"Forms\MainShellForm.Designer.cs", shell,
         FORM_SELF + [("ClientSize", S(1280, 760)), ("MinimumSize", S(1100, 700)), ("Name", Q("MainShellForm")),
                      ("StartPosition", SWF + "FormStartPosition.CenterScreen"), ("Text", Q("Aperture CRM")),
                      ("WindowState", SWF + "FormWindowState.Maximized")])

# ---------------- FollowUpsView: generated by p6_designer.py since Phase 6 (this empty Phase 3 version is retired) ----------------

# ---------------- ChangePasswordDialog ----------------
pw = [
    label("lblCurrent", "pnlFields", "Current password", 24, 12, tag="field"),
    textbox("txtCurrent", "pnlFields", 36, 40, 448, maxlen=128),
    label("errCurrent", "pnlFields", "", 24, 70, tag="field-error"),
    label("lblNew", "pnlFields", "New password", 24, 98, tag="field"),
    textbox("txtNew", "pnlFields", 36, 126, 448, maxlen=128),
    label("errNew", "pnlFields", "", 24, 156, tag="field-error"),
    label("lblNewHelp", "pnlFields", "At least 8 characters, with a capital letter, a small letter, a number and a symbol.", 24, 174, w=472, h=17, tag="hint", auto=False),
    label("lblConfirm", "pnlFields", "Type the new password again", 24, 204, tag="field"),
    textbox("txtConfirm", "pnlFields", 36, 232, 448, maxlen=128),
    label("errConfirm", "pnlFields", "", 24, 262, tag="field-error"),
]
for c in pw:
    if c["type"] == "TextBox": c["props"].append(("UseSystemPasswordChar", "true"))
generate("Aperture_CRM.Forms.Dialogs", "ChangePasswordDialog", "DialogBase", r"Forms\Dialogs\ChangePasswordDialog.Designer.cs", pw,
         FORM_SELF + [("ClientSize", S(520, 430)), ("btnSave.Text", Q("Change password")), ("lblTitle.Text", Q("Change password")),
                      ("lblSubtitle.Text", Q("You'll use the new password the next time you sign in.")), ("Name", Q("ChangePasswordDialog"))])

# the two-line headline: put a real \r\n escape in the C# string
import re
_p = os.path.join(ROOT, r"Forms\LoginForm.Designer.cs")
_s = open(_p, encoding="utf-8").read()
_s = re.sub(r'this\.lblHeadline\.Text = "[^"]*";', lambda m: 'this.lblHeadline.Text = "Every customer,' + chr(92) + 'r' + chr(92) + 'n' + 'in focus.";', _s)
open(_p, "w", encoding="utf-8").write(_s)
