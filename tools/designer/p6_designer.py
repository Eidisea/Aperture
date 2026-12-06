"""Phase 6 designer files: NewContactBox, Log interaction panel, Interaction panel, Interactions list, Follow-ups."""
import os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from gen_designer import *

TR = anchor("Top", "Right")
TLR = anchor("Top", "Left", "Right")
SELF = [("AutoScaleDimensions", "new System.Drawing.SizeF(96F, 96F)"), ("AutoScaleMode", SWF + "AutoScaleMode.Dpi")]


def ev(c, *events):
    c["events"] = list(events)
    return c


def rb(name, parent, text, w=130):
    return C(name, "RadioButton", parent, ("Size", S(w, 30)), ("Text", Q(text)))


# ---------------- NewContactBox: + Add contact, inline (plan 5.5, 5.7) ----------------
nc = [
    label("lblNewContact", "this", "New contact", 14, 10, tag="section-label"),
    label("lblNewName", "this", "Full name", 14, 30, tag="field"),
    textbox("txtNewName", "this", 22, 54, 360, maxlen=200, anchor_=TLR),
    label("lblNewMobile", "this", "Mobile number", 14, 84, tag="field"),
    textbox("txtNewMobile", "this", 22, 108, 180, placeholder="0917 555 0142", maxlen=20),
    ev(button("btnNewSave", "this", "Save contact", 218, 102, 104, "secondary", h=32), ("Click", "btnNewSave_Click")),
    ev(button("btnNewCancel", "this", "Cancel", 324, 102, 66, "ghost", h=32), ("Click", "btnNewCancel_Click")),
    label("errNewContact", "this", "", 14, 136, tag="field-error"),
]
generate("Aperture_CRM.Forms.Panels", "NewContactBox", "UserControl", r"Forms\Panels\NewContactBox.Designer.cs", nc,
         SELF + [("Name", Q("NewContactBox")), ("Size", S(404, 158)), ("Tag", Q("card"))], kind="UserControl")

# ---------------- LogInteractionPanel (plan 5.7; UI Guide S5) ----------------
li = [
    C("flpType", "FlowLayoutPanel", "flpActions", ("Size", S(400, 38)), ("Tag", Q("segmented"))),
    rb("rbInquiry", "flpType", "Inquiry"), rb("rbComplaint", "flpType", "Complaint"), rb("rbFeedback", "flpType", "Feedback"),
    label("lblCustomer", "pnlBody", "Customer", 18, 16, tag="field"),
    combo("cboCustomer", "pnlBody", 18, 40, 404, tag="picker", placeholder="Search name or mobile", anchor_=TLR),
    label("errCustomer", "pnlBody", "", 18, 72, tag="field-error"),
    C("newContact", "Aperture_CRM.Forms.Panels.NewContactBox", "pnlBody", ("Anchor", TLR), ("Location", P(18, 76)), ("Size", S(404, 158)), ("Visible", "false")),
    # inquiry
    panel("pnlInquiry", "pnlBody", 18, 96, 404, 330, anchor_=TLR),
    label("lblCategory", "pnlInquiry", "Category", 0, 0, tag="field"),
    combo("cboCategory", "pnlInquiry", 0, 24, 404, anchor_=TLR),
    label("lblItem", "pnlInquiry", "Item (optional)", 0, 64, tag="field"),
    combo("cboItem", "pnlInquiry", 0, 88, 404, tag="picker", placeholder="Search items", anchor_=TLR),
    label("lblSubject", "pnlInquiry", "What they asked", 0, 128, tag="field"),
    textbox("txtSubject", "pnlInquiry", 8, 154, 388, maxlen=150, anchor_=TLR),
    label("errSubject", "pnlInquiry", "", 0, 182, tag="field-error"),
    label("lblChannel", "pnlInquiry", "Channel", 0, 202, tag="field"),
    flp("flpChannel", "pnlInquiry", 0, 226, 404, 36, "chips", anchor_=TLR),
    label("lblInquiryStatus", "pnlInquiry", "Status", 0, 268, tag="field"),
    combo("cboInquiryStatus", "pnlInquiry", 0, 292, 404, anchor_=TLR),
    # complaint
    panel("pnlComplaint", "pnlBody", 18, 96, 404, 360, anchor_=TLR, visible=False),
    label("lblComplaintType", "pnlComplaint", "Complaint type", 0, 0, tag="field"),
    combo("cboComplaintType", "pnlComplaint", 0, 24, 404, anchor_=TLR),
    label("errComplaintType", "pnlComplaint", "", 0, 54, tag="field-error"),
    label("lblPriority", "pnlComplaint", "Priority", 0, 74, tag="field"),
    flp("flpPriority", "pnlComplaint", 0, 98, 404, 36, "chips", anchor_=TLR),
    label("lblWhat", "pnlComplaint", "What happened", 0, 140, tag="field"),
    textbox("txtWhat", "pnlComplaint", 4, 168, 396, multiline=True, h=58, maxlen=500, anchor_=TLR),
    label("errWhat", "pnlComplaint", "", 0, 234, tag="field-error"),
    label("lblSale", "pnlComplaint", "Related sale (optional)", 0, 254, tag="field"),
    combo("cboSale", "pnlComplaint", 0, 278, 404, anchor_=TLR),
    panel("pnlComplaintNote", "pnlComplaint", 0, 316, 404, 40, tag="callout-info", anchor_=TLR),
    label("lblComplaintNote", "pnlComplaintNote", "Goes to Follow-ups. Staff resolve Low and Medium; a manager resolves High.", 10, 4, w=384, h=32, auto=False),
    # feedback
    panel("pnlFeedback", "pnlBody", 18, 96, 404, 200, anchor_=TLR, visible=False),
    label("lblRating", "pnlFeedback", "Rating", 0, 0, tag="field"),
    panel("pnlStars", "pnlFeedback", 0, 24, 170, 30, tag="stars"),
    label("errRating", "pnlFeedback", "", 0, 58, tag="field-error"),
    label("lblComment", "pnlFeedback", "Comment (optional)", 0, 80, tag="field"),
    textbox("txtComment", "pnlFeedback", 4, 108, 396, multiline=True, h=58, maxlen=500, anchor_=TLR),
]
for c in li:
    if c["name"] == "lblComplaintNote": c["props"].append(("TextAlign", "System.Drawing.ContentAlignment.MiddleLeft"))
