"""Phase 7 designer files: Stock list, item panel, Count stock dialog, Add item panel (plan 5.9; UI Guide S6)."""
import os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from gen_designer import *

TR = anchor("Top", "Right")
TLR = anchor("Top", "Left", "Right")
SELF = [("AutoScaleDimensions", "new System.Drawing.SizeF(96F, 96F)"), ("AutoScaleMode", SWF + "AutoScaleMode.Dpi")]


def ev(c, *events):
    c["events"] = list(events)
    return c


def nud(name, parent, x, y, w):
    return C(name, "NumericUpDown", parent, ("Location", P(x, y)), ("Maximum", "new decimal(new int[] { 100000, 0, 0, 0 })"),
             ("Size", S(w, 25)))


# ---------------- StockView (plan 5.9) ----------------
sv = [action("btnCount", "Count stock", "primary", w=128, events=[("Click", "btnCount_Click")]),
      action("btnAddItem", "Add item", "secondary", w=112, events=[("Click", "btnAddItem_Click")])] + list_body(
    "pnlTools", "Search items or categories", ("cboStatus", "Status", [("SelectionChangeCommitted", "cboStatus_SelectionChangeCommitted")]),
    "Click an item to see its stock and waitlist", "No items match.", grid_events=[("CellClick", "dgvMain_CellClick"), ("KeyDown", "dgvMain_KeyDown")])
PLACE = {"txtSearch": (8, 8, 260), "lblFilter": (288, 12, None), "cboStatus": (340, 8, 150), "lblCount": (510, 12, 150)}
for c in sv:
    if c["name"] in PLACE:
        x, y, w = PLACE[c["name"]]
        c["props"] = [p if p[0] != "Location" else ("Location", P(x, y)) for p in c["props"]]
        if w: c["props"] = [p if p[0] != "Size" else ("Size", S(w, 25 if c["type"] != "Label" else 17)) for p in c["props"]]
generate("Aperture_CRM.Forms.Views", "StockView", "ViewBase", r"Forms\Views\StockView.Designer.cs", sv,
         VIEW_SELF + [("lblTitle.Text", Q("Stock")), ("lblSubtitle.Text", Q("What is on the shelf at Main Branch")),
                      ("Name", Q("StockView")), ("Size", S(1040, 600))], kind="UserControl")

# ---------------- ItemPanel: on hand, waiting, last count; the waitlist; stock history ----------------
ip = [
    ev(button("btnCount", "flpActions", "Count stock", 0, 0, 120, "secondary", h=32), ("Click", "btnCount_Click")),
    panel("pnlSummary", "pnlBody", 18, 16, 404, 54, tag="summary", anchor_=TLR),
    panel("pnlCallout", "pnlBody", 18, 82, 404, 40, tag="callout", anchor_=TLR, visible=False),
    label("lblCallout", "pnlCallout", "", 10, 4, w=384, h=32, auto=False),
    label("lblSecWaitlist", "pnlBody", "Waitlist", 18, 134, tag="section-label"),
    panel("pnlWaitlist", "pnlBody", 18, 156, 404, 82, tag="timeline", anchor_=TLR),
    label("lblSecHistory", "pnlBody", "Stock history", 18, 250, tag="section-label"),
    panel("pnlHistory", "pnlBody", 18, 272, 404, 54, tag="timeline", anchor_=TLR),
    label("lblHistoryMore", "pnlBody", "", 18, 334, w=404, h=17, tag="hint", auto=False),
]
for c in ip:
    if c["name"] == "lblCallout": c["props"].append(("TextAlign", "System.Drawing.ContentAlignment.MiddleLeft"))
generate("Aperture_CRM.Forms.Panels", "ItemPanel", "SidePanelBase", r"Forms\Panels\ItemPanel.Designer.cs", ip,
         SELF + [("Name", Q("ItemPanel"))], kind="UserControl")

# ---------------- CountStockDialog (plan 5.9) ----------------
cd = [
    label("lblItem", "pnlFields", "Item", 24, 8, tag="field"),
    combo("cboItem", "pnlFields", 24, 32, 472, tag="picker", placeholder="Search items",
          events=[("SelectedIndexChanged", "cboItem_SelectedIndexChanged")]),
    label("errItem", "pnlFields", "", 24, 62, tag="field-error"),
    label("lblCount", "pnlFields", "Counted on hand", 24, 84, tag="field"),
    nud("nudCount", "pnlFields", 24, 108, 140),
    label("lblHelp", "pnlFields", "Enter what is on the shelf now.", 24, 140, w=472, h=17, tag="hint", auto=False),
    label("lblNow", "pnlFields", "", 24, 160, w=472, h=17, tag="hint", auto=False),
    panel("pnlWaiting", "pnlFields", 24, 188, 472, 40, tag="callout-info", visible=False),
    label("lblWaiting", "pnlWaiting", "", 10, 4, w=452, h=32, auto=False),
]
for c in cd:
    if c["name"] == "lblWaiting": c["props"].append(("TextAlign", "System.Drawing.ContentAlignment.MiddleLeft"))
generate("Aperture_CRM.Forms.Dialogs", "CountStockDialog", "DialogBase", r"Forms\Dialogs\CountStockDialog.Designer.cs", cd,
         SELF + [("ClientSize", S(520, 380)), ("btnSave.Text", Q("Save count")),
                 ("lblTitle.Text", Q("Count stock")), ("lblSubtitle.Text", Q("After a delivery or a shelf count.")),
                 ("Name", Q("CountStockDialog")), ("Text", Q("Count stock"))])

# ---------------- AddItemPanel (plan 5.9): name, category, starting count; no price, no reorder level ----------------
ai = [
    label("lblName", "pnlBody", "Name", 18, 16, tag="field"),
    textbox("txtName", "pnlBody", 22, 42, 396, maxlen=200, anchor_=TLR),
    label("errName", "pnlBody", "", 18, 70, tag="field-error"),
    label("lblCategory", "pnlBody", "Category", 18, 92, tag="field"),
    combo("cboCategory", "pnlBody", 18, 116, 404, anchor_=TLR, events=[("SelectionChangeCommitted", "cboCategory_SelectionChangeCommitted")]),
    label("errCategory", "pnlBody", "", 18, 146, tag="field-error"),
    panel("pnlStart", "pnlBody", 18, 168, 404, 90, anchor_=TLR),
    label("lblStart", "pnlStart", "Starting count", 0, 0, tag="field"),
    nud("nudStart", "pnlStart", 0, 24, 140),
    label("lblStartHelp", "pnlStart", "What is on the shelf now. You can count it again any time.", 0, 56, w=404, h=17, tag="hint", auto=False),
    panel("pnlServiceNote", "pnlBody", 18, 168, 404, 40, tag="callout-info", anchor_=TLR, visible=False),
    label("lblServiceNote", "pnlServiceNote", "A service has no stock. It shows in the sale and inquiry pickers, not in this list.", 10, 4, w=384, h=32, auto=False),
]
for c in ai:
    if c["name"] == "lblServiceNote": c["props"].append(("TextAlign", "System.Drawing.ContentAlignment.MiddleLeft"))
generate("Aperture_CRM.Forms.Panels", "AddItemPanel", "SidePanelBase", r"Forms\Panels\AddItemPanel.Designer.cs", ai,
         SELF + [("Name", Q("AddItemPanel"))], kind="UserControl")
