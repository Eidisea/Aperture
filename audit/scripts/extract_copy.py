"""Audit step F: list every visible string of the client (and the API texts it shows) in copy-inventory.csv.

Read-only. Sources:
  1. Designer files: .Text, .AccessibleDescription (the cue banner / placeholder) and .HeaderText assignments.
  2. Code-behind and the shared UI code (Views\\, Controllers\\, Themes\\, Models\\Rules\\, Models\\Formats.cs, Models\\GraphParts.cs,
     Services\\Offline\\Offline.cs, Services\\Lookups.cs, Services\\ApiClient.cs; before revision task 3.2 these were Forms\\ and
     Core\\): string literals on lines that put text on screen (Text =, ShowMessage, SetFieldError, ShowFieldError, SavedMessage,
     EmptyText, Placeholder, SetToolTip, ConfirmDialog, chart tips, Meaning/Context/Label fields of graph parts, ...).
  3. API messages that the client shows under a field or in a footer (FieldProblem / Problem / BadRequest / Conflict, and the
     validators' "return ...;" messages).
  4. The Dashboard texts the API sends (KPI definitions and the six graph notes), read from audit\\timings\\bi-summary-baseline.json
     and traced to their source line where the text is a constant.
Classification (class, verdict) is a first pass by rule; audit\\scripts\\copy_overrides.csv then sets the class and verdict of
the strings reviewed by hand (matched by text). Usage: python audit\\scripts\\extract_copy.py [output.csv]
(default output: audit\\copy-inventory.csv)
"""
import csv, json, os, re, sys

APP = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
CLIENT = os.path.join(APP, "Aperture")
API = os.path.join(APP, "Aperture.api")
OUT = os.path.abspath(sys.argv[1]) if len(sys.argv) > 1 else os.path.join(APP, "audit", "copy-inventory.csv")
OVERRIDES = os.path.join(APP, "audit", "scripts", "copy_overrides.csv")

LIT = re.compile(r'(\$@|@\$|\$|@)?"((?:[^"\\]|\\.)*)"')
DESIGNER = re.compile(r'this\.(\w+)\.(Text|AccessibleDescription|HeaderText)\s*=\s*"((?:[^"\\]|\\.)*)"')
FORM_TEXT = re.compile(r'^\s*this\.(Text)\s*=\s*"((?:[^"\\]|\\.)*)"')
SINKS = ("Text =", "Text=", "ShowMessage(", "SetFieldError(", "ShowFieldError(", "SavedMessage", "EmptyText", "Placeholder(",
         "SetToolTip(", "ConfirmDialog(", "ChartTip", "AccessibleDescription", "Meaning", "Context", "CountText", "Label =",
         "Caption", "Title", "Subtitle", "Hint", "Message", "Empty", "Status(", "Note(", "Chip(", "AddChip", "Badge",
         "Items.Add", "new[] {", "throw new ApiException", "Value =", "SetNavBadge", "Why", "Missing")
API_SINKS = ("FieldProblem(", "Problem(", "BadRequest(", "Conflict(", "NotFound(")
SKIP_TEXT = re.compile(r'^(tenant/|auth/|api/|https?:|[\w.]+\.(png|ttf|json|db|cs|pdf)$|[{}0#,.:;N/\\-]*$|yyyy|MMM|HH:|dd)', re.I)
IDENT = re.compile(r'^[A-Za-z_][A-Za-z0-9_.]*$')

