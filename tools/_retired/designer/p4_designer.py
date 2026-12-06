"""Phase 4 designer files: customer panel, contact panel, confirm dialog, Customers list, Home."""
import os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from gen_designer import *

TR = anchor("Top", "Right")
TLR = anchor("Top", "Left", "Right")
SELF = [("AutoScaleDimensions", "new System.Drawing.SizeF(96F, 96F)"), ("AutoScaleMode", SWF + "AutoScaleMode.Dpi")]


def no_location(c):
    c["props"] = [p for p in c["props"] if p[0] != "Location"]
    return c


# ---------------- CustomerPanel: the customer's record (plan 5.4) ----------------
cp = [
    no_location(button("btnRecordSale", "flpActions", "Record sale", 0, 0, 112, "primary", h=32, events=[("Click", "btnRecordSale_Click")])),
    no_location(button("btnLogInteraction", "flpActions", "Log interaction", 0, 0, 128, "secondary", h=32, events=[("Click", "btnLogInteraction_Click")])),
    no_location(button("btnEdit", "flpActions", "Edit", 0, 0, 60, "ghost", h=32, events=[("Click", "btnEdit_Click")])),
    # Lab 2 Phase 12: Log action (Manager, Standard and up, At risk or Lost, no Pending action)
    no_location(button("btnLogAction", "flpActions", "Log action", 0, 0, 104, "secondary", h=32, events=[("Click", "btnLogAction_Click")])),
    panel("pnlSummary", "pnlBody", 18, 16, 404, 54, tag="summary", anchor_=TLR),
    # Lab 2 Phase 9: flag and nudge when an active Required custom field has no value
    # Lab 2 Phase 11: why an At risk or Lost customer is flagged
    label("lblWhy", "pnlBody", "", 18, 78, w=404, h=34, tag="hint", auto=False, anchor_=TLR),
    panel("pnlMissing", "pnlBody", 18, 82, 404, 44, tag="callout", anchor_=TLR, visible=False),
    label("lblMissing", "pnlMissing", "", 10, 4, w=250, h=36, auto=False, anchor_=TLR),
    button("btnCompleteDetails", "pnlMissing", "Complete details", 268, 6, 128, "secondary", h=32, anchor_=TR, events=[("Click", "btnCompleteDetails_Click")]),
    label("lblSecDetails", "pnlBody", "Details", 18, 86, tag="section-label"),
    panel("pnlDetails", "pnlBody", 18, 106, 404, 48, tag="kv", anchor_=TLR),
    label("lblSecMore", "pnlBody", "Additional details", 18, 166, tag="section-label"),
    panel("pnlMore", "pnlBody", 18, 186, 404, 48, tag="kv", anchor_=TLR),
    label("lblSecHistory", "pnlBody", "History", 18, 246, tag="section-label"),
    flp("flpHistoryChips", "pnlBody", 18, 268, 404, 36, "chips", anchor_=TLR),
    panel("pnlHistory", "pnlBody", 18, 308, 404, 162, tag="timeline", anchor_=TLR),
]
for c in cp:
    if c["name"] == "lblMissing": c["props"].append(("TextAlign", "System.Drawing.ContentAlignment.MiddleLeft"))
generate("Aperture_CRM.Forms.Panels", "CustomerPanel", "SidePanelBase", r"Forms\Panels\CustomerPanel.Designer.cs", cp,
         SELF + [("Name", Q("CustomerPanel"))], kind="UserControl")

