"""Phase 8 designer files: Users + user panel, Store settings (tabs, list editor, item dialog, custom field panel), Reports."""
import os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from gen_designer import *

TR = anchor("Top", "Right")
TLR = anchor("Top", "Left", "Right")
SELF = [("AutoScaleDimensions", "new System.Drawing.SizeF(96F, 96F)"), ("AutoScaleMode", SWF + "AutoScaleMode.Dpi")]


def ev(c, *events):
    c["events"] = list(events)
    return c


def nud(name, parent, x, y, w, maximum=1000, minimum=0, decimals=0):
    props = [("Location", P(x, y)), ("Maximum", f"new decimal(new int[] {{ {maximum}, 0, 0, 0 }})"),
             ("Minimum", f"new decimal(new int[] {{ {minimum}, 0, 0, 0 }})"), ("Size", S(w, 25))]
    if decimals:
        props = [("DecimalPlaces", str(decimals)), ("Increment", "new decimal(new int[] { 1, 0, 0, 65536 })")] + props
    return C(name, "NumericUpDown", parent, *props)


def place(ctrls, table):
    for c in ctrls:
        if c["name"] in table:
            x, y, w = table[c["name"]]
            c["props"] = [p if p[0] != "Location" else ("Location", P(x, y)) for p in c["props"]]
            if w: c["props"] = [p if p[0] != "Size" else ("Size", S(w, 25 if c["type"] != "Label" else 17)) for p in c["props"]]


def middle_left(ctrls, *names):
    for c in ctrls:
        if c["name"] in names: c["props"].append(("TextAlign", "System.Drawing.ContentAlignment.MiddleLeft"))


# ---------------- UsersView (plan 5.11) ----------------
uv = [action("btnAdd", "Add user", "primary", w=112, events=[("Click", "btnAdd_Click")])] + list_body(
    "pnlTools", "Search name or username", ("cboRole", "Role", [("SelectionChangeCommitted", "cboRole_SelectionChangeCommitted")]),
    "Click a user to see them or disable them", "No users match.", grid_events=[("CellClick", "dgvMain_CellClick"), ("KeyDown", "dgvMain_KeyDown")])
place(uv, {"txtSearch": (8, 8, 260), "lblFilter": (288, 12, None), "cboRole": (330, 8, 150), "lblCount": (500, 12, 150)})
generate("Aperture_CRM.Forms.Views", "UsersView", "ViewBase", r"Forms\Views\UsersView.Designer.cs", uv,
         VIEW_SELF + [("lblTitle.Text", Q("Users")), ("lblSubtitle.Text", Q("Who can sign in to this store")),
                      ("Name", Q("UsersView")), ("Size", S(1040, 600))], kind="UserControl")

# ---------------- UserPanel: Add user (name, username, role, temporary password) or one user ----------------
up = [
    ev(button("btnDisable", "flpActions", "Disable user", 0, 0, 120, "danger", h=32), ("Click", "btnDisable_Click")),
    ev(button("btnEnable", "flpActions", "Enable user", 0, 0, 120, "secondary", h=32), ("Click", "btnEnable_Click")),
    # add
    panel("pnlAdd", "pnlBody", 18, 16, 404, 330, anchor_=TLR),
    label("lblName", "pnlAdd", "Full name", 0, 0, tag="field"),
    ev(textbox("txtName", "pnlAdd", 4, 26, 396, maxlen=100, anchor_=TLR), ("TextChanged", "txtName_TextChanged")),
    label("errName", "pnlAdd", "", 0, 54, tag="field-error"),
    label("lblUsername", "pnlAdd", "Username", 0, 76, tag="field"),
    ev(textbox("txtUsername", "pnlAdd", 4, 102, 396, maxlen=40, anchor_=TLR), ("TextChanged", "txtUsername_TextChanged")),
    label("lblUsernameHelp", "pnlAdd", "Suggested from the name. Unique across all Aperture stores.", 0, 132, w=404, h=17, tag="hint", auto=False),
    label("errUsername", "pnlAdd", "", 0, 150, tag="field-error"),
    label("lblRole", "pnlAdd", "Role", 0, 172, tag="field"),
    flp("flpRole", "pnlAdd", 0, 196, 404, 36, "chips", anchor_=TLR),
    label("lblRoleHelp", "pnlAdd", "Staff record sales and interactions. Managers also resolve high complaints and see reports.", 0, 236, w=404, h=34, tag="hint", auto=False),
    # the temporary password, shown once after saving
    panel("pnlPassword", "pnlBody", 18, 290, 404, 112, tag="callout-info", anchor_=TLR, visible=False),
    label("lblPasswordCaption", "pnlPassword", "Temporary password", 12, 10, tag="field"),
    label("lblPassword", "pnlPassword", "", 12, 34, w=260, h=30, tag="total-value", auto=False),
    ev(button("btnCopy", "pnlPassword", "Copy", 300, 32, 90, "secondary", h=32, anchor_=TR), ("Click", "btnCopy_Click")),
    label("lblPasswordHelp", "pnlPassword", "", 12, 72, w=380, h=34, tag="hint", auto=False),
    # one user
    panel("pnlInfo", "pnlBody", 18, 16, 404, 120, tag="kv", anchor_=TLR, visible=False),
    label("lblInfoNote", "pnlBody", "", 18, 150, w=404, h=34, tag="hint", auto=False),
]
middle_left(up, "lblPassword")
generate("Aperture_CRM.Forms.Panels", "UserPanel", "SidePanelBase", r"Forms\Panels\UserPanel.Designer.cs", up,
         SELF + [("Name", Q("UserPanel"))], kind="UserControl")

