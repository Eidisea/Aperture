"""Phase 5 designer files: Record sale panel, Sale panel, Void sale dialog, Sales list."""
import os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from gen_designer import *

TR = anchor("Top", "Right")
TLR = anchor("Top", "Left", "Right")
SELF = [("AutoScaleDimensions", "new System.Drawing.SizeF(96F, 96F)"), ("AutoScaleMode", SWF + "AutoScaleMode.Dpi")]


def no_location(c):
    c["props"] = [p for p in c["props"] if p[0] != "Location"]
    return c


def ev(c, *events):
    c["events"] = list(events)
    return c


# ---------------- RecordSalePanel (plan 5.5; UI Guide S3) ----------------
rs = [
    label("lblCustomer", "pnlBody", "Customer", 18, 16, tag="field"),
    combo("cboCustomer", "pnlBody", 18, 40, 404, tag="picker", placeholder="Search name or mobile", anchor_=TLR),
    label("errCustomer", "pnlBody", "", 18, 72, tag="field-error"),
    # the short contact form, inline (+ Add contact): the shared NewContactBox
    C("newContact", "Aperture_CRM.Forms.Panels.NewContactBox", "pnlBody", ("Anchor", TLR), ("Location", P(18, 76)), ("Size", S(404, 158)), ("Visible", "false")),
    label("lblReceipt", "pnlBody", "Receipt number", 18, 96, tag="field"),
    textbox("txtReceipt", "pnlBody", 26, 122, 180, maxlen=30),
    label("lblDate", "pnlBody", "Date", 226, 96, tag="field"),
    C("dtpDate", "DateTimePicker", "pnlBody", ("CustomFormat", Q("MMM d, yyyy")), ("Format", SWF + "DateTimePickerFormat.Custom"),
      ("Location", P(226, 120)), ("Size", S(196, 25))),
    label("lblReceiptHelp", "pnlBody", "The number printed on the receipt. Leave blank and Aperture numbers it.", 18, 152, w=404, h=17, tag="hint", auto=False),
    label("errReceipt", "pnlBody", "", 18, 172, tag="field-error"),
    label("lblPayment", "pnlBody", "Payment", 18, 196, tag="field"),
    flp("flpPayment", "pnlBody", 18, 220, 404, 36, "chips", anchor_=TLR),
    label("lblSecItems", "pnlBody", "Items", 18, 266, tag="section-label"),
    panel("pnlLineHead", "pnlBody", 18, 288, 404, 18, anchor_=TLR),
    label("lblHeadItem", "pnlLineHead", "Item", 0, 0, tag="line-head"),
    label("lblHeadQty", "pnlLineHead", "Qty", 246, 0, w=50, h=17, tag="line-head", auto=False),
    label("lblHeadAmount", "pnlLineHead", "Amount", 302, 0, w=80, h=17, tag="line-head", auto=False),
    panel("pnlLines", "pnlBody", 18, 308, 404, 44, anchor_=TLR),
    ev(label("lnkAddItem", "pnlBody", "+ Add item", 18, 360, w=120, h=18, tag="link", auto=False), ("Click", "lnkAddItem_Click")),
    label("errLines", "pnlBody", "", 18, 384, tag="field-error"),
    panel("pnlWaitlist", "pnlBody", 18, 404, 404, 40, tag="callout", anchor_=TLR, visible=False),
    label("lblWaitlist", "pnlWaitlist", "", 10, 4, w=384, h=32, auto=False),
    panel("pnlTotal", "pnlBody", 18, 452, 404, 44, tag="total-row", anchor_=TLR),
    label("lblTotalCaption", "pnlTotal", "Total · 1 line", 0, 14, tag="total-caption"),
    label("lblTotal", "pnlTotal", "₱0.00", 204, 8, w=200, h=28, tag="total-value", auto=False, anchor_=TR),
]
for c in rs:
    if c["name"] in ("lblHeadQty", "lblHeadAmount", "lblTotal"): c["props"].append(("TextAlign", "System.Drawing.ContentAlignment.MiddleRight"))
    if c["name"] == "lblWaitlist": c["props"].append(("TextAlign", "System.Drawing.ContentAlignment.MiddleLeft"))
generate("Aperture_CRM.Forms.Panels", "RecordSalePanel", "SidePanelBase", r"Forms\Panels\RecordSalePanel.Designer.cs", rs,
         SELF + [("Name", Q("RecordSalePanel"))], kind="UserControl")

