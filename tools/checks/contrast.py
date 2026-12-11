"""WCAG 2.x contrast ratios for the theme's color pairs (revision task 5.1, D3).
Usage: python tools/checks/contrast.py   -> one line per pair, exit 1 if any pair is under its minimum."""
import sys

def lum(hex_):
    h = hex_.lstrip('#')
    def ch(v):
        v = int(v, 16) / 255
        return v / 12.92 if v <= 0.04045 else ((v + 0.055) / 1.055) ** 2.4
    r, g, b = (ch(h[i:i + 2]) for i in (0, 2, 4))
    return 0.2126 * r + 0.7152 * g + 0.0722 * b

def ratio(a, b):
    la, lb = sorted((lum(a), lum(b)), reverse=True)
    return (la + 0.05) / (lb + 0.05)

PAGE, SURFACE = '#F2EFE9', '#FBFAF7'
TEXT, MUTED, LABEL = '#17120E', '#66625E', '#3A3532'
INPUT, AMBER_TEXT, FOCUS = '#8A857F', '#8A5A12', '#B07419'
ESPRESSO, AMBER, SELECTED, TILE, ERROR = '#1A1410', '#E8A33D', '#FDF6EC', '#E8E8E7', '#B42318'

# (what, foreground, background, D3 figure or WCAG minimum)
PAIRS = [
    ('text on Surface', TEXT, SURFACE, 17.5),
    ('text on Page', TEXT, PAGE, 7.0),
    ('muted on Page', MUTED, PAGE, 5.3),
    ('muted on Surface', MUTED, SURFACE, 4.5),
    ('muted on Selected row', MUTED, SELECTED, 4.5),
    ('label on Tile', LABEL, TILE, 4.5),
    ('input border on Page', INPUT, PAGE, 3.2),
    ('input border on Surface', INPUT, SURFACE, 3.0),
    ('amber text on Surface', AMBER_TEXT, SURFACE, 5.2),
    ('focus ring on Surface', FOCUS, SURFACE, 3.4),
    ('focus ring on Page', FOCUS, PAGE, 3.0),
    ('espresso on amber (primary button)', ESPRESSO, AMBER, 8.5),
    ('error text on Surface', ERROR, SURFACE, 4.5),
]

bad = 0
for what, fg, bg, need in PAIRS:
    r = ratio(fg, bg)
    ok = r >= need - 0.05   # D3 figures are rounded to one decimal
    bad += not ok
    print(f"{'PASS' if ok else 'FAIL'}  {what:<36} {fg} on {bg}  {r:5.2f}:1  (needs {need}:1)")
print(f"{len(PAIRS) - bad}/{len(PAIRS)} pairs pass")
sys.exit(1 if bad else 0)
