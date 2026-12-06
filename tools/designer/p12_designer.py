"""Lab 2 Phase 12 designer files: Retention (two tabs), its two lists, the Log action panel and the action panel.
Revisions R3: Log action can open with a customer to pick (from a graph detail panel)."""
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


def middle_left(ctrls, *names):
    for c in ctrls:
        if c["name"] in names: c["props"].append(("TextAlign", "System.Drawing.ContentAlignment.MiddleLeft"))


def tab_list(extra_tools):
    """A list inside a Retention tab: tools row (search, filters, count), filter chips, the grid card with its pager."""
    return [
        panel("pnlGrid", "this", 0, 52, 900, 420, tag="card", dock="Fill"),
        grid("dgvMain", "pnlGrid", "Nothing here yet.", events=[("CellClick", "dgvMain_CellClick")]),
        flp("flpPager", "pnlGrid", 12, 366, 876, 44, "pager", dock="Bottom"),
        label("lblHint", "flpPager", "", 0, 0, tag="hint"),
        flp("flpFilters", "this", 0, 46, 900, 6, "filter-chips", dock="Top"),
        panel("pnlTools", "this", 0, 0, 900, 46, dock="Top"),
        textbox("txtSearch", "pnlTools", 8, 8, 240, placeholder="Search customers", tag="search"),
    ] + extra_tools


# ---------------- RiskListView: the At risk tab ----------------
rl = tab_list([
    label("lblShow", "pnlTools", "Show", 268, 12, tag="field"),
    combo("cboSegment", "pnlTools", 314, 8, 150, events=[("SelectionChangeCommitted", "cboSegment_SelectionChangeCommitted")]),
    label("lblCount", "pnlTools", "", 484, 12, w=200, auto=False, tag="subtitle"),
])
generate("Aperture_CRM.Forms.Views", "RiskListView", "ViewBase", r"Forms\Views\RiskListView.Designer.cs", rl,
         VIEW_SELF + [("pnlTop.Visible", "false"), ("Name", Q("RiskListView")), ("Size", S(900, 472))], kind="UserControl")

# ---------------- ActionsListView: the Actions tab ----------------
al = tab_list([
    label("lblStatus", "pnlTools", "Status", 268, 12, tag="field"),
    combo("cboStatus", "pnlTools", 322, 8, 140, events=[("SelectionChangeCommitted", "cboStatus_SelectionChangeCommitted")]),
    C("flpWhose", "FlowLayoutPanel", "pnlTools", ("Location", P(480, 4)), ("Size", S(250, 38)), ("Tag", Q("segmented")), ("WrapContents", "false")),
    ev(rb("rbMine", "flpWhose", "My actions", 118), ("CheckedChanged", "rbWhose_CheckedChanged")),
    ev(rb("rbEveryone", "flpWhose", "Everyone", 118), ("CheckedChanged", "rbWhose_CheckedChanged")),
    label("lblCount", "pnlTools", "", 746, 12, w=150, auto=False, tag="subtitle"),
])
generate("Aperture_CRM.Forms.Views", "ActionsListView", "ViewBase", r"Forms\Views\ActionsListView.Designer.cs", al,
         VIEW_SELF + [("pnlTop.Visible", "false"), ("Name", Q("ActionsListView")), ("Size", S(900, 472))], kind="UserControl")

# ---------------- RetentionView: one header, two tabs ----------------
def tab(name, text):
    return C(name, "TabPage", "tabRetention", ("Location", P(4, 26)), ("Padding", "new System.Windows.Forms.Padding(0, 12, 0, 0)"),
             ("Size", S(852, 474)), ("Text", Q(text)))

rv = [
    C("tabRetention", "TabControl", "this", ("Dock", DOCK["Fill"]), ("Location", P(20, 76)), ("Size", S(860, 504)),
      events=[("SelectedIndexChanged", "tabRetention_SelectedIndexChanged")]),
    tab("tabAtRisk", "At risk"),
    C("listRisk", "Aperture_CRM.Forms.Views.RiskListView", "tabAtRisk", ("Dock", DOCK["Fill"]), ("Location", P(0, 12)), ("Size", S(852, 462))),
    tab("tabActions", "Actions"),
    C("listActions", "Aperture_CRM.Forms.Views.ActionsListView", "tabActions", ("Dock", DOCK["Fill"]), ("Location", P(0, 12)), ("Size", S(852, 462))),
]
generate("Aperture_CRM.Forms.Views", "RetentionView", "ViewBase", r"Forms\Views\RetentionView.Designer.cs", rv,
         VIEW_SELF + [("lblTitle.Text", Q("Retention")), ("lblSubtitle.Text", Q("Customers we may be losing, and what we did about it")),
                      ("Name", Q("RetentionView")), ("Size", S(1040, 600))], kind="UserControl")

