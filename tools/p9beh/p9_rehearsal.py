r"""Revision phase 9 (copy of tools\p15shot\p15_rehearsal.py, output to ui-check\revisions-2\phase-9): LAB-REQUIREMENTS 4.5 rehearsal on tenant B, through the API. Text only.
  python p15_rehearsal.py checks   -> the read-only checks
  python p15_rehearsal.py demo     -> the demo steps that change data (log action, record outcome, export, optional multiplier)
Passwords come from appsettings.Development.json and are never printed."""
import json, ssl, sys, os, io, re, urllib.request, urllib.error, urllib.parse
from datetime import date, timedelta

ROOT = r'C:\Users\User\Desktop\IT13 Visual Programming\03 Source Code\Aperture CRM'
OUT = os.path.join(ROOT, r'ui-check\revisions-2\phase-9')
os.makedirs(OUT, exist_ok=True)
ctx = ssl._create_unverified_context()
seed = {u['Username']: u['Password'] for u in json.load(io.open(ROOT + r'\Aperture.api\appsettings.Development.json', encoding='utf-8-sig'))['SeedUsers']}
passes = fails = 0

def check(name, ok, info=''):
    global passes, fails
    passes += bool(ok); fails += (not ok)
    print(('PASS ' if ok else 'FAIL ') + name + ('' if ok else '  -> ' + str(info)))

def call(path, token=None, method='GET', body=None, raw=False):
    req = urllib.request.Request('https://localhost:7199/' + path, method=method, data=json.dumps(body).encode() if body is not None else None)
    req.add_header('Content-Type', 'application/json')
    if token: req.add_header('Authorization', 'Bearer ' + token)
    try:
        with urllib.request.urlopen(req, context=ctx, timeout=300) as r:
            d = r.read()
            return r.status, (d if raw else json.loads(d or b'null'))
    except urllib.error.HTTPError as e:
        return e.code, e.read().decode('utf-8', 'replace')[:300]

def login(user):
    s, b = call('auth/login', method='POST', body={'username': user, 'password': seed[user]})
    assert s == 200, (user, s)
    return b.get('token') or b.get('accessToken')

def kpi(summary, name):
    return next(k for k in summary['kpis'] if k['name'] == name)

mgr = login('manager2')
mode = sys.argv[1] if len(sys.argv) > 1 else 'checks'

if mode == 'checks':
    # 1. 7 KPIs and exactly 6 graphs from 200+ records
    s, bi = call('tenant/bi/summary', mgr)
    g = bi['graphs']
    totals = {}
    for name, path in [('customers', 'tenant/customers?size=1&includeInactive=true'), ('interactions', 'tenant/interactions?size=1'), ('sales', 'tenant/sales?size=1')]:
        totals[name] = call(path, mgr)[1]['total']
    records = sum(totals.values())
    graphs = [g['returningVsNew'], g['inquiryTopics'], g['complaintTypes'], g['retentionOutcomes'], g['resolutionSpeed'], g['valueAtRisk']]  # the R2 graph set
    check(f"7 KPIs and exactly 6 graphs from 200+ records: {len(bi['kpis'])} KPIs, {len(g['titles'])} graphs, "
          f"{records} records ({totals['customers']} customers, {totals['interactions']} interactions, {totals['sales']} sales)",
          len(bi['kpis']) == 7 and len(g['titles']) == 6 and all(len(x) > 0 for x in graphs) and records >= 200)
    for k in bi['kpis']:
        print(f"   {k['name']}: {k['value']} [{k['numerator']}/{k['denominator']}]  previous {k['previous']}")
    # 2. every graph titled with its question
    check('every graph titled with its question: ' + ' / '.join(g['titles']), all(t.endswith('?') for t in g['titles']))
    # 3. at-risk list with reasons, sorted by lifetime value
    s, risk = call('tenant/risk?segment=Both&size=100', mgr)
    items = risk['items']
    ltv = [i['lifetimeValue'] for i in items]
    check(f"at-risk list with reasons, sorted by lifetime value: {len(items)} customers ({risk['counts']['atRisk']} at risk, {risk['counts']['lost']} lost), "
          f"every row has a reason, highest first", ltv == sorted(ltv, reverse=True) and all(i['reasons'] for i in items))
    for i in items[:5]:
        print(f"   {i['customerName']} · {i['segment']} · PHP {i['lifetimeValue']:,.2f} · {i['reasons']}")
    # 4. Paolo and Bianca
    def one(name):
        return call('tenant/risk?q=' + urllib.parse.quote(name), mgr)[1]['items'][0]
    p, b = one('Paolo Navarro'), one('Bianca Reyes')
    print(f"   Paolo Navarro: {p['segment']} · {p['daysSinceLast']} days since last sale · cycle {p['expectedCycleDays']} ({p['cycleSource']}) · {p['receipts']} receipts · reasons {p['reasons']}")
    print(f"   Bianca Reyes: {b['segment']} · {b['daysSinceLast']} days since last sale · cycle {b['expectedCycleDays']} ({b['cycleSource']}) · {b['receipts']} receipts · reasons {b['reasons']}")
    check(f"Paolo Navarro (~700-day cycle) not flagged at {p['daysSinceLast']} days; Bianca Reyes (~40-day cycle) flagged at {b['daysSinceLast']} days",
          p['segment'] == 'Active' and 600 <= p['expectedCycleDays'] <= 800 and b['segment'] == 'At risk' and 35 <= b['expectedCycleDays'] <= 45)
    # 5. an action without a justification is blocked
    s, types = call('tenant/retention/action-types', mgr)
    types = types['items'] if isinstance(types, dict) else types
    s, people = call('tenant/retention/assignees', mgr)
    people = people['items'] if isinstance(people, dict) else people
    ana = next(x for x in people if 'Ana' in (x.get('fullName') or ''))
    base = {'customerId': b['customerId'], 'actionTypeId': types[0]['actionTypeId'], 'insightSource': 'Graph 6',
            'assignedToUserId': (ana.get('id') or ana.get('userId')), 'dueDate': (date.today() + timedelta(days=5)).isoformat()}
    s1, r1 = call('tenant/retention/actions', mgr, 'POST', dict(base, justification=''))
    s2, r2 = call('tenant/retention/actions', mgr, 'POST', dict(base, justification='Call her.'))
    s, still = call(f"tenant/retention/actions?customerId={b['customerId']}&status=Pending", mgr)
    check(f"an action without a justification is blocked: empty -> {s1}, 'Call her.' -> {s2}; Bianca's pending actions: {still['total']}",
          s1 == 400 and s2 == 400 and still['total'] == 0, (r1, r2))
    print('   empty:', r1)
    print('   short:', r2)
    # 7 (part). the BI PDF route is for Standard and up only
    # 8. Shutter Corner (Basic) sees no Dashboard or Retention
    a = login('manager')
    codes = {p_: call(p_, a)[0] for p_ in ['tenant/bi/summary', 'tenant/risk', 'tenant/retention/actions', 'tenant/reports/bi/preview']}
    check('Shutter Corner (Basic): ' + ', '.join(f'{k} {v}' for k, v in codes.items()), all(v == 403 for v in codes.values()))
    print(f'{passes}/{passes + fails} passed')