# ---------------- ListEditor: a small list inside a Store settings tab ----------------
le = [
    panel("pnlGrid", "this", 0, 52, 860, 420, tag="card", dock="Fill"),
    grid("dgvMain", "pnlGrid", "Nothing here yet.", events=[("SelectionChanged", "dgvMain_SelectionChanged"), ("CellDoubleClick", "dgvMain_CellDoubleClick")]),
    flp("flpPager", "pnlGrid", 12, 366, 836, 44, "pager", dock="Bottom"),
    label("lblHint", "flpPager", "Double-click a row to rename it", 0, 0, tag="hint"),
    flp("flpFilters", "this", 0, 46, 860, 6, "filter-chips", dock="Top"),
    panel("pnlTools", "this", 0, 0, 860, 46, dock="Top"),
    textbox("txtSearch", "pnlTools", 8, 8, 260, placeholder="Search", tag="search"),
    label("lblCount", "pnlTools", "", 288, 12, w=150, auto=False, tag="subtitle"),
    ev(button("btnAdd", "pnlTools", "Add", 724, 4, 136, "primary", h=34, anchor_=TR), ("Click", "btnAdd_Click")),
    ev(button("btnToggle", "pnlTools", "Deactivate", 600, 4, 116, "secondary", h=34, anchor_=TR), ("Click", "btnToggle_Click")),
    ev(button("btnEdit", "pnlTools", "Rename", 500, 4, 92, "secondary", h=34, anchor_=TR), ("Click", "btnEdit_Click")),
]
generate("Aperture_CRM.Forms.Views", "ListEditor", "ViewBase", r"Forms\Views\ListEditor.Designer.cs", le,
         VIEW_SELF + [("pnlTop.Visible", "false"), ("Name", Q("ListEditor")), ("Size", S(860, 472))], kind="UserControl")

# ---------------- ListItemDialog: Add or rename a category (with Kind) or a complaint type ----------------
ld = [
    label("lblName", "pnlFields", "Name", 24, 8, tag="field"),
    textbox("txtName", "pnlFields", 28, 34, 464, maxlen=60),
    label("errName", "pnlFields", "", 24, 62, tag="field-error"),
    label("lblKind", "pnlFields", "Kind", 24, 84, tag="field"),
    flp("flpKind", "pnlFields", 24, 108, 472, 36, "chips"),
    label("lblKindHelp", "pnlFields", "A service has no stock: it shows in the sale and inquiry pickers, not in Stock.", 24, 148, w=472, h=17, tag="hint", auto=False),
]
generate("Aperture_CRM.Forms.Dialogs", "ListItemDialog", "DialogBase", r"Forms\Dialogs\ListItemDialog.Designer.cs", ld,
         SELF + [("ClientSize", S(520, 330)), ("btnSave.Text", Q("Save")), ("lblTitle.Text", Q("Add category")),
                 ("lblSubtitle.Text", Q("Deactivated values stay on old records.")), ("Name", Q("ListItemDialog")), ("Text", Q("Store settings"))])