# ---------------- ContactPanel: Add contact / Edit (plan 5.4 table) ----------------
ct = [
    no_location(button("btnDeactivate", "flpActions", "Deactivate", 0, 0, 104, "danger", h=32, events=[("Click", "btnDeactivate_Click")])),
    label("lblName", "pnlBody", "Full name", 18, 16, tag="field"),
    textbox("txtName", "pnlBody", 26, 42, 388, maxlen=200, anchor_=TLR),
    label("errName", "pnlBody", "", 18, 70, tag="field-error"),
    label("lblMobile", "pnlBody", "Mobile number", 18, 94, tag="field"),
    textbox("txtMobile", "pnlBody", 26, 120, 388, placeholder="0917 555 0142", maxlen=20, anchor_=TLR, events=[("TextChanged", "txtMobile_TextChanged")]),
    label("errMobile", "pnlBody", "", 18, 148, tag="field-error"),
    panel("pnlDuplicate", "pnlBody", 18, 150, 404, 40, tag="callout", anchor_=TLR, visible=False),
    label("lblDuplicate", "pnlDuplicate", "This number belongs to someone else.", 10, 11, w=290, h=18, auto=False),
    label("lnkOpenProfile", "pnlDuplicate", "Open profile", 310, 11, w=84, h=18, tag="link", auto=False, anchor_=TR),
    label("lblEmail", "pnlBody", "Email", 18, 198, tag="field"),
    textbox("txtEmail", "pnlBody", 26, 224, 388, placeholder="Optional", maxlen=256, anchor_=TLR),
    label("errEmail", "pnlBody", "", 18, 252, tag="field-error"),
    label("lblSecMore", "pnlBody", "Additional details", 18, 282, tag="section-label"),
    panel("pnlCustomFields", "pnlBody", 18, 304, 404, 120, anchor_=TLR),
]
for c in ct:
    if c["name"] == "lnkOpenProfile": c["events"] = [("Click", "lnkOpenProfile_Click")]
generate("Aperture_CRM.Forms.Panels", "ContactPanel", "SidePanelBase", r"Forms\Panels\ContactPanel.Designer.cs", ct,
         SELF + [("Name", Q("ContactPanel"))], kind="UserControl")

# ---------------- ConfirmDialog: one sentence and the consequence (plan 7) ----------------
cf = [label("lblText", "pnlFields", "", 24, 8, w=472, h=60, auto=False)]
generate("Aperture_CRM.Forms.Dialogs", "ConfirmDialog", "DialogBase", r"Forms\Dialogs\ConfirmDialog.Designer.cs", cf,
         SELF + [("ClientSize", S(520, 220)), ("Name", Q("ConfirmDialog"))])

# ---------------- CustomersView (plan 5.4; UI Guide S2) ----------------
cv = [action("btnAdd", "Add contact", "primary", w=140, events=[("Click", "btnAdd_Click")])] + list_body(
    "pnlTools", "Search name, mobile or details", ("cboStatus", "Status", [("SelectionChangeCommitted", "cboStatus_SelectionChangeCommitted")]),
    "Click a name to open the customer's panel", "No one matches. Check the spelling or add them as a contact.",
    grid_events=[("CellClick", "dgvMain_CellClick"), ("KeyDown", "dgvMain_KeyDown")])
# Lab 2 Phase 9: the "Details missing" filter (a filter chip when ticked)
cv.append(C("chkMissing", "CheckBox", "pnlTools", ("AutoSize", "true"), ("Location", P(632, 11)), ("Size", S(120, 21)),
            ("Text", Q("Details missing")), events=[("CheckedChanged", "chkMissing_CheckedChanged")]))
# Lab 2 Phase 11: the Segment filter (Standard and up; hidden on Basic)
cv.append(label("lblSegment", "pnlTools", "Segment", 432, 12, tag="field"))
cv.append(combo("cboSegment", "pnlTools", 496, 8, 120, events=[("SelectionChangeCommitted", "cboSegment_SelectionChangeCommitted")]))
for c in cv:
    PL = {"txtSearch": (8, 8, 210), "lblFilter": (232, 12, None), "cboStatus": (284, 8, 130), "lblCount": (762, 12, 84)}   # fits an 846 px view
    if c["name"] in PL:
        x, y, w = PL[c["name"]]
        c["props"] = [p if p[0] != "Location" else ("Location", P(x, y)) for p in c["props"]]
        if w: c["props"] = [p if p[0] != "Size" else ("Size", S(w, 25 if c["type"] != "Label" else 17)) for p in c["props"]]
generate("Aperture_CRM.Forms.Views", "CustomersView", "ViewBase", r"Forms\Views\CustomersView.Designer.cs", cv,
         VIEW_SELF + [("lblTitle.Text", Q("Customers")), ("lblSubtitle.Text", Q("Contacts and customers at Main Branch")),
                      ("Name", Q("CustomersView")), ("Size", S(900, 600))], kind="UserControl")

