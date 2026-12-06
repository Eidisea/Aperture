"""Revisions R1 designer file: the Sync issues side panel (records saved offline that the server refused, and what still waits)."""
import os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from gen_designer import *

TLR = anchor("Top", "Left", "Right")
SELF = [("AutoScaleDimensions", "new System.Drawing.SizeF(96F, 96F)"), ("AutoScaleMode", SWF + "AutoScaleMode.Dpi")]

si = [
    label("lblSummary", "pnlBody", "", 18, 16, w=404, h=34, tag="hint", auto=False, anchor_=TLR),
    label("lblSecIssues", "pnlBody", "Needs your attention", 18, 60, tag="section-label"),
    C("dgvIssues", "DataGridView", "pnlBody", ("AccessibleDescription", Q("Nothing to fix. Every record the server checked went in.")),
      ("Anchor", TLR), ("Location", P(18, 84)), ("Size", S(404, 260)), events=[("CellClick", "dgvIssues_CellClick")]),
    label("lblSecWaiting", "pnlBody", "Waiting to upload", 18, 360, tag="section-label"),
    C("dgvWaiting", "DataGridView", "pnlBody", ("AccessibleDescription", Q("Nothing waiting. Everything saved offline is in the cloud.")),
      ("Anchor", TLR), ("Location", P(18, 384)), ("Size", S(404, 180))),
]
generate("Aperture_CRM.Forms.Panels", "SyncIssuesPanel", "Aperture_CRM.Forms.Base.SidePanelBase", r"Forms\Panels\SyncIssuesPanel.Designer.cs", si,
         SELF + [("Name", Q("SyncIssuesPanel"))], kind="UserControl")
