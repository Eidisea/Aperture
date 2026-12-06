"""Emits plain WinForms .Designer.cs files from compact specs (File 1 of the UI Guide: no colors, fonts or padding)."""
import os

ROOT = r"C:\Users\User\Desktop\IT13 Visual Programming\03 Source Code\Aperture CRM\Aperture"
SWF = "System.Windows.Forms."
INIT = {"DataGridView", "NumericUpDown"}


def P(x, y): return f"new System.Drawing.Point({x}, {y})"
def S(w, h): return f"new System.Drawing.Size({w}, {h})"
def Q(s): return '"' + s.replace("\\", "\\\\").replace('"', '\\"') + '"'
DOCK = {k: SWF + "DockStyle." + k for k in ["Top", "Bottom", "Left", "Right", "Fill", "None"]}


def anchor(*parts):
    parts = [SWF + "AnchorStyles." + p for p in parts]
    if len(parts) == 1: return parts[0]
    expr = parts[0]
    for p in parts[1:]: expr = f"({expr} | {p})"
    return f"(({SWF}AnchorStyles){expr})"


def generate(ns, cls, base, file, controls, self_props, kind="Form"):
    """controls: list of dicts {name, type, parent ('this' or name), props: [(prop, code)], events: [(event, handler)], extra: [lines]}"""
    lines = []
    w = lines.append
    w(f"namespace {ns}")
    w("{")
    w(f"    partial class {cls}")
    w("    {")
    if base in ("Form", "UserControl"):
        w("        private System.ComponentModel.IContainer components = null;")
        w("")
        w("        protected override void Dispose(bool disposing)")
        w("        {")
        w("            if (disposing && (components != null))")
        w("            {")
        w("                components.Dispose();")
        w("            }")
        w("            base.Dispose(disposing);")
        w("        }")
        w("")
    w("        #region " + ("Windows Form Designer generated code" if kind == "Form" else "Component Designer generated code"))
    w("")
    w("        private void InitializeComponent()")
    w("        {")
    for c in controls:
        t = c["type"]
        full = t if "." in t else SWF + t
        w(f"            this.{c['name']} = new {full}();")
    containers = [c for c in controls if any(x["parent"] == c["name"] for x in controls)]
    for c in controls:
        if c["type"] in INIT: w(f"            ((System.ComponentModel.ISupportInitialize)(this.{c['name']})).BeginInit();")
    for c in containers: w(f"            this.{c['name']}.SuspendLayout();")
    w("            this.SuspendLayout();")
    for c in controls:
        w("            // ")
        w(f"            // {c['name']}")
        w("            // ")
        for child in [x for x in controls if x["parent"] == c["name"]]:
            if c["type"] == "TableLayoutPanel" and "cell" in child:
                col, row = child["cell"]
                w(f"            this.{c['name']}.Controls.Add(this.{child['name']}, {col}, {row});")
            else:
                w(f"            this.{c['name']}.Controls.Add(this.{child['name']});")
        for line in c.get("extra", []): w(f"            this.{c['name']}.{line}")
        props = list(c.get("props", []))
        if not any(p == "Name" for p, _ in props): props.append(("Name", Q(c["name"])))
        for p, v in props: w(f"            this.{c['name']}.{p} = {v};")
        for ev, handler in c.get("events", []):
            evtype = {"KeyDown": "System.Windows.Forms.KeyEventHandler", "CellDoubleClick": "System.Windows.Forms.DataGridViewCellEventHandler", "CellClick": "System.Windows.Forms.DataGridViewCellEventHandler", "MouseClick": "System.Windows.Forms.MouseEventHandler", "MouseMove": "System.Windows.Forms.MouseEventHandler"}.get(ev, "System.EventHandler")
            w(f"            this.{c['name']}.{ev} += new {evtype}(this.{handler});")
    w("            // ")
    w(f"            // {cls}")
    w("            // ")
    for p, v in self_props: w(f"            this.{p} = {v};")
    for c in [x for x in controls if x["parent"] == "this"]: w(f"            this.Controls.Add(this.{c['name']});")
    # inherited containers (e.g. flpActions, pnlFields) get their children here
    declared = {c["name"] for c in controls}
    for parent in sorted({c["parent"] for c in controls if c["parent"] not in declared and c["parent"] != "this"}):
        for child in [x for x in controls if x["parent"] == parent]:
            w(f"            this.{parent}.Controls.Add(this.{child['name']});")
    for c in controls:
        if c["type"] in INIT: w(f"            ((System.ComponentModel.ISupportInitialize)(this.{c['name']})).EndInit();")
    for c in containers:
        w(f"            this.{c['name']}.ResumeLayout(false);")
        if c["type"] in ("Panel", "FlowLayoutPanel", "TabPage"): w(f"            this.{c['name']}.PerformLayout();")
    w("            this.ResumeLayout(false);")
    w("            this.PerformLayout();")
    w("        }")
    w("")
    w("        #endregion")
    w("")
    for c in controls:
        t = c["type"]
        full = t if "." in t else SWF + t
        w(f"        private {full} {c['name']};")
    w("    }")
    w("}")
    path = os.path.join(ROOT, file)
    os.makedirs(os.path.dirname(path), exist_ok=True)
    with open(path, "w", encoding="utf-8") as f: f.write("\n".join(lines) + "\n")
    print("wrote", file)


