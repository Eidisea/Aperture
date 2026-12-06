"""
Backs up the rows of one table as INSERT statements, before a migration or script drops or rewrites them.
Run from the "Aperture CRM" folder:
    python -I tools\\export_table_backup.py <Database> <Table> "<where>" <out.sql>
    python -I tools\\export_table_backup.py TenantB_Aperture Suppliers "1=1" database\\cleanup\\backup\\Backup_TenantB_Suppliers.sql
<Database> is a connection string name in Aperture.api\\appsettings.json (read by tools\\Invoke-AppSql.ps1; the password never
reaches the console). Prints the row count only, never the rows. To restore, run the file against the same database: it inserts
the rows back with their original keys (the table must exist again, for a dropped table: its migration's Down).
"""
import datetime, json, os, re, subprocess, sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))


def sql(db, query, raw=True):
    args = ["powershell", "-NoProfile", "-ExecutionPolicy", "Bypass", "-File", os.path.join(ROOT, "tools", "Invoke-AppSql.ps1"),
            "-Database", db, "-Query", query] + (["-Raw"] if raw else [])
    out = subprocess.run(args, capture_output=True, text=True, encoding="utf-8", check=True).stdout
    return "".join(line.rstrip("\r") for line in out.splitlines()).strip()


def lit(v):
    if v is None: return "NULL"
    if isinstance(v, bool): return "1" if v else "0"
    if isinstance(v, (int, float)): return repr(v)
    return "N'" + str(v).replace("'", "''") + "'"


def main():
    if len(sys.argv) != 5:
        sys.exit(__doc__)
    db, table, where, out = sys.argv[1:]
    if not re.fullmatch(r"[A-Za-z_][A-Za-z0-9_]*", table):
        sys.exit(f"Not a table name: {table}")
    text = sql(db, f"SET NOCOUNT ON; SELECT (SELECT * FROM dbo.[{table}] WHERE {where} FOR JSON PATH, INCLUDE_NULL_VALUES) AS j")
    data = [] if text in ("", "NULL") else json.loads(text)
    identity = sql(db, f"SET NOCOUNT ON; SELECT OBJECTPROPERTY(OBJECT_ID('dbo.[{table}]'), 'TableHasIdentity')") == "1"
    lines = [f"-- Backup of dbo.{table} ({db}) WHERE {where}, {datetime.datetime.now():%Y-%m-%d %H:%M}: {len(data)} rows.",
             "-- Restore: run this file against the same database (the table must exist). It inserts the rows with their original keys.",
             "SET NOCOUNT ON;", "SET XACT_ABORT ON;", "BEGIN TRANSACTION;"]
    if data:
        cols = list(data[0].keys())
        if identity: lines.append(f"SET IDENTITY_INSERT dbo.[{table}] ON;")
        for r in data:
            lines.append(f"INSERT dbo.[{table}] ({', '.join('[' + c + ']' for c in cols)}) VALUES ({', '.join(lit(r.get(c)) for c in cols)});")
        if identity: lines.append(f"SET IDENTITY_INSERT dbo.[{table}] OFF;")
    lines.append("COMMIT TRANSACTION;")
    os.makedirs(os.path.dirname(os.path.abspath(out)), exist_ok=True)
    with open(out, "w", encoding="utf-8") as f:
        f.write("\n".join(lines) + "\n")
    print(f"{db} dbo.{table}: {len(data)} rows -> {out}")


if __name__ == "__main__":
    main()
