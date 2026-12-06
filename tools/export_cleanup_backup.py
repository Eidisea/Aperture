"""
Backs up the rows Cleanup_TenantA_TestData.sql and Cleanup_Master_TestUsers.sql will delete, as INSERT statements
(database\\cleanup\\backup\\*.sql). Run from the "Aperture CRM" folder:  python -I tools\\export_cleanup_backup.py
To restore, run the backup file against the same database (tenant A, or master).
"""
import json, os, subprocess, datetime

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
OUT = os.path.join(ROOT, "database", "cleanup", "backup")
CUSTOMERS = "47,48,49,50,51,52,53,54,55,56,57,58,59,60,61,62,63,64,65,67,68"
PRODUCTS = "31,32,33,34,35,36,37,38,39,40,41,42"
FIELDS = "3,4,5,6,7,8"
RECEIPTS = ",".join(f"'S-2026-{n:04d}'" for n in range(1, 12))
USERS = "'maria.santos','maria.santos2','maria.santos3','maria.santos4','maria.santos5','p8.test172738'"

# restore order (parents first); (table, where, has identity)
TENANT = [
    ("Customers", f"CustomerId IN ({CUSTOMERS})", True),
    ("CustomFields", f"FieldId IN ({FIELDS})", True),
    ("Products", f"ProductId IN ({PRODUCTS})", True),
    ("Inventories", f"ProductId IN ({PRODUCTS})", True),
    ("StockCountLogs", f"ProductId IN ({PRODUCTS})", True),
    ("CustomerFieldValues", f"CustomerId IN ({CUSTOMERS}) OR FieldId IN ({FIELDS})", False),
    ("Purchases", f"ReceiptNo IN ({RECEIPTS})", True),
    ("Inquiries", "InquiryId BETWEEN 75 AND 115", True),
    ("Complaints", "ComplaintId BETWEEN 28 AND 32", True),
    ("StatusChanges", "(RecordKind = 'Inquiry' AND RecordId BETWEEN 75 AND 115) OR (RecordKind = 'Complaint' AND RecordId BETWEEN 28 AND 32)", True),
]
MASTER = [
    ("AspNetUsers", f"UserName IN ({USERS})", False),
    ("AspNetUserRoles", f"UserId IN (SELECT Id FROM dbo.AspNetUsers WHERE UserName IN ({USERS}))", False),
]


def rows(db, table, where):
    q = f"SET NOCOUNT ON; SELECT (SELECT * FROM dbo.{table} WHERE {where} FOR JSON PATH, INCLUDE_NULL_VALUES) AS j"
    out = subprocess.run(["powershell", "-ExecutionPolicy", "Bypass", "-File", os.path.join(ROOT, "tools", "Invoke-AppSql.ps1"),
                          "-Database", db, "-Raw", "-Query", q], capture_output=True, text=True, encoding="utf-8", check=True).stdout
    text = "".join(line.rstrip("\r") for line in out.splitlines()).strip()
    return [] if text in ("", "NULL") else json.loads(text)


def lit(v):
    if v is None: return "NULL"
    if isinstance(v, bool): return "1" if v else "0"
    if isinstance(v, (int, float)): return repr(v)
    return "N'" + str(v).replace("'", "''") + "'"


def dump(db, plan, name):
    lines = [f"-- Backup of the rows removed by the Phase 9 cleanup ({db}), {datetime.datetime.now():%Y-%m-%d %H:%M}.",
             "-- Restore: run this file against the same database. It inserts the rows back with their original keys.",
             "SET NOCOUNT ON;", "SET XACT_ABORT ON;", "BEGIN TRANSACTION;"]
    counts = []
    for table, where, identity in plan:
        data = rows(db, table, where)
        counts.append((table, len(data)))
        if not data: continue
        cols = list(data[0].keys())
        if identity: lines.append(f"SET IDENTITY_INSERT dbo.{table} ON;")
        for r in data:
            lines.append(f"INSERT dbo.{table} ({', '.join('[' + c + ']' for c in cols)}) VALUES ({', '.join(lit(r[c]) for c in cols)});")
        if identity: lines.append(f"SET IDENTITY_INSERT dbo.{table} OFF;")
    lines.append("COMMIT TRANSACTION;")
    os.makedirs(OUT, exist_ok=True)
    path = os.path.join(OUT, name)
    with open(path, "w", encoding="utf-8") as f: f.write("\n".join(lines) + "\n")
    return path, counts


for db, plan, name in (("TenantA_Aperture", TENANT, "Backup_TenantA_TestData.sql"), ("MasterCrm", MASTER, "Backup_Master_TestUsers.sql")):
    path, counts = dump(db, plan, name)
    print(os.path.relpath(path, ROOT) + ": " + ", ".join(f"{t} {n}" for t, n in counts))
