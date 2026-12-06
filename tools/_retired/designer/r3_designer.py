"""Revisions R3 designer file: the graph detail side panel (560 px; it holds a table). Where this comes from, the records counted
(a paged grid whose total equals the graph's number), what this suggests, and in the header Log retention action and Open full list."""
import os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from gen_designer import *

TLR = anchor("Top", "Left", "Right")
TR = anchor("Top", "Right")
SELF = [("AutoScaleDimensions", "new System.Drawing.SizeF(96F, 96F)"), ("AutoScaleMode", SWF + "AutoScaleMode.Dpi")]
W = 524   # 560 less the 18 px insets

gd = [
    button("btnLogAction", "flpActions", "Log retention action", 0, 0, 180, "secondary", h=32, events=[("Click", "btnLogAction_Click")]),
    button("btnFullList", "flpActions", "Open full list", 0, 0, 130, "ghost", h=32, events=[("Click", "btnFullList_Click")]),
    label("lblSecSource", "pnlBody", "Where this comes from", 18, 16, tag="section-label"),
    label("lblSource", "pnlBody", "", 18, 38, w=W, h=50, auto=False, anchor_=TLR),
    label("lblSecRecords", "pnlBody", "The records counted", 18, 100, tag="section-label"),
    label("lblCount", "pnlBody", "", 262, 98, w=280, h=20, tag="hint", auto=False, anchor_=TR),
    C("dgvRecords", "DataGridView", "pnlBody", ("AccessibleDescription", Q("No records behind this part of the graph.")),
      ("Anchor", TLR), ("Location", P(18, 124)), ("Size", S(W, 396)), events=[("CellClick", "dgvRecords_CellClick")]),
    flp("flpPager", "pnlBody", 18, 522, W, 44, "pager", anchor_=TLR),
    label("lblSecSuggest", "pnlBody", "What this suggests", 18, 580, tag="section-label"),
    label("lblInsight", "pnlBody", "", 18, 602, w=W, h=36, auto=False, anchor_=TLR),
    label("lblSuggestions", "pnlBody", "", 18, 644, w=W, h=60, tag="hint", auto=False, anchor_=TLR),
]
for c in gd:
    if c["name"] == "lblCount": c["props"].append(("TextAlign", "System.Drawing.ContentAlignment.MiddleRight"))
generate("Aperture_CRM.Forms.Panels", "GraphDetailPanel", "Aperture_CRM.Forms.Base.SidePanelBase", r"Forms\Panels\GraphDetailPanel.Designer.cs", gd,
         SELF + [("Name", Q("GraphDetailPanel")), ("Size", S(560, 640))], kind="UserControl")