# ---------------- CustomFieldPanel (plan 5.12): Label, Type, Choices, Required ----------------
cf = [
    label("lblLabel", "pnlBody", "Label", 18, 16, tag="field"),
    textbox("txtLabel", "pnlBody", 22, 42, 396, maxlen=60, anchor_=TLR),
    label("lblLabelHelp", "pnlBody", "How it reads on Add contact, like Camera system.", 18, 72, w=404, h=17, tag="hint", auto=False),
    label("errLabel", "pnlBody", "", 18, 90, tag="field-error"),
    label("lblType", "pnlBody", "Type", 18, 112, tag="field"),
    ev(flp("flpType", "pnlBody", 18, 136, 404, 36, "chips", anchor_=TLR)),
    panel("pnlChoices", "pnlBody", 18, 180, 404, 150, anchor_=TLR, visible=False),
    label("lblChoices", "pnlChoices", "Choices", 0, 0, tag="field"),
    textbox("txtChoices", "pnlChoices", 4, 26, 396, multiline=True, h=84, maxlen=400, anchor_=TLR),
    label("lblChoicesHelp", "pnlChoices", "One per line. Five or fewer show as chips on Add contact.", 0, 116, w=404, h=17, tag="hint", auto=False),
    label("errChoices", "pnlChoices", "", 0, 134, tag="field-error"),
    C("chkRequired", "CheckBox", "pnlBody", ("Location", P(18, 344)), ("Size", S(200, 28)), ("Tag", Q("switch")), ("Text", Q("Required"))),
    label("lblRequiredHelp", "pnlBody", "Add contact won't save until it is filled in.", 18, 376, w=404, h=17, tag="hint", auto=False),
    label("lblUsage", "pnlBody", "", 18, 408, w=404, h=17, tag="hint", auto=False),
]
generate("Aperture_CRM.Forms.Panels", "CustomFieldPanel", "SidePanelBase", r"Forms\Panels\CustomFieldPanel.Designer.cs", cf,
         SELF + [("Name", Q("CustomFieldPanel"))], kind="UserControl")

# ---------------- StoreSettingsView (plan 5.12): four tabs ----------------
def tab(name, text):
    return C(name, "TabPage", "tabSettings", ("Location", P(4, 26)), ("Padding", "new System.Windows.Forms.Padding(0, 12, 0, 0)"),
             ("Size", S(852, 474)), ("Text", Q(text)))

def editor(name, parent, mode):
    return C(name, "Aperture_CRM.Forms.Views.ListEditor", parent, ("Dock", DOCK["Fill"]), ("Location", P(0, 12)),
             ("Mode", "Aperture_CRM.Forms.Views.ListEditorMode." + mode), ("Size", S(852, 462)))

