"""Phase 2 designer files (File 1: plain controls, roles in Tag; no colors, fonts or padding)."""
import os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from gen_designer import *

TR = anchor("Top", "Right")
TLR = anchor("Top", "Left", "Right")
BR = anchor("Bottom", "Right")
UC_SELF = [("AutoScaleDimensions", "new System.Drawing.SizeF(96F, 96F)"), ("AutoScaleMode", SWF + "AutoScaleMode.Dpi")]

# ---------------- SidePanelBase: header (title, pill, subtitle, close, actions), scrolling body, footer ----------------
side = [
    panel("pnlBody", "this", 0, 108, 440, 476, tag="panel-body", dock="Fill"),
    panel("pnlFooter", "this", 0, 584, 440, 56, tag="panel-footer", dock="Bottom"),
    label("lblKeys", "pnlFooter", "[Enter] saves · [Esc] closes", 18, 18, tag="hint"),
    label("lblMessage", "pnlFooter", "", 196, 19, tag="message"),
    button("btnAnother", "pnlFooter", "Record another", 278, 11, 144, "secondary", anchor_=BR, events=[("Click", "btnAnother_Click")]),
    button("btnCancel", "pnlFooter", "Cancel", 232, 11, 88, "ghost", anchor_=BR, events=[("Click", "btnCancel_Click")]),
    button("btnSave", "pnlFooter", "Save", 326, 11, 96, "primary", anchor_=BR, events=[("Click", "btnSave_Click")]),
    panel("pnlHeader", "this", 0, 0, 440, 108, tag="panel-header", dock="Top"),
    label("lblAvatar", "pnlHeader", "", 18, 14, w=36, h=36, tag="avatar", auto=False),
    label("lblTitle", "pnlHeader", "Title", 18, 16, tag="title"),
    label("lblStatus", "pnlHeader", "", 80, 19, w=60, h=20, tag="status-pill", auto=False),
    # Lab 2: a second pill after the first (the customer's segment next to Contact/Customer)
    label("lblStatus2", "pnlHeader", "", 146, 19, w=60, h=20, tag="status-pill", auto=False),
    label("lblSubtitle", "pnlHeader", "Subtitle", 18, 42, tag="subtitle"),
    button("btnClose", "pnlHeader", "✕", 396, 12, 28, "close", h=28, anchor_=TR, events=[("Click", "btnClose_Click")]),
    C("flpActions", "FlowLayoutPanel", "pnlHeader", ("Anchor", TLR), ("Location", P(18, 66)), ("Size", S(404, 36)),
      ("WrapContents", "false")),
]
for c in side:
    if c["name"] == "btnAnother": c["props"].append(("Visible", "false"))
    if c["name"] == "lblMessage": c["props"].append(("Visible", "false"))
    if c["name"] == "lblAvatar": c["props"].append(("Visible", "false"))
    if c["name"] == "pnlBody": c["props"].append(("AutoScroll", "true"))
generate("Aperture_CRM.Forms.Base", "SidePanelBase", "UserControl", r"Forms\Base\SidePanelBase.Designer.cs", side,
         UC_SELF + [("Name", Q("SidePanelBase")), ("Size", S(440, 640)), ("Tag", Q("sidepanel"))], kind="UserControl")

# protected fields, so a derived panel can fill the body and the actions
path = os.path.join(ROOT, r"Forms\Base\SidePanelBase.Designer.cs")
txt = open(path, encoding="utf-8").read().replace("        private System.Windows.Forms.", "        protected System.Windows.Forms.")
open(path, "w", encoding="utf-8").write(txt)