generate("Aperture_CRM.Forms.Panels", "LogInteractionPanel", "SidePanelBase", r"Forms\Panels\LogInteractionPanel.Designer.cs", li,
         SELF + [("Name", Q("LogInteractionPanel"))], kind="UserControl")

# ---------------- InteractionPanel (plan 5.8): the record, its history, Change status ----------------
ip = [
    ev(button("btnCustomer", "flpActions", "Open customer", 0, 0, 160, "ghost", h=32), ("Click", "btnCustomer_Click")),
    ev(button("btnRecordSale", "flpActions", "Record sale", 0, 0, 112, "secondary", h=32), ("Click", "btnRecordSale_Click")),
    panel("pnlInfo", "pnlBody", 18, 16, 404, 96, tag="kv", anchor_=TLR),
    label("lblSecHistory", "pnlBody", "History", 18, 124, tag="section-label"),
    panel("pnlHistory", "pnlBody", 18, 146, 404, 110, tag="timeline", anchor_=TLR),
    label("lblSecChange", "pnlBody", "Change status", 18, 268, tag="section-label"),
    panel("pnlManagerNote", "pnlBody", 18, 290, 404, 40, tag="callout", anchor_=TLR, visible=False),
    label("lblManagerNote", "pnlManagerNote", "Only a manager can resolve a high-priority complaint. Mark it in progress so they see it.", 10, 4, w=384, h=32, auto=False),
    label("lblNext", "pnlBody", "New status", 18, 340, tag="field"),
    combo("cboNext", "pnlBody", 18, 364, 404, anchor_=TLR, events=[("SelectionChangeCommitted", "cboNext_SelectionChangeCommitted")]),
    label("lblNotes", "pnlBody", "Resolution notes", 18, 404, tag="field"),
    textbox("txtNotes", "pnlBody", 22, 432, 396, multiline=True, h=58, maxlen=500, anchor_=TLR),
    label("errNotes", "pnlBody", "", 18, 498, tag="field-error"),
]
for c in ip:
    if c["name"] == "lblManagerNote": c["props"].append(("TextAlign", "System.Drawing.ContentAlignment.MiddleLeft"))
generate("Aperture_CRM.Forms.Panels", "InteractionPanel", "SidePanelBase", r"Forms\Panels\InteractionPanel.Designer.cs", ip,
         SELF + [("Name", Q("InteractionPanel"))], kind="UserControl")

