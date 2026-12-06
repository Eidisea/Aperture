"""Lab 2 Phase 13 designer file: the BI dashboard (UI Guide S7, pattern P3); Revisions R3: the sketch layout and the card texts."""
import os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from gen_designer import *

TLR = anchor("Top", "Left", "Right")


def ev(c, *events):
    c["events"] = list(events)
    return c


KPIS = ["Active customers", "Repeat customer rate", "Inquiry conversion", "Complaint resolution", "Average rating",
        "At-risk customers", "Retention success"]
# the final six (Revisions R2); the API sends the same titles, the view sets them from it
TITLES = ["Are we keeping the customers we win?", "What are customers asking about?", "Where do we let customers down?",
          "Which retention actions work?", "Are complaints handled fast enough?", "How much customer value is at risk?"]

# Revisions R3 layout (the sketch): Graph 1 big on the top left over two rows and two columns, Graphs 2 and 3 stacked on its
# right, Graphs 4, 5 and 6 across the bottom (a taller row: those cards are narrow). Each card: title, what it shows and how to
# read it, the graph, the Insight line; Revisions R5 adds the chart-type pill at the top right.
CELLS = {1: (0, 0), 2: (2, 0), 3: (2, 1), 4: (0, 2), 5: (1, 2), 6: (2, 2)}

dv = [
    # top right: Export BI report; the period chips get their own row under the header (UI Guide S7)
    action("btnExport", "Export BI report", "secondary", w=150, events=[("Click", "btnExport_Click")]),
    # charts fill the rest (Fill before the Top rows: docked last); the view scrolls when the window is short
    C("tlpCharts", "TableLayoutPanel", "this", ("ColumnCount", "3"), ("Dock", DOCK["Fill"]), ("Location", P(20, 230)),
      ("RowCount", "3"), ("Size", S(1000, 870)),
      extra=["ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 33.33F));",
             "ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 33.33F));",
             "ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 33.34F));",
             "RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 30F));",
             "RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 30F));",
             "RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 40F));",
             "SetColumnSpan(this.pnlChart1, 2);",
             "SetRowSpan(this.pnlChart1, 2);"]),
]
for i, title in enumerate(TITLES, 1):
    w, h = (652, 568) if i == 1 else (320, 278)
    dv += [
        panel(f"pnlChart{i}", "tlpCharts", 0, 0, w, h, tag="card", dock="Fill", cell=CELLS[i],
              margin="new System.Windows.Forms.Padding(0, 0, 12, 12)"),
        # Revisions R5: the chart type, a small pill at the card's top right (over the title row, so it comes first: front-most)
        label(f"lblChart{i}Type", f"pnlChart{i}", "", w - 112, 12, w=100, h=20, tag="chart-type", auto=False, anchor_=anchor("Top", "Right")),
        C(f"plot{i}", "ScottPlot.WinForms.FormsPlot", f"pnlChart{i}", ("Dock", DOCK["Fill"]), ("Location", P(12, 82)), ("Size", S(w - 24, h - 152)),
          events=[("MouseClick", "plot_MouseClick"), ("MouseMove", "plot_MouseMove"), ("MouseLeave", "plot_MouseLeave")]),
        panel(f"pnlChart{i}Foot", f"pnlChart{i}", 12, h - 70, w - 24, 58, dock="Bottom"),
        label(f"lblChart{i}Insight", f"pnlChart{i}Foot", "", 0, 6, w=w - 24, h=52, tag="insight", auto=False),
        label(f"lblChart{i}Desc", f"pnlChart{i}", "", 12, 36, w=w - 24, h=46, tag="hint", auto=False),
        label(f"lblChart{i}Title", f"pnlChart{i}", title, 12, 12, w=w - 24, h=24, tag="card-title", auto=False),
    ]
    for c in dv[-4:]:
        if c["name"] == f"lblChart{i}Insight": c["props"].insert(0, ("Dock", DOCK["Fill"]))
        if c["name"] in (f"lblChart{i}Desc", f"lblChart{i}Title"):
            c["props"].insert(0, ("Dock", DOCK["Top"]))
            c["props"].append(("AutoEllipsis", "true"))
dv += [
    C("tlpKpis", "TableLayoutPanel", "this", ("ColumnCount", "7"), ("Dock", DOCK["Top"]), ("Location", P(20, 128)),
      ("RowCount", "1"), ("Size", S(1000, 96)),
      extra=[f"ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, {100 / 7:.2f}F));" for _ in KPIS]
            + ["RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100F));"]),
]
for i, name in enumerate(KPIS, 1):
    dv += [
        panel(f"pnlKpi{i}", "tlpKpis", 0, 0, 136, 84, tag="kpi", dock="Fill", cell=(i - 1, 0),
              margin="new System.Windows.Forms.Padding(0, 0, 10, 12)"),
        label(f"lblKpi{i}Caption", f"pnlKpi{i}", name, 12, 10, w=118, h=17, auto=False, anchor_=TLR),
        label(f"lblKpi{i}Value", f"pnlKpi{i}", "—", 12, 30, w=118, h=30, auto=False),
        label(f"lblKpi{i}Change", f"pnlKpi{i}", "", 12, 62, w=118, h=17, tag="hint", auto=False, anchor_=TLR),
    ]
dv += [
    panel("pnlCustom", "this", 20, 76, 1000, 40, dock="Top", visible=False),
    label("lblFrom", "pnlCustom", "From", 8, 12, tag="field"),
    C("dtpFrom", "DateTimePicker", "pnlCustom", ("CustomFormat", Q("MMM d, yyyy")), ("Format", SWF + "DateTimePickerFormat.Custom"),
      ("Location", P(56, 8)), ("Size", S(140, 25)), events=[("CloseUp", "dtpRange_CloseUp")]),
    label("lblTo", "pnlCustom", "To", 214, 12, tag="field"),
    C("dtpTo", "DateTimePicker", "pnlCustom", ("CustomFormat", Q("MMM d, yyyy")), ("Format", SWF + "DateTimePickerFormat.Custom"),
      ("Location", P(242, 8)), ("Size", S(140, 25)), events=[("CloseUp", "dtpRange_CloseUp")]),
    label("lblLoading", "pnlCustom", "", 400, 12, w=400, h=17, tag="hint", auto=False),
    # the period row: chips on the left, what the changes compare with on the right (docked last: sits right under the header)
    panel("pnlPeriod", "this", 20, 76, 1000, 46, dock="Top"),
    label("lblCompare", "pnlPeriod", "", 760, 0, w=240, h=40, tag="hint", auto=False),
    C("flpPeriod", "FlowLayoutPanel", "pnlPeriod", ("Location", P(0, 2)), ("Size", S(620, 38)), ("Tag", Q("chips")), ("WrapContents", "false")),
]
for c in dv:
    if c["name"] == "lblCompare": c["props"] = [("Dock", DOCK["Right"]), ("TextAlign", "System.Drawing.ContentAlignment.MiddleRight")] + c["props"]
    if c["name"].startswith("lblKpi") and (c["name"].endswith("Caption") or c["name"].endswith("Change")): c["props"].append(("AutoEllipsis", "true"))
generate("Aperture_CRM.Forms.Views", "DashboardView", "ViewBase", r"Forms\Views\DashboardView.Designer.cs", dv,
         VIEW_SELF + [("lblTitle.Text", Q("Dashboard")), ("lblSubtitle.Text", Q("")), ("Name", Q("DashboardView")), ("Size", S(1100, 640))],
         kind="UserControl")