ss = [
    C("tabSettings", "TabControl", "this", ("Dock", DOCK["Fill"]), ("Location", P(20, 76)), ("Size", S(860, 504)),
      events=[("SelectedIndexChanged", "tabSettings_SelectedIndexChanged")]),
    tab("tabCategories", "Categories"), editor("editCategories", "tabCategories", "Categories"),
    tab("tabComplaintTypes", "Complaint types"), editor("editComplaintTypes", "tabComplaintTypes", "ComplaintTypes"),
    tab("tabFields", "Custom fields"), editor("editFields", "tabFields", "CustomFields"),
    tab("tabRetentionTypes", "Retention actions"), editor("editRetentionTypes", "tabRetentionTypes", "RetentionActionTypes"),   # Lab 2
    tab("tabThresholds", "Thresholds"),
    panel("pnlThresholds", "tabThresholds", 0, 12, 560, 430, tag="card"),
    label("lblSecFollowUps", "pnlThresholds", "Follow-ups", 24, 20, tag="section-label"),
    label("lblFollowUp", "pnlThresholds", "Inquiry follow-up after (days)", 24, 46, tag="field"),
    nud("nudFollowUp", "pnlThresholds", 24, 70, 120, maximum=60, minimum=1),
    label("lblFollowUpHelp", "pnlThresholds", "Open inquiries older than this move to Follow-ups.", 24, 100, w=240, h=34, tag="hint", auto=False),
    label("lblComplaint", "pnlThresholds", "Complaint time limit (days)", 24, 140, tag="field"),
    nud("nudComplaint", "pnlThresholds", 24, 164, 120, maximum=90, minimum=1),
    label("lblComplaintHelp", "pnlThresholds", "Complaints open longer than this show as Overdue.", 24, 194, w=240, h=34, tag="hint", auto=False),
    label("lblSecStock", "pnlThresholds", "Stock", 24, 236, tag="section-label"),
    label("lblLowStock", "pnlThresholds", "Low stock at or below", 24, 262, tag="field"),
    nud("nudLowStock", "pnlThresholds", 24, 286, 120, maximum=1000, minimum=0),
    label("lblLowStockHelp", "pnlThresholds", "Items with this many or fewer on hand show Low stock.", 24, 316, w=240, h=34, tag="hint", auto=False),
    ev(button("btnSaveThresholds", "pnlThresholds", "Save thresholds", 24, 472, 150, "primary"), ("Click", "btnSaveThresholds_Click")),
    label("lblThresholdsMessage", "pnlThresholds", "", 24, 512, w=280, h=34, tag="message", auto=False),
    # Lab 2 Phase 11: the At-risk rules (every limit the risk view uses)
    label("lblSecAtRisk", "pnlThresholds", "At-risk rules", 290, 20, tag="section-label"),
    label("lblRecency", "pnlThresholds", 'Overdue after (× usual time)', 290, 46, tag="field"),
    nud("nudRecency", "pnlThresholds", 290, 70, 110, maximum=10, minimum=1, decimals=1),
    label("lblRecencyHelp", "pnlThresholds", "Overdue after 1.5 × the customer's usual time between purchases.", 290, 100, w=240, h=34, tag="hint", auto=False),
    label("lblLost", "pnlThresholds", 'Lost after (× usual time)', 556, 46, tag="field"),
    nud("nudLost", "pnlThresholds", 556, 70, 110, maximum=10, minimum=1, decimals=1),
    label("lblLostHelp", "pnlThresholds", 'Lost after 3.0 × their usual time between purchases.', 556, 100, w=240, h=34, tag="hint", auto=False),
    label("lblMinPurchases", "pnlThresholds", 'Own pattern from (receipts)', 290, 138, tag="field"),
    nud("nudMinPurchases", "pnlThresholds", 290, 162, 110, maximum=50, minimum=2, decimals=0),
    label("lblMinPurchasesHelp", "pnlThresholds", "With this many receipts, use the customer's own average gap.", 290, 192, w=240, h=34, tag="hint", auto=False),
    label("lblDefaultCycle", "pnlThresholds", 'Default usual time (days)', 556, 138, tag="field"),
    nud("nudDefaultCycle", "pnlThresholds", 556, 162, 110, maximum=3650, minimum=1, decimals=0),
    label("lblDefaultCycleHelp", "pnlThresholds", 'Used when there is no personal or category pattern.', 556, 192, w=240, h=34, tag="hint", auto=False),
    label("lblMinCycle", "pnlThresholds", 'Shortest usual time (days)', 290, 230, tag="field"),
    nud("nudMinCycle", "pnlThresholds", 290, 254, 110, maximum=3650, minimum=1, decimals=0),
    label("lblMinCycleHelp", "pnlThresholds", 'The usual time is never shorter than this.', 290, 284, w=240, h=34, tag="hint", auto=False),
    label("lblEngagement", "pnlThresholds", 'Recent contact window (days)', 556, 230, tag="field"),
    nud("nudEngagement", "pnlThresholds", 556, 254, 110, maximum=3650, minimum=1, decimals=0),
    label("lblEngagementHelp", "pnlThresholds", 'Any contact this recent keeps them off Overdue.', 556, 284, w=240, h=34, tag="hint", auto=False),
    label("lblRatingWindow", "pnlThresholds", 'Ratings averaged', 290, 322, tag="field"),
    nud("nudRatingWindow", "pnlThresholds", 290, 346, 110, maximum=50, minimum=1, decimals=0),
    label("lblRatingWindowHelp", "pnlThresholds", 'How many of the latest ratings are averaged.', 290, 376, w=240, h=34, tag="hint", auto=False),
    label("lblLowRating", "pnlThresholds", 'Low rating below', 556, 322, tag="field"),
    nud("nudLowRating", "pnlThresholds", 556, 346, 110, maximum=5, minimum=1, decimals=1),
    label("lblLowRatingHelp", "pnlThresholds", 'At risk when that average is below this.', 556, 376, w=240, h=34, tag="hint", auto=False),
    label("lblNewDays", "pnlThresholds", 'New customer for (days)', 290, 414, tag="field"),
    nud("nudNewDays", "pnlThresholds", 290, 438, 110, maximum=3650, minimum=1, decimals=0),
    label("lblNewDaysHelp", "pnlThresholds", 'A first sale within this many days makes them New.', 290, 468, w=240, h=34, tag="hint", auto=False),
    label("lblRiskLive", "pnlThresholds", "", 556, 414, w=240, h=51, tag="card-title", auto=False),
]
for c in ss:   # three columns of 240 that fit the window; the tab scrolls when the window is short
    if c["name"] == "pnlThresholds": c["props"] = [p if p[0] != "Size" else ("Size", S(820, 560)) for p in c["props"]]
    if c["name"] == "tabThresholds": c["props"].append(("AutoScroll", "true"))
