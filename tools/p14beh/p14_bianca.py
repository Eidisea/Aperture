"""Phase 14: log Bianca Reyes's retention action through the API and record its outcome (the user's choice: log, export, remove)."""
import json, ssl, io, urllib.request, urllib.error
from datetime import date, timedelta
ROOT = r'C:\Users\User\Desktop\IT13 Visual Programming\03 Source Code\Aperture CRM'
seed = {u['Username']: u['Password'] for u in json.load(io.open(ROOT + r'\Aperture.api\appsettings.Development.json', encoding='utf-8-sig'))['SeedUsers']}
ctx = ssl._create_unverified_context()

def call(path, token=None, method='GET', body=None):
    req = urllib.request.Request('https://localhost:7199/' + path, method=method, data=json.dumps(body).encode() if body is not None else None)
    req.add_header('Content-Type', 'application/json')
    if token: req.add_header('Authorization', 'Bearer ' + token)
    try:
        with urllib.request.urlopen(req, context=ctx, timeout=300) as r:
            return r.status, json.loads(r.read() or b'null')
    except urllib.error.HTTPError as e:
        return e.code, e.read().decode('utf-8', 'replace')[:300]

s, b = call('auth/login', method='POST', body={'username': 'manager2', 'password': seed['manager2']})
tok = b.get('token') or b.get('accessToken')
s, risk = call('tenant/risk?q=Bianca%20Reyes', tok)
row = risk['items'][0]
print('risk row:', row['customerName'], '·', row['segment'], '·', row['reasons'])
s, types = call('tenant/retention/action-types', tok)
items = types['items'] if isinstance(types, dict) else types
call_type = next(t for t in items if t['name'] == 'Follow-up call')
s, people = call('tenant/retention/assignees', tok)
people = people['items'] if isinstance(people, dict) else people
ana = next(p for p in people if 'Ana' in (p.get('fullName') or p.get('name') or ''))
body = {'customerId': row['customerId'], 'actionTypeId': call_type['actionTypeId'], 'insightSource': 'At-risk customers',
        'justification': 'Regular accessory buyer every 40 days, now 76 days since her last purchase; a call to ask what she needs next.',
        'assignedToUserId': ana.get('id') or ana.get('userId'), 'dueDate': (date.today() + timedelta(days=3)).isoformat()}
s, a = call('tenant/retention/actions', tok, 'POST', body)
print('log action:', s, json.dumps(a)[:400])
aid = a['actionId']
s, o = call(f'tenant/retention/actions/{aid}/outcome', tok, 'POST', {'outcome': 'No response', 'notes': 'Called twice and left a message; no reply yet.'})
print('outcome:', s, json.dumps(o)[:400])
print('ACTION_ID', aid)