# ---------------- SalePanel (plan 5.6) ----------------
sp = [
    no_location(ev(button("btnVoid", "flpActions", "Void sale", 0, 0, 96, "danger", h=32), ("Click", "btnVoid_Click"))),
    no_location(ev(button("btnCustomer", "flpActions", "Open customer", 0, 0, 150, "ghost", h=32), ("Click", "btnCustomer_Click"))),
    panel("pnlVoided", "pnlBody", 18, 16, 404, 40, tag="callout", anchor_=TLR, visible=False),
    label("lblVoided", "pnlVoided", "", 10, 4, w=384, h=32, auto=False),
    panel("pnlInfo", "pnlBody", 18, 16, 404, 72, tag="kv", anchor_=TLR),
    label("lblSecItems", "pnlBody", "Items", 18, 104, tag="section-label"),
    C("dgvLines", "DataGridView", "pnlBody", ("AccessibleDescription", Q("No items on this receipt.")), ("Anchor", TLR),
      ("ColumnHeadersVisible", "false"), ("Location", P(18, 126)), ("Size", S(404, 150))),
    panel("pnlTotal", "pnlBody", 18, 284, 404, 44, tag="total-row", anchor_=TLR),
    label("lblTotalCaption", "pnlTotal", "Total", 0, 14, tag="total-caption"),
    label("lblTotal", "pnlTotal", "₱0.00", 204, 8, w=200, h=28, tag="total-value", auto=False, anchor_=TR),
    label("lblRecorded", "pnlBody", "", 18, 336, w=404, h=34, tag="hint", auto=False),
]
for c in sp:
    if c["name"] == "lblTotal": c["props"].append(("TextAlign", "System.Drawing.ContentAlignment.MiddleRight"))
    if c["name"] == "lblVoided": c["props"].append(("TextAlign", "System.Drawing.ContentAlignment.MiddleLeft"))
generate("Aperture_CRM.Forms.Panels", "SalePanel", "SidePanelBase", r"Forms\Panels\SalePanel.Designer.cs", sp,
         SELF + [("Name", Q("SalePanel"))], kind="UserControl")

# ---------------- VoidSaleDialog (plan 5.6) ----------------
vd = [
    label("lblReason", "pnlFields", "Reason", 24, 8, tag="field"),
    textbox("txtReason", "pnlFields", 28, 36, 464, multiline=True, h=54, maxlen=200),
    label("errReason", "pnlFields", "", 24, 98, tag="field-error"),
    label("lblHelp", "pnlFields", "Stock for these items is returned. This can't be undone.", 24, 118, w=472, h=17, tag="hint", auto=False),
]
generate("Aperture_CRM.Forms.Dialogs", "VoidSaleDialog", "DialogBase", r"Forms\Dialogs\VoidSaleDialog.Designer.cs", vd,
         SELF + [("ClientSize", S(520, 300)), ("btnSave.Text", Q("Void sale")), ("btnSave.Tag", Q("danger")), ("btnCancel.Text", Q("Keep sale")),
                 ("lblTitle.Text", Q("Void this sale?")), ("lblSubtitle.Text", Q("Sales are never edited. A mistake is voided and recorded again.")),
                 ("Name", Q("VoidSaleDialog"))])

# ---------------- SalesView (plan 5.6) ----------------
sv = [action("btnRecordSale", "Record sale", "primary", w=128, events=[("Click", "btnRecordSale_Click")])] + list_body(
    "pnlTools", "Search customer, OR number or item", ("cboPeriod", "Period", [("SelectionChangeCommitted", "cboPeriod_SelectionChangeCommitted")]),
    "Click a sale to see its items", "No sales match.", grid_events=[("CellClick", "dgvMain_CellClick"), ("KeyDown", "dgvMain_KeyDown")])
sv += [
    label("lblPayment", "pnlTools", "Payment", 610, 12, tag="field"),
    combo("cboPayment", "pnlTools", 680, 8, 140, events=[("SelectionChangeCommitted", "cboPayment_SelectionChangeCommitted")]),
    C("dtpFrom", "DateTimePicker", "pnlTools", ("CustomFormat", Q("MMM d, yyyy")), ("Format", SWF + "DateTimePickerFormat.Custom"),
      ("Location", P(420, 46)), ("Size", S(130, 25)), ("Visible", "false")),
    C("dtpTo", "DateTimePicker", "pnlTools", ("CustomFormat", Q("MMM d, yyyy")), ("Format", SWF + "DateTimePickerFormat.Custom"),
      ("Location", P(560, 46)), ("Size", S(130, 25)), ("Visible", "false")),
]
# one row: search, Period, Payment, then the count (fits the content area of a 1100 px window)
PLACE = {"txtSearch": (8, 8, 240), "lblFilter": (268, 12, None), "cboPeriod": (326, 8, 140), "lblPayment": (486, 12, None),
         "cboPayment": (552, 8, 130), "lblCount": (700, 12, 150)}
for c in sv:
    if c["name"] in PLACE:
        x, y, w = PLACE[c["name"]]
        c["props"] = [p if p[0] != "Location" else ("Location", P(x, y)) for p in c["props"]]
        if w: c["props"] = [p if p[0] != "Size" else ("Size", S(w, 25 if c["type"] != "Label" else 17)) for p in c["props"]]
    if c["name"] in ("dtpFrom", "dtpTo"): c["events"] = [("CloseUp", "dtpRange_CloseUp")]
generate("Aperture_CRM.Forms.Views", "SalesView", "ViewBase", r"Forms\Views\SalesView.Designer.cs", sv,
         VIEW_SELF + [("lblTitle.Text", Q("Sales")), ("lblSubtitle.Text", Q("One row per receipt, newest first")),
                      ("Name", Q("SalesView")), ("Size", S(1040, 600))], kind="UserControl")