NAMES = {
    "LoginForm": "Sign in", "MainShellForm": "Shell (sidebar and top bar)", "HomeView": "Home", "FollowUpsView": "Follow-ups",
    "CustomersView": "Customers", "SalesView": "Sales", "InteractionsView": "Interactions", "StockView": "Stock",
    "UsersView": "Users", "StoreSettingsView": "Store settings", "ListEditor": "Store settings (list tabs)",
    "ReportsView": "Reports", "DashboardView": "Dashboard", "RetentionView": "Retention", "RiskListView": "Retention: At risk",
    "ActionsListView": "Retention: Actions", "PlatformPlaceholderView": "Platform (Super Admin)",
    "ContactPanel": "Add/Edit contact panel", "CustomerPanel": "Customer panel", "NewContactBox": "+ Add contact box",
    "RecordSalePanel": "Record sale panel", "SalePanel": "Sale panel", "LogInteractionPanel": "Log interaction panel",
    "InteractionPanel": "Interaction panel", "ItemPanel": "Item panel", "AddItemPanel": "Add item panel",
    "UserPanel": "User panel", "CustomFieldPanel": "Custom field panel", "LogActionPanel": "Log action panel",
    "ActionPanel": "Action panel", "GraphDetailPanel": "Graph detail panel", "SyncIssuesPanel": "Sync issues panel",
    "ChangePasswordDialog": "Change password dialog", "ConfirmDialog": "Confirm dialog", "CountStockDialog": "Count stock dialog",
    "ListItemDialog": "List item dialog", "VoidSaleDialog": "Void sale dialog", "ViewBase": "Every list screen (shared)",
    "SidePanelBase": "Every side panel (shared)", "UiKit": "Shared (UiKit)", "Offline": "Shared (offline mode)",
    "OfflineStore": "Shared (offline mode)", "GraphParts": "Dashboard hover cards", "Lookups": "Shared (lookups)",
    "ApiClient": "Shared (connection messages)", "Program": "App start",
    # revision task 3.2: the screens' new class names keep their screen names, so the counts compare with the audit's
    "ManageCustomersView": "Customers", "RecordCustomerTransactionView": "Sales", "LogCustomerInteractionView": "Interactions",
    "ManageItemAvailabilityView": "Stock", "ManageUsersView": "Users", "ConfigureStoreSettingsView": "Store settings",
    "GeneratePdfReportView": "Reports", "ViewBiDashboardView": "Dashboard", "ManageRetentionActionsView": "Retention",
    # revision task 3.4: each controller's messages count under its screen
    "ManageCustomersController": "Customers", "RecordCustomerTransactionController": "Sales",
    "LogCustomerInteractionController": "Interactions", "ManageItemAvailabilityController": "Stock",
    "ManageUsersController": "Users", "ConfigureStoreSettingsController": "Store settings",
    "GeneratePdfReportController": "Reports", "ViewBiDashboardController": "Dashboard",
    "ManageRetentionActionsController": "Retention", "HomeController": "Home", "SessionController": "Sign in",
    "SyncController": "Shared (offline mode)", "FieldRules": "Shared (input rules)", "Formats": "Shared (formats)",
}

# revision task 3.3: UiKit was split into Themes\ and Views\Shared\Components\; both still count as "Shared (UiKit)"
UIKIT_PARTS = (os.sep + "Themes" + os.sep, os.sep + "Components" + os.sep)
UI_CODE_DIRS = (os.sep + "Views" + os.sep, os.sep + "Controllers" + os.sep, os.sep + "Themes" + os.sep, os.sep + "Rules" + os.sep)
UI_CODE_FILES = ("GraphParts.cs", "Formats.cs", "Offline.cs", "Lookups.cs", "ApiClient.cs", "Program.cs")

AI_TELLS = ["at a glance", "seamless", "effortless", "powerful", "helps you", "lets you", "so you can", "here's", "here you",
            "everything you need", "in one place", "quickly", "easily", "keep track", "stay on top", "simply", "just ",
            "make sure", "don't worry", "this screen", "this page", "this panel", "use this", "—", "you can ", "right away",
            "at any time", "with ease", "insight", "smart", "key "]


def rel(p):
    return os.path.relpath(p, APP)


def unescape(s):
    return s.replace('\\"', '"').replace("\\n", " / ").replace("\\\\", "\\").replace('""', '"')


def screen_of(path):
    stem = os.path.basename(path).split(".")[0]
    if stem not in NAMES and any(part in path for part in UIKIT_PARTS):
        return NAMES["UiKit"]
    return NAMES.get(stem, stem)


def words(t):
    return len(re.findall(r"[A-Za-z0-9₱%']+", t))


def first_class(text, control, kind):
    t = text.lower()
    if kind == "api-bi":
        return "Required by the prof"
    if kind == "hover":
        return "Required by the prof"
    if kind == "error":
        return "Helpful"
    if kind == "placeholder":
        return "Helpful"
    if words(text) <= 4 and not re.search(r"[.!?]$", text.strip()):
        return "Label"
    if any(k in t for k in AI_TELLS):
        return "Filler"
    if words(text) >= 18:
        return "Belongs in the docs"
    return "Helpful"