# ---------------- shared builders ----------------
def C(name, type_, parent, *props, events=(), cell=None, extra=()):
    d = {"name": name, "type": type_, "parent": parent, "props": list(props), "events": list(events), "extra": list(extra)}
    if cell is not None: d["cell"] = cell
    return d

def label(name, parent, text, x, y, w=None, h=17, tag=None, auto=True, anchor_=None):
    props = []
    if anchor_: props.append(("Anchor", anchor_))
    if auto and w is None: props.append(("AutoSize", "true"))
    props += [("Location", P(x, y)), ("Size", S(w or max(20, len(text) * 7), h))]
    if tag: props.append(("Tag", Q(tag)))
    props.append(("Text", Q(text)))
    return C(name, "Label", parent, *props)

def textbox(name, parent, x, y, w, placeholder=None, multiline=False, h=25, maxlen=None, anchor_=None, tag=None, events=()):
    props = []
    if placeholder: props.append(("AccessibleDescription", Q(placeholder)))
    if anchor_: props.append(("Anchor", anchor_))
    props.append(("Location", P(x, y)))
    if maxlen: props.append(("MaxLength", str(maxlen)))
    if multiline: props.append(("Multiline", "true"))
    props.append(("Size", S(w, h)))
    if tag: props.append(("Tag", Q(tag)))
    return C(name, "TextBox", parent, *props, events=events)

def combo(name, parent, x, y, w, tag=None, dropdownlist=True, placeholder=None, anchor_=None, events=()):
    props = []
    if placeholder: props.append(("AccessibleDescription", Q(placeholder)))
    if anchor_: props.append(("Anchor", anchor_))
    if dropdownlist and tag != "picker": props.append(("DropDownStyle", SWF + "ComboBoxStyle.DropDownList"))
    props += [("Location", P(x, y)), ("Size", S(w, 25))]
    if tag: props.append(("Tag", Q(tag)))
    return C(name, "ComboBox", parent, *props, events=events)

def button(name, parent, text, x, y, w, tag, h=34, anchor_=None, events=(), dock=None):
    props = []
    if anchor_: props.append(("Anchor", anchor_))
    if dock: props.append(("Dock", DOCK[dock]))
    props += [("Location", P(x, y)), ("Size", S(w, h)), ("Tag", Q(tag)), ("Text", Q(text))]
    return C(name, "Button", parent, *props, events=events)

def action(name, text, tag, w=140, events=()):
    """A button in the inherited actions area (flpActions flows right to left)."""
    return C(name, "Button", "flpActions", ("Size", S(w, 36)), ("Tag", Q(tag)), ("Text", Q(text)), events=events)

def flp(name, parent, x, y, w, h, tag, dock=None, anchor_=None):
    props = []
    if anchor_: props.append(("Anchor", anchor_))
    if dock: props.append(("Dock", DOCK[dock]))
    props += [("Location", P(x, y)), ("Size", S(w, h)), ("Tag", Q(tag))]
    return C(name, "FlowLayoutPanel", parent, *props)

def panel(name, parent, x, y, w, h, tag=None, dock=None, anchor_=None, visible=True, cell=None, margin=None):
    props = []
    if anchor_: props.append(("Anchor", anchor_))
    if dock: props.append(("Dock", DOCK[dock]))
    props += [("Location", P(x, y)), ("Size", S(w, h))]
    if margin: props.append(("Margin", margin))
    if tag: props.append(("Tag", Q(tag)))
    if not visible: props.append(("Visible", "false"))
    return C(name, "Panel", parent, *props, cell=cell)

def grid(name, parent, empty_text, events=()):
    return C(name, "DataGridView", parent, ("AccessibleDescription", Q(empty_text)), ("Dock", DOCK["Fill"]),
             ("Location", P(12, 12)), ("Size", S(600, 300)), events=events)

def list_body(prefix_tools, search_placeholder, filter_combo, hint, empty_text, grid_events=()):
    """P1 list body: pnlTools (search, filter, count, hint), flpFilters, pnlGrid card (grid + pager)."""
    ctrls = [
        panel("pnlGrid", "this", 20, 186, 860, 394, tag="card", dock="Fill"),
        grid("dgvMain", "pnlGrid", empty_text, events=grid_events),
        flp("flpPager", "pnlGrid", 12, 340, 836, 44, "pager", dock="Bottom"),
        flp("flpFilters", "this", 20, 148, 860, 34, "filter-chips", dock="Top"),
        panel("pnlTools", "this", 20, 76, 860, 46, dock="Top"),
        textbox("txtSearch", "pnlTools", 8, 8, 300, placeholder=search_placeholder, tag="search"),
    ]
    if filter_combo:
        name, text, events = filter_combo
        ctrls += [label("lblFilter", "pnlTools", text, 336, 12, tag="field"),
                  combo(name, "pnlTools", 420, 8, 170, events=events)]
    ctrls += [label("lblCount", "pnlTools", "", 610 if filter_combo else 330, 12, w=180, auto=False, tag="subtitle"),
              label("lblHint", "flpPager", hint, 0, 0, tag="hint")]   # the hint sits in the grid footer, next to the page info
    return ctrls

VIEW_SELF = [("AutoScaleDimensions", "new System.Drawing.SizeF(96F, 96F)"), ("AutoScaleMode", SWF + "AutoScaleMode.Dpi")]