# ---------------- LogActionPanel (plan Phase 12, item 4) ----------------
lp = [
    # Revisions R3: opened from a graph detail panel, Log action first asks which customer (the ones behind the number)
    panel("pnlPick", "pnlBody", 18, 16, 404, 74, anchor_=TLR, visible=False),
    label("lblCustomer", "pnlPick", "Customer", 0, 0, tag="field"),
    combo("cboCustomer", "pnlPick", 0, 24, 404, anchor_=TLR, events=[("SelectionChangeCommitted", "cboCustomer_SelectionChangeCommitted")]),
    label("errCustomer", "pnlPick", "", 0, 54, tag="field-error"),
    panel("pnlReasons", "pnlBody", 18, 16, 404, 64, tag="callout", anchor_=TLR),
    label("lblReasonsCaption", "pnlReasons", "Why they're at risk", 10, 6, tag="section-label"),
    label("lblReasons", "pnlReasons", "", 10, 26, w=384, h=34, auto=False, anchor_=TLR),
    label("lblAction", "pnlBody", "Action", 18, 94, tag="field"),
    combo("cboAction", "pnlBody", 18, 118, 404, anchor_=TLR),
    label("errAction", "pnlBody", "", 18, 148, tag="field-error"),
    label("lblSource", "pnlBody", "Based on", 18, 168, tag="field"),
    flp("flpSource", "pnlBody", 18, 192, 404, 36, "chips", anchor_=TLR),
    label("errSource", "pnlBody", "", 18, 232, tag="field-error"),
    label("lblWhy", "pnlBody", "Why this action", 18, 252, tag="field"),
    textbox("txtWhy", "pnlBody", 22, 278, 396, multiline=True, h=64, maxlen=500, anchor_=TLR),
    label("lblWhyHelp", "pnlBody",
          "One sentence a manager would accept, e.g. 'High-value Sony shooter, 2× past his usual cycle; voucher for a sensor clean.'",
          18, 348, w=404, h=34, tag="hint", auto=False, anchor_=TLR),
    label("errWhy", "pnlBody", "", 18, 384, tag="field-error"),
    label("lblAssigned", "pnlBody", "Assigned to", 18, 406, tag="field"),
    combo("cboAssigned", "pnlBody", 18, 430, 250),
    label("errAssigned", "pnlBody", "", 18, 460, tag="field-error"),
    label("lblDue", "pnlBody", "Due", 286, 406, tag="field"),
    C("dtpDue", "DateTimePicker", "pnlBody", ("CustomFormat", Q("MMM d, yyyy")), ("Format", SWF + "DateTimePickerFormat.Custom"),
      ("Location", P(286, 430)), ("Size", S(136, 25))),
    label("errDue", "pnlBody", "", 286, 460, tag="field-error"),
]
generate("Aperture_CRM.Forms.Panels", "LogActionPanel", "SidePanelBase", r"Forms\Panels\LogActionPanel.Designer.cs", lp,
         SELF + [("Name", Q("LogActionPanel"))], kind="UserControl")

# ---------------- ActionPanel: one action, and Record outcome ----------------
ap = [
    ev(button("btnCustomer", "flpActions", "Open customer", 0, 0, 160, "ghost", h=32), ("Click", "btnCustomer_Click")),
    panel("pnlInfo", "pnlBody", 18, 16, 404, 120, tag="kv", anchor_=TLR),
    label("lblSecRisk", "pnlBody", "Why they were at risk", 18, 148, tag="section-label"),
    label("lblRisk", "pnlBody", "", 18, 170, w=404, h=34, tag="hint", auto=False, anchor_=TLR),
    label("lblSecWhy", "pnlBody", "Why this action", 18, 214, tag="section-label"),
    label("lblJustification", "pnlBody", "", 18, 236, w=404, h=34, auto=False, anchor_=TLR),
    panel("pnlOutcome", "pnlBody", 18, 286, 404, 200, anchor_=TLR),
    label("lblSecOutcome", "pnlOutcome", "Record outcome", 0, 0, tag="section-label"),
    flp("flpOutcome", "pnlOutcome", 0, 22, 404, 36, "chips", anchor_=TLR),
    label("errOutcome", "pnlOutcome", "", 0, 62, tag="field-error"),
    label("lblNotes", "pnlOutcome", "Notes", 0, 82, tag="field"),
    textbox("txtNotes", "pnlOutcome", 4, 108, 396, multiline=True, h=58, maxlen=500, anchor_=TLR),
    label("errNotes", "pnlOutcome", "", 0, 172, tag="field-error"),
]
generate("Aperture_CRM.Forms.Panels", "ActionPanel", "SidePanelBase", r"Forms\Panels\ActionPanel.Designer.cs", ap,
         SELF + [("Name", Q("ActionPanel"))], kind="UserControl")