def first_verdict(cls, text, kind):
    if cls == "Label":
        return "Keep"
    if cls == "Helpful":
        return "Keep" if words(text) <= 18 else "Shorten"
    if cls == "Required by the prof":
        return "Keep (R3)" if kind == "hover" else "Keep, shorten or move (R3)"
    if cls == "Repeats the label":
        return "Remove"
    if cls == "Filler":
        return "Remove or rewrite"
    return "Move to the docs or an info icon"


rows, seen = [], set()


def add(screen, control, text, src, kind):
    text = unescape(text).strip()
    if not text or not re.search(r"[A-Za-z]", text) or SKIP_TEXT.match(text):
        return
    key = (screen, control, text, src)
    if key in seen:
        return
    seen.add(key)
    cls = first_class(text, control, kind)
    rows.append({"screen": screen, "control": control, "text": text, "length": len(text), "source file:line": src,
                 "class": cls, "verdict": first_verdict(cls, text, kind), "_kind": kind})


def scan_client():
    for root, _, files in os.walk(CLIENT):
        if any(x in root for x in ("\\bin", "\\obj", "\\Properties", "\\Fonts", "\\Assets")):
            continue
        for f in files:
            if not f.endswith(".cs"):
                continue
            path = os.path.join(root, f)
            screen = screen_of(path)
            with open(path, encoding="utf-8-sig") as fh:
                lines = fh.readlines()
            if f.endswith(".Designer.cs"):
                for i, line in enumerate(lines, 1):
                    m = DESIGNER.search(line)
                    if m:
                        ctrl, prop, text = m.groups()
                        kind = "placeholder" if prop == "AccessibleDescription" else "label"
                        add(screen, ctrl + (" (placeholder)" if kind == "placeholder" else " (column)" if prop == "HeaderText" else ""),
                            text, f"{rel(path)}:{i}", kind)
                    m = FORM_TEXT.search(line)
                    if m:
                        add(screen, "window title", m.group(2), f"{rel(path)}:{i}", "label")
                continue
            in_ui_code = any(d in path for d in UI_CODE_DIRS) or f in UI_CODE_FILES
            if not in_ui_code:
                continue
            in_controllers = os.sep + "Controllers" + os.sep in path
            for i, line in enumerate(lines, 1):
                s = line.strip()
                if s.startswith("//") or s.startswith("///") or s.startswith("[") or "Debug." in s or "Trace." in s:
                    continue
                code = s.split(" // ")[0]
                # a controller hands its texts to the view in rows, results and InputExceptions, so any prose literal counts
                prose = in_controllers and any(" " in m.group(2) and re.search(r"[A-Za-z]{2}", m.group(2)) for m in LIT.finditer(code))
                if not any(k in code for k in SINKS) and f != "GraphParts.cs" and not prose:
                    continue
                kind = "error" if ("FieldError" in code or "isError: true" in code or "Error" in code.split("(")[0]
                                   or "InputException(" in code) else \
                       "hover" if f == "GraphParts.cs" else "code"
                ctrl = re.search(r"(\w+)\.(Text|AccessibleDescription)\s*=", code)
                ctrl = ctrl.group(1) if ctrl else ("chart hover card" if f == "GraphParts.cs" else "runtime text")
                for m in LIT.finditer(code):
                    text = m.group(2)
                    if IDENT.match(text) and ctrl == "runtime text":
                        continue   # keys and names, not copy
                    if len(text) < 2:
                        continue
                    add(screen, ctrl, text, f"{rel(path)}:{i}", kind)


def scan_api_messages():
    for root, _, files in os.walk(os.path.join(API, "Endpoints")):
        for f in files:
            if not f.endswith(".cs") or f in ("BiInsights.cs", "DiagnosticsEndpoints.cs"):
                continue
            path = os.path.join(root, f)
            with open(path, encoding="utf-8-sig") as fh:
                for i, line in enumerate(fh, 1):
                    code = line.strip()
                    if code.startswith("//"):
                        continue
                    if any(k in code for k in API_SINKS) or (code.startswith("return") and re.search(r'"[^"]*[A-Za-z][^"]*\."', code)):
                        lits = [m.group(2) for m in LIT.finditer(code)]
                        for text in lits:
                            if IDENT.match(text) or len(text) < 6 or " " not in text:
                                continue
                            add("API messages shown in the client", f.replace(".cs", ""), text, f"{rel(path)}:{i}", "error")