# ---------------- ComponentGallery (Debug builds only): one of each Phase 2 component ----------------
g = [
    panel("pnlStage", "this", 0, 0, 1040, 680, dock="Fill"),
    label("lblTitle", "pnlStage", "Component gallery", 20, 12, tag="title"),
    label("lblSubtitle", "pnlStage", "Debug builds only · one of each shared component (Phase 2)", 20, 40, tag="subtitle"),
    button("btnOpenPanel", "pnlStage", "Open side panel", 870, 14, 150, "primary", anchor_=TR, events=[("Click", "btnOpenPanel_Click")]),
    panel("pnlBigNums", "pnlStage", 20, 72, 1000, 80, tag="bignums", anchor_=TLR),
    panel("pnlKpiCustomers", "pnlStage", 20, 164, 190, 64, tag="kpi"),
    label("lblKpiCustomersCaption", "pnlKpiCustomers", "Customers", 14, 10),
    label("lblKpiCustomersValue", "pnlKpiCustomers", "45", 14, 28),
    panel("pnlKpiComplaints", "pnlStage", 222, 164, 190, 64, tag="kpi"),
    label("lblKpiComplaintsCaption", "pnlKpiComplaints", "Open complaints", 14, 10),
    label("lblKpiComplaintsValue", "pnlKpiComplaints", "6", 14, 28),
    panel("pnlKpiSales", "pnlStage", 424, 164, 196, 64, tag="kpi"),
    label("lblKpiSalesCaption", "pnlKpiSales", "Sales this month", 14, 10),
    label("lblKpiSalesValue", "pnlKpiSales", "₱486,120.00", 14, 28),
    panel("pnlGrid", "pnlStage", 20, 240, 600, 250, tag="card"),
    grid("dgvSample", "pnlGrid", "No one matches. Check the spelling or add them as a contact."),
    panel("pnlTimelineCard", "pnlStage", 20, 502, 600, 158, tag="card"),
    label("lblSecHistory", "pnlTimelineCard", "History", 16, 12, tag="section-label"),
    panel("pnlTimeline", "pnlTimelineCard", 16, 34, 568, 109, tag="timeline"),
    panel("pnlFields", "pnlStage", 640, 164, 380, 496, tag="card"),
    label("lblSecFields", "pnlFields", "Details", 16, 14, tag="section-label"),
    label("lblCustomer", "pnlFields", "Customer", 16, 38, tag="field"),
    combo("cboCustomer", "pnlFields", 16, 58, 348, tag="picker", placeholder="Search name or mobile"),
    label("lblPayment", "pnlFields", "Payment", 16, 98, tag="field"),
    flp("flpPayment", "pnlFields", 16, 118, 348, 36, "chips"),
    label("lblMobile", "pnlFields", "Mobile number", 16, 162, tag="field"),
    textbox("txtMobile", "pnlFields", 24, 186, 332, placeholder="0917 555 0142"),
    label("errMobile", "pnlFields", "", 16, 212, tag="field-error"),
    label("lblSecPills", "pnlFields", "Status pills · plan section 6", 16, 242, tag="section-label"),
    C("flpPills", "FlowLayoutPanel", "pnlFields", ("Location", P(16, 264)), ("Size", S(348, 220))),
]
generate("Aperture_CRM.Forms.Debug", "ComponentGallery", "Form", r"Forms\Debug\ComponentGallery.Designer.cs", g,
         UC_SELF + [("ClientSize", S(1040, 680)), ("Name", Q("ComponentGallery")),
                    ("StartPosition", SWF + "FormStartPosition.CenterScreen"), ("Text", Q("Aperture CRM · Component gallery"))])

# ---------------- GalleryPanel: a side panel with header pill, actions, chips, picker, error and timeline ----------------
gp = [
    button("btnRecordSale", "flpActions", "Record sale", 0, 0, 112, "primary"),
    button("btnLogInteraction", "flpActions", "Log interaction", 0, 0, 128, "secondary"),
    button("btnEdit", "flpActions", "Edit", 0, 0, 60, "ghost"),
    label("lblSecDetails", "pnlBody", "Details", 18, 14, tag="section-label"),
    label("lblPCustomer", "pnlBody", "Customer", 18, 38, tag="field"),
    combo("cboPCustomer", "pnlBody", 18, 58, 404, tag="picker", placeholder="Search name or mobile"),
    label("lblPriority", "pnlBody", "Priority", 18, 98, tag="field"),
    flp("flpPriority", "pnlBody", 18, 118, 404, 36, "chips"),
    label("lblDetails", "pnlBody", "Details", 18, 160, tag="field"),
    textbox("txtDetails", "pnlBody", 22, 184, 396, multiline=True, h=46, placeholder="What went wrong"),
    label("errDetails", "pnlBody", "", 18, 238, tag="field-error"),
    label("lblSecHistory", "pnlBody", "History", 18, 266, tag="section-label"),
    flp("flpHistory", "pnlBody", 18, 288, 404, 36, "chips"),
    panel("pnlHistory", "pnlBody", 18, 328, 404, 163, tag="timeline"),
]
for c in gp:
    if c["name"].startswith("btn") and c["parent"] == "flpActions":
        c["props"] = [p for p in c["props"] if p[0] != "Location"]
generate("Aperture_CRM.Forms.Debug", "GalleryPanel", "SidePanelBase", r"Forms\Debug\GalleryPanel.Designer.cs", gp,
         UC_SELF + [("Name", Q("GalleryPanel"))], kind="UserControl")