# ---------------- InteractionsView (plan 5.8) ----------------
iv = [action("btnLog", "Log interaction", "primary", w=150, events=[("Click", "btnLog_Click")])] + list_body(
    "pnlTools", "Search customer or text", ("cboType", "Type", [("SelectionChangeCommitted", "cboType_SelectionChangeCommitted")]),
    "Click a row to open it", "No interactions match.", grid_events=[("CellClick", "dgvMain_CellClick"), ("KeyDown", "dgvMain_KeyDown")])
iv += [
    label("lblStatus", "pnlTools", "Status", 486, 12, tag="field"),
    combo("cboStatus", "pnlTools", 540, 8, 150, events=[("SelectionChangeCommitted", "cboStatus_SelectionChangeCommitted")]),
    C("chkOverdue", "CheckBox", "pnlTools", ("AutoSize", "true"), ("Location", P(706, 11)), ("Size", S(110, 21)), ("Text", Q("Overdue only")),
      events=[("CheckedChanged", "chkOverdue_CheckedChanged")]),
]
PLACE = {"txtSearch": (8, 8, 230), "lblFilter": (258, 12, None), "cboType": (306, 8, 150), "lblCount": (830, 12, 120)}
for c in iv:
    if c["name"] in PLACE:
        x, y, w = PLACE[c["name"]]
        c["props"] = [p if p[0] != "Location" else ("Location", P(x, y)) for p in c["props"]]
        if w: c["props"] = [p if p[0] != "Size" else ("Size", S(w, 25 if c["type"] != "Label" else 17)) for p in c["props"]]
generate("Aperture_CRM.Forms.Views", "InteractionsView", "ViewBase", r"Forms\Views\InteractionsView.Designer.cs", iv,
         VIEW_SELF + [("lblTitle.Text", Q("Interactions")), ("lblSubtitle.Text", Q("Inquiries, complaints and feedback")),
                      ("Name", Q("InteractionsView")), ("Size", S(1040, 600))], kind="UserControl")

# ---------------- FollowUpsView (plan 5.3; UI Guide S4) ----------------
def group_card(prefix, title, help_text, y):
    return [
        panel(f"pnl{prefix}", "pnlStack", 0, y, 860, 200, tag="card", anchor_=TLR),
        label(f"lbl{prefix}Title", f"pnl{prefix}", title, 16, 14, tag="card-title"),
        label(f"lbl{prefix}Count", f"pnl{prefix}", "", 190, 15, w=30, h=18, tag="count-chip", auto=False),
        label(f"lbl{prefix}Help", f"pnl{prefix}", help_text, 240, 16, w=360, h=17, tag="hint", auto=False),
        C(f"dgv{prefix}", "DataGridView", f"pnl{prefix}", ("AccessibleDescription", Q("Nothing here.")), ("Anchor", TLR),
          ("Location", P(12, 44)), ("Size", S(836, 120)), events=[("CellClick", "dgvGroup_CellClick")]),
        label(f"lbl{prefix}Foot", f"pnl{prefix}", "", 16, 174, w=600, h=17, tag="hint", auto=False),
    ]

fu = [
    C("pnlStack", "Panel", "this", ("AutoScroll", "true"), ("Dock", DOCK["Fill"]), ("Location", P(20, 122)), ("Size", S(860, 458))),   # Fill first: docked last
    panel("pnlTools", "this", 20, 76, 860, 46, dock="Top"),
    C("flpScope", "FlowLayoutPanel", "pnlTools", ("Location", P(8, 6)), ("Size", S(270, 36)), ("Tag", Q("segmented")), ("WrapContents", "false")),
    ev(rb("rbMine", "flpScope", "My items only", 128), ("CheckedChanged", "rbScope_CheckedChanged")),
    ev(rb("rbEveryone", "flpScope", "Everyone", 128), ("CheckedChanged", "rbScope_CheckedChanged")),
    label("lblToDo", "pnlTools", "", 296, 14, w=420, h=17, tag="hint", auto=False),
] + group_card("Complaints", "Complaints to resolve", "", 0) + group_card("Ready", "Ready to call", "These items are back in stock", 212) \
  + group_card("Inquiries", "Inquiries to follow up", "Still open after 3 days", 424)   + group_card("Retention", "Retention actions due", "Assigned to you, due within 2 days or past", 636)   # Lab 2, Standard and up
generate("Aperture_CRM.Forms.Views", "FollowUpsView", "ViewBase", r"Forms\Views\FollowUpsView.Designer.cs", fu,
         VIEW_SELF + [("lblTitle.Text", Q("Follow-ups")), ("lblSubtitle.Text", Q("Things that need someone to act today")),
                      ("Name", Q("FollowUpsView")), ("Size", S(900, 600))], kind="UserControl")