def find_line(fragment, folders):
    frag = fragment[:40]
    for folder in folders:
        for root, _, files in os.walk(folder):
            if "\\bin" in root or "\\obj" in root:
                continue
            for f in files:
                if not f.endswith(".cs"):
                    continue
                p = os.path.join(root, f)
                with open(p, encoding="utf-8-sig") as fh:
                    for i, line in enumerate(fh, 1):
                        if frag in line:
                            return f"{rel(p)}:{i}"
    return "Aperture.api\\Endpoints\\Tenant\\BiInsights.cs (built at run time)"


def scan_bi():
    path = os.path.join(APP, "audit", "timings", "bi-summary-baseline.json")
    d = json.load(open(path, encoding="utf-8"))
    api = [os.path.join(API, "Endpoints"), os.path.join(APP, "Shared")]
    for k in d["kpis"]:
        add("Dashboard", f"KPI tile tooltip: {k['name']}", k["definition"], find_line(k["definition"], api), "api-bi")
    for n in d["graphs"]["notes"]:
        g = f"graph {n['number']}"
        add("Dashboard", f"{g} title", n["title"], find_line(n["title"], api), "label")
        add("Dashboard", f"{g} description (card)", n["description"], find_line(n["description"], api), "api-bi")
        add("Dashboard", f"{g} how to read (card)", n["howToRead"], find_line(n["howToRead"], api), "api-bi")
        add("Dashboard", f"{g} insight line (card)", "Insight · " + n["insight"], "Aperture.api\\Endpoints\\Tenant\\BiInsights.cs (built at run time)", "api-bi")
        for j, s in enumerate(n["suggestions"], 1):
            add("Graph detail panel", f"{g} suggestion {j}", s, "Aperture.api\\Endpoints\\Tenant\\BiInsights.cs (built at run time)", "api-bi")


def by_place(r):
    """Verdicts that follow from where a string sits (applied before the hand-review overrides)."""
    c = r["control"]
    if r["screen"] in ("ComponentGallery", "GalleryPanel"):
        r["class"], r["verdict"] = "Belongs in the docs", "Debug-only gallery (--gallery); not counted"
    elif "description (card)" in c or "how to read (card)" in c:
        r["verdict"] = "Move to the card's info icon / hover (R3 text kept)"
    elif "insight line" in c:
        r["verdict"] = "Keep as the card's one line; drop the 'Insight ·' prefix"
    elif "suggestion" in c:
        r["verdict"] = "Keep in the detail panel; vary the 'Consider ...' openings"
    elif "KPI tile tooltip" in c:
        r["verdict"] = "Keep; attach to the whole tile, not only its panel"
    elif r["screen"] == "Dashboard hover cards":
        r["verdict"] = "Keep (R3 hover card)"


def apply_overrides():
    if not os.path.exists(OVERRIDES):
        return 0
    n = 0
    with open(OVERRIDES, encoding="utf-8-sig") as fh:
        rules = list(csv.DictReader(fh))
    for r in rows:
        for o in rules:
            if o["match"] and o["match"] in r["text"] and (not o.get("screen") or o["screen"] == r["screen"]):
                r["class"], r["verdict"] = o["class"], o["verdict"]
                n += 1
                break
    return n


scan_client()
scan_api_messages()
scan_bi()
for r in rows:
    by_place(r)
changed = apply_overrides()
rows.sort(key=lambda r: (r["screen"], r["source file:line"]))
with open(OUT, "w", newline="", encoding="utf-8-sig") as fh:
    w = csv.DictWriter(fh, fieldnames=["screen", "control", "text", "length", "source file:line", "class", "verdict"], extrasaction="ignore")
    w.writeheader()
    w.writerows(rows)
print(f"{len(rows)} strings -> {rel(OUT)} ({changed} set by hand review)")
