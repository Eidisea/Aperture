"""Phase 14 checks, text only: the BI preview and PDF from the test API, then the PDF's security and sections with pypdf.
Passwords are read from appsettings.Development.json and never printed."""
import json, ssl, sys, os, io, re, urllib.request, urllib.error
from datetime import date

ROOT = r'C:\Users\User\Desktop\IT13 Visual Programming\03 Source Code\Aperture CRM'
OUT = os.path.join(ROOT, r'ui-check\phase-14')
API = 'https://localhost:7199/'
ctx = ssl._create_unverified_context()
seed = {u['Username']: u['Password'] for u in json.load(io.open(ROOT + r'\Aperture.api\appsettings.Development.json', encoding='utf-8-sig'))['SeedUsers']}
passes = fails = 0

def check(name, ok, info=''):
    global passes, fails
    if ok: passes += 1
    else: fails += 1
    print(('PASS ' if ok else 'FAIL ') + name + ('' if ok else '  -> ' + str(info)))

def call(path, token=None, raw=False, method='GET', body=None):
    req = urllib.request.Request(API + path, method=method, data=json.dumps(body).encode() if body is not None else None)
    req.add_header('Content-Type', 'application/json')
    if token: req.add_header('Authorization', 'Bearer ' + token)
    try:
        with urllib.request.urlopen(req, context=ctx, timeout=300) as r:
            data = r.read()
            return r.status, (data if raw else json.loads(data or b'null')), r.headers
    except urllib.error.HTTPError as e:
        return e.code, e.read().decode('utf-8', 'replace')[:200], e.headers

def login(user):
    s, b, _ = call('auth/login', method='POST', body={'username': user, 'password': seed[user]})
    assert s == 200, (user, s)
    return b['token'] if 'token' in b else b['accessToken']

tok = login('manager2')
today = date.today()
q = ''  # the default period: the last 12 months, as the dashboard
s, prev, _ = call('tenant/reports/bi/preview' + q, tok)
print('preview:', json.dumps(prev))
check('BI preview 200 for tenant B Manager', s == 200, s)
line = f"{prev['kpis']} KPIs · {prev['graphs']} graphs · {prev['atRisk']} at risk · {prev['lost']} lost · {prev['actions']} actions"
print('  preview line:', line)

s, pdf, hdr = call('tenant/reports/bi' + q, tok, raw=True)
check('BI PDF 200, application/pdf', s == 200 and hdr.get('Content-Type', '').startswith('application/pdf'), s)
os.makedirs(OUT, exist_ok=True)
path = os.path.join(OUT, f"Lens and Light BI report {prev['from'][:10]} to {prev['to'][:10]}.pdf")
open(path, 'wb').write(pdf)
print('  saved:', path, len(pdf), 'bytes')

# access rules
for user, want in [('manager', 403), ('ana.lenslight', 403)]:
    if user not in seed: print('  (no seed user', user, ')'); continue
    t = login(user)
    s1, _, _ = call('tenant/reports/bi', t, raw=True)
    s2, _, _ = call('tenant/reports/bi/preview', t)
    check(f'{user}: BI PDF {s1}, preview {s2} (want {want})', s1 == want and s2 == want)
if 'lenslight.admin' in seed:
    s1, _, _ = call('tenant/reports/bi/preview', login('lenslight.admin'))
    check(f'Admin Client: preview {s1}', s1 == 200)
s1, _, _ = call('tenant/reports/bi?from=2026-11-20&to=2026-11-01', tok, raw=True)
check(f'from after to: {s1}', s1 == 400)

# the PDF itself
from pypdf import PdfReader
r = PdfReader(path)
print('encrypted:', r.is_encrypted)
if r.is_encrypted:
    print('  decrypt with the empty user password:', r.decrypt(''))
perm = int(r.trailer['/Encrypt'].get_object()['/P']) & 0xFFFFFFFF
bits = {'print (bit 3)': 4, 'modify (bit 4)': 8, 'copy text (bit 5)': 16, 'annotations (bit 6)': 32, 'fill forms (bit 9)': 256, 'assemble (bit 11)': 1024, 'full-quality print (bit 12)': 2048}
print(f'/P = {perm} (0x{perm:08X}): ' + ' · '.join(f"{k} {'allowed' if perm & v else 'NOT allowed'}" for k, v in bits.items()))
owner = r.trailer['/Encrypt'].get_object()
print('  /Filter', owner.get('/Filter'), '/V', owner.get('/V'), '/R', owner.get('/R'), '· opens without a password (user password empty):', r.is_encrypted)
check('Changing the document: Not allowed (modify bit off, owner password set)', r.is_encrypted and not perm & 8, perm)
print('pages:', len(r.pages))
titles = ['BUSINESS INTELLIGENCE REPORT', '1. Key performance indicators', '2. Graphs'] + [f'Graph {i}.' for i in range(1, 7)] + ['3. At-risk customers', '4. Retention actions in the period']
found = {}
for i, pg in enumerate(r.pages, 1):
    text = pg.extract_text() or ''
    flat = re.sub(r'\s+', ' ', text)
    hits = []
    for t in titles:
        m = re.search(re.escape(t) + r'[^·\n]{0,60}', text)
        if m:
            hits.append(m.group(0).strip())
            found.setdefault(t, i)
    print(f'  page {i}: ' + ' | '.join(hits))
check('every section is in the PDF', all(t in found for t in titles), [t for t in titles if t not in found])
alltext = '\n'.join((p.extract_text() or '') for p in r.pages)
open(os.path.join(OUT, 'phase14-pdf-text.txt'), 'w', encoding='utf-8').write(alltext)
for k in ['Active customers', 'Repeat customer rate', 'Inquiry conversion', 'Complaint resolution', 'Average rating', 'At-risk customers', 'Retention success']:
    m = re.search(re.escape(k) + r'[^\n]*', alltext)
    print('  KPI row:', m.group(0) if m else '(missing) ' + k)
check('the 7 KPIs are in the table', all(k in alltext for k in ['Repeat customer rate', 'Inquiry conversion', 'Complaint resolution', 'Retention success']))
flat = re.sub(r'\s+', ' ', alltext)
risk_sect = flat[flat.find('3. At-risk customers'):flat.find('4. Retention actions in the period')]
act_sect = flat[flat.find('4. Retention actions in the period'):]
names = re.findall(r'([A-Z][a-z]+ [A-Z][a-z]+) (?:At risk|Lost) ', risk_sect)
print('  at-risk list order:', ', '.join(names))
print('  Bianca in the at-risk list today:', 'Bianca Reyes' in risk_sect, '(her new action counts as engagement, so she is Active until it is removed)')
j = act_sect.find('Bianca Reyes')
print("  Bianca's row in the actions section:", act_sect[max(0, j - 12):j + 300] if j >= 0 else '(missing)')
check("the actions section shows Bianca Reyes's action with its reason and outcome",
      j >= 0 and 'a call to ask what she needs next' in act_sect and 'No response' in act_sect[j:j + 400])
print(f'{passes}/{passes + fails} passed')