# ---------------- HomeView (plan 5.2; UI Guide S1) ----------------
def card_head(prefix, parent, title):
    return [
        panel(f"pnl{prefix}Head", parent, 12, 12, 600, 40, dock="Top"),
        label(f"lbl{prefix}Title", f"pnl{prefix}Head", title, 4, 10, tag="card-title"),
        label(f"lbl{prefix}Count", f"pnl{prefix}Head", "", 150, 11, w=30, h=18, tag="count-chip", auto=False),
        label(f"lbl{prefix}Link", f"pnl{prefix}Head", "Open", 480, 11, w=116, h=18, tag="link", auto=False, anchor_=TR),
    ]

hv = [
    action("btnRecordSale", "Record sale", "primary", w=128, events=[("Click", "btnRecordSale_Click")]),
    action("btnLogInteraction", "Log interaction", "secondary", w=140, events=[("Click", "btnLogInteraction_Click")]),
    C("tlpBody", "TableLayoutPanel", "this", ("ColumnCount", "2"), ("Dock", DOCK["Fill"]), ("Location", P(20, 168)),
      ("RowCount", "1"), ("Size", S(860, 412)),
      extra=["ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 69F));",
             "ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 31F));",
             "RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100F));"]),
    panel("pnlNeeds", "tlpBody", 0, 0, 590, 412, tag="card", dock="Fill", cell=(0, 0)),
    C("dgvNeeds", "DataGridView", "pnlNeeds", ("AccessibleDescription", Q("You're all caught up. New follow-ups will appear here.")),
      ("Dock", DOCK["Fill"]), ("Location", P(12, 52)), ("Size", S(566, 300)),
      events=[("CellClick", "dgvNeeds_CellClick")]),
    panel("pnlNeedsFoot", "pnlNeeds", 12, 360, 566, 32, dock="Bottom"),
    label("lblNeedsSort", "pnlNeedsFoot", "", 4, 8, tag="hint"),
    label("lblNeedsMore", "pnlNeedsFoot", "", 380, 8, w=182, h=18, tag="link", auto=False, anchor_=TR),
] + card_head("Needs", "pnlNeeds", "Needs you today") + [
    panel("pnlSales", "tlpBody", 600, 0, 260, 412, tag="card", dock="Fill", cell=(1, 0)),
    C("dgvSales", "DataGridView", "pnlSales", ("AccessibleDescription", Q("No sales yet today.")), ("ColumnHeadersVisible", "false"),
      ("Dock", DOCK["Fill"]), ("Location", P(12, 52)), ("Size", S(236, 300)), events=[("CellClick", "dgvSales_CellClick")]),
    panel("pnlSalesFoot", "pnlSales", 12, 360, 236, 32, dock="Bottom"),
    label("lblSalesTotalCaption", "pnlSalesFoot", "Total today", 4, 8, tag="hint"),
    label("lblSalesTotal", "pnlSalesFoot", "", 100, 7, w=132, h=20, tag="card-title", auto=False, anchor_=TR),
] + card_head("Sales", "pnlSales", "Today's sales") + [
    panel("pnlBigNums", "this", 20, 80, 860, 80, tag="bignums", dock="Top"),
]
for c in hv:
    if c["name"] in ("lblNeedsLink", "lblSalesLink", "lblNeedsMore"): c["events"] = [("Click", c["name"] + "_Click")]
    if c["name"] == "lblSalesTotal": c["props"].append(("TextAlign", "System.Drawing.ContentAlignment.MiddleRight"))
generate("Aperture_CRM.Forms.Views", "HomeView", "ViewBase", r"Forms\Views\HomeView.Designer.cs", hv,
         VIEW_SELF + [("lblTitle.Tag", Q("hero-title")), ("lblSubtitle.Tag", Q("hero-subtitle")),
                      ("lblTitle.Text", Q("Good morning")), ("lblSubtitle.Text", Q("Today")),
                      ("Name", Q("HomeView")), ("Size", S(900, 600))], kind="UserControl")