else:
    # Demo 5: Log action on the top customer by lifetime value: Maintenance voucher, based on Graph 6, a one-sentence reason, assigned to Staff
    s, risk = call('tenant/risk?segment=Both&size=1', mgr)
    top = risk['items'][0]
    print(f"top customer by lifetime value: {top['customerName']} · {top['segment']} · PHP {top['lifetimeValue']:,.2f} · why: {top['reasons']}")
    s, types = call('tenant/retention/action-types', mgr)
    types = types['items'] if isinstance(types, dict) else types
    voucher = next(t for t in types if t['name'] == 'Maintenance voucher')
    s, people = call('tenant/retention/assignees', mgr)
    people = people['items'] if isinstance(people, dict) else people
    staff = next(x for x in people if 'Ana' in (x.get('fullName') or ''))
    s, act = call('tenant/retention/actions', mgr, 'POST', {'customerId': top['customerId'], 'actionTypeId': voucher['actionTypeId'], 'insightSource': 'Graph 6',
        'justification': f"Our highest-value customer is well past her usual gap; a free maintenance check brings her back in before the holidays.",
        'assignedToUserId': (staff.get('id') or staff.get('userId')), 'dueDate': (date.today() + timedelta(days=5)).isoformat()})
    check(f"Log action saved: #{act.get('actionId') if isinstance(act, dict) else act} {top['customerName']} · Maintenance voucher · Graph 6 · assigned to {staff['fullName']}", s == 201, act)
    # Demo 6: Record Retained on an older action, and the Retention success tile changes
    s, before = call('tenant/bi/summary', mgr)
    k0 = kpi(before, 'Retention success')
    s, pend = call('tenant/retention/actions?status=Pending&size=50', mgr)
    older = sorted([x for x in pend['items'] if x['customerId'] != top['customerId']], key=lambda x: x['createdAt'])[0]
    s, o = call(f"tenant/retention/actions/{older['actionId']}/outcome", mgr, 'POST', {'outcome': 'Retained', 'notes': 'Came in for the offer and bought a lens.'})
    s2, after = call('tenant/bi/summary', mgr)
    k1 = kpi(after, 'Retention success')
    check(f"an outcome update changes the Retention success KPI: #{older['actionId']} {older['customerName']} -> Retained; "
          f"{k0['value']}% [{k0['numerator']}/{k0['denominator']}] -> {k1['value']}% [{k1['numerator']}/{k1['denominator']}]",
          s == 200 and k1['value'] != k0['value'] and k1['numerator'] == k0['numerator'] + 1)
    # Demo 7: export the BI PDF and show it is locked
    s, pdf = call('tenant/reports/bi', mgr, raw=True)
    path = os.path.join(OUT, 'rehearsal BI report.pdf')
    open(path, 'wb').write(pdf)
    from pypdf import PdfReader
    r = PdfReader(path)
    perm = int(r.trailer['/Encrypt'].get_object()['/P']) & 0xFFFFFFFF
    check(f"the BI PDF is locked: encrypted {r.is_encrypted}, /P 0x{perm:08X}, modify {'allowed' if perm & 8 else 'NOT allowed'}, {len(r.pages)} pages", r.is_encrypted and not perm & 8)
    # Demo 8 (optional): as Admin Client, Overdue multiplier 2.0, the at-risk count drops; then put it back
    adm = login('lenslight.admin')
    s, st = call('tenant/settings', adm)
    was = st['recencyMultiplier']
    n0 = call('tenant/risk?size=1', mgr)[1]['counts']['atRisk']
    s1, _ = call('tenant/settings', adm, 'PUT', {'recencyMultiplier': 2.0})
    n1 = call('tenant/risk?size=1', mgr)[1]['counts']['atRisk']
    s2, _ = call('tenant/settings', adm, 'PUT', {'recencyMultiplier': was})
    n2 = call('tenant/risk?size=1', mgr)[1]['counts']['atRisk']
    check(f"optional: Overdue multiplier {was} -> 2.0 -> {was}: at risk {n0} -> {n1} -> {n2}", s1 == 200 and s2 == 200 and n1 < n0 and n2 == n0)
    print(f"REHEARSAL_RECORDS new action #{act.get('actionId')}, outcome on #{older['actionId']}")
    print(f'{passes}/{passes + fails} passed')