generate("Aperture_CRM.Forms.Views", "StoreSettingsView", "ViewBase", r"Forms\Views\StoreSettingsView.Designer.cs", ss,
         VIEW_SELF + [("lblTitle.Text", Q("Store settings")), ("lblSubtitle.Text", Q("Your own lists. Nothing here is built into the system.")),
                      ("Name", Q("StoreSettingsView")), ("Size", S(1040, 600))], kind="UserControl")

# ---------------- ReportsView (plan 5.10; UI Guide P6) ----------------
rv = [
    panel("pnlForm", "this", 20, 96, 640, 420, tag="card"),
    label("lblReport", "pnlForm", "Report", 24, 20, tag="field"),
    flp("flpReport", "pnlForm", 24, 44, 592, 36, "chips"),
    label("lblReportHelp", "pnlForm", "", 24, 84, w=592, h=17, tag="hint", auto=False),
    label("lblPeriod", "pnlForm", "Period", 24, 112, tag="field"),
    flp("flpPeriod", "pnlForm", 24, 136, 592, 36, "chips"),
    panel("pnlCustom", "pnlForm", 24, 178, 592, 56, visible=False),
    label("lblFrom", "pnlCustom", "From", 0, 0, tag="field"),
    C("dtpFrom", "DateTimePicker", "pnlCustom", ("CustomFormat", Q("MMM d, yyyy")), ("Format", SWF + "DateTimePickerFormat.Custom"),
      ("Location", P(0, 24)), ("Size", S(160, 25)), events=[("CloseUp", "dtpRange_CloseUp")]),
    label("lblTo", "pnlCustom", "To", 180, 0, tag="field"),
    C("dtpTo", "DateTimePicker", "pnlCustom", ("CustomFormat", Q("MMM d, yyyy")), ("Format", SWF + "DateTimePickerFormat.Custom"),
      ("Location", P(180, 24)), ("Size", S(160, 25)), events=[("CloseUp", "dtpRange_CloseUp")]),
    label("lblSecPreview", "pnlForm", "This report will contain", 24, 246, tag="section-label"),
    label("lblPreview", "pnlForm", "", 24, 270, w=592, h=28, tag="card-title", auto=False),
    label("lblPreviewHelp", "pnlForm", "", 24, 300, w=592, h=17, tag="hint", auto=False),
    ev(button("btnExport", "pnlForm", "Export PDF", 24, 332, 140, "primary"), ("Click", "btnExport_Click")),
    label("lblMessage", "pnlForm", "", 180, 340, w=436, h=17, tag="message", auto=False),
    panel("pnlSaved", "pnlForm", 24, 376, 592, 40, tag="callout-info", visible=False),
    label("lblSaved", "pnlSaved", "Saved to Documents\\Aperture Reports. Editing is locked.", 10, 4, w=480, h=32, auto=False),
    ev(label("lnkOpen", "pnlSaved", "Open", 520, 12, w=60, h=18, tag="link", auto=False), ("Click", "lnkOpen_Click")),
]
middle_left(rv, "lblSaved", "lblPreview")
generate("Aperture_CRM.Forms.Views", "ReportsView", "ViewBase", r"Forms\Views\ReportsView.Designer.cs", rv,
         VIEW_SELF + [("lblTitle.Text", Q("Reports")), ("lblSubtitle.Text", Q("PDFs are locked against editing")),
                      ("Name", Q("ReportsView")), ("Size", S(1040, 600))], kind="UserControl")
