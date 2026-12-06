using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using Microsoft.Data.Sqlite;

namespace Aperture_CRM.Services.Offline
{
    /// <summary>One record saved on this computer while offline (Revisions R1).</summary>
    public sealed class OfflineRow
    {
        public string Table { get; set; }
        public long Id { get; set; }
        public Guid ClientRowId { get; set; }
        public string Kind { get; set; }             // contact, inquiry, complaint, feedback, sale
        public string Payload { get; set; }          // the body the online route takes, as JSON
        public string Summary { get; set; }          // what the lists show for it, as JSON
        public Guid? CustomerClientRowId { get; set; }   // a sale or interaction for a contact also made offline
        public bool IsSynced { get; set; }
        public string Status { get; set; }           // Waiting, Synced, Issue, Discarded
        public DateTime CreatedAt { get; set; }
        public DateTime? SyncedAt { get; set; }
        public string LastError { get; set; }
        public string ErrorField { get; set; }
        public int? ServerId { get; set; }
        public string ReceiptNo { get; set; }
        public string UserId { get; set; }
    }

    public sealed class CachedCustomer
    {
        public int CustomerId { get; set; }
        public string Name { get; set; }
        public string Mobile { get; set; }
        public string Email { get; set; }
        public string Status { get; set; }
    }

    public sealed class CachedItem
    {
        public int ProductId { get; set; }
        public string Name { get; set; }
        public string Kind { get; set; }
        public int? CategoryId { get; set; }
        public string CategoryName { get; set; }
        public int OnHand { get; set; }
        public string Availability { get; set; }
    }

    /// <summary>
    /// The SQLite file at %LOCALAPPDATA%\Aperture\offline.db (Revisions R1). One table per offline-capable action (contacts,
    /// interactions, sales), each row with its ClientRowId, payload, IsSynced (0 or 1), CreatedAt, SyncedAt, LastError and the user;
    /// plus small caches so the pickers and the duplicate-mobile check still work offline. Every row carries the company and the
    /// user, and every query filters by both: stores never mix.
    /// </summary>
    public static class OfflineStore
    {
        public const string Contacts = "OfflineContacts", Interactions = "OfflineInteractions", Sales = "OfflineSales";
        public static readonly string[] ActionTables = { Contacts, Interactions, Sales };
        private static readonly object Gate = new object();
        private static bool _ready;

        public static string FilePath => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Aperture", "offline.db");

        public static string TableFor(string kind) => kind == "contact" ? Contacts : kind == "sale" ? Sales : Interactions;

        private static int Company => Session.CompanyId ?? 0;
        private static string User => Session.UserId ?? "";

        private static SqliteConnection Open()
        {
            lock (Gate)
            {
                if (!_ready)
                {
                    Directory.CreateDirectory(Path.GetDirectoryName(FilePath));
                    using (var c = new SqliteConnection("Data Source=" + FilePath))
                    {
                        c.Open();
                        foreach (var table in ActionTables)
                            Exec(c, $@"CREATE TABLE IF NOT EXISTS {table} (
                                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                                ClientRowId TEXT NOT NULL UNIQUE,
                                CompanyId INTEGER NOT NULL,
                                UserId TEXT NOT NULL,
                                Kind TEXT NOT NULL,
                                Payload TEXT NOT NULL,
                                Summary TEXT NOT NULL,
                                CustomerClientRowId TEXT NULL,
                                IsSynced INTEGER NOT NULL DEFAULT 0,
                                Status TEXT NOT NULL DEFAULT 'Waiting',
                                CreatedAt TEXT NOT NULL,
                                SyncedAt TEXT NULL,
                                LastError TEXT NULL,
                                ErrorField TEXT NULL,
                                ServerId INTEGER NULL,
                                ReceiptNo TEXT NULL)");
                        Exec(c, @"CREATE TABLE IF NOT EXISTS CacheCustomers (CompanyId INTEGER NOT NULL, UserId TEXT NOT NULL, CustomerId INTEGER NOT NULL,
                                Name TEXT NOT NULL, Mobile TEXT NULL, Email TEXT NULL, Status TEXT NULL, PRIMARY KEY (CompanyId, UserId, CustomerId))");
                        Exec(c, @"CREATE TABLE IF NOT EXISTS CacheItems (CompanyId INTEGER NOT NULL, UserId TEXT NOT NULL, ProductId INTEGER NOT NULL,
                                Name TEXT NOT NULL, Kind TEXT NULL, CategoryId INTEGER NULL, CategoryName TEXT NULL, OnHand INTEGER NOT NULL,
                                Availability TEXT NULL, PRIMARY KEY (CompanyId, UserId, ProductId))");
                        Exec(c, @"CREATE TABLE IF NOT EXISTS CacheResponses (CompanyId INTEGER NOT NULL, UserId TEXT NOT NULL, Path TEXT NOT NULL,
                                Body TEXT NOT NULL, SavedAt TEXT NOT NULL, PRIMARY KEY (CompanyId, UserId, Path))");
                        Exec(c, @"CREATE TABLE IF NOT EXISTS CacheState (CompanyId INTEGER NOT NULL, UserId TEXT NOT NULL,
                                RefreshedAt TEXT NOT NULL, PRIMARY KEY (CompanyId, UserId))");
                    }
                    _ready = true;
                }
            }
            var conn = new SqliteConnection("Data Source=" + FilePath);
            conn.Open();
            return conn;
        }

        private static void Exec(SqliteConnection c, string sql, params (string, object)[] args)
        {
            using (var cmd = c.CreateCommand()) { cmd.CommandText = sql; Bind(cmd, args); cmd.ExecuteNonQuery(); }
        }

        private static void Bind(SqliteCommand cmd, (string Name, object Value)[] args)
        {
            foreach (var (name, value) in args) cmd.Parameters.AddWithValue(name, value ?? DBNull.Value);
        }

        private static string Iso(DateTime d) => d.ToString("yyyy-MM-ddTHH:mm:ss.fff", CultureInfo.InvariantCulture);
        private static DateTime? ParseDate(object v) => v is string s && s.Length > 0 ? DateTime.Parse(s, CultureInfo.InvariantCulture) : (DateTime?)null;

        // ---------------- the offline queue ----------------
        public static void Add(OfflineRow row)
        {
            using (var c = Open())
                Exec(c, $@"INSERT INTO {TableFor(row.Kind)} (ClientRowId, CompanyId, UserId, Kind, Payload, Summary, CustomerClientRowId, IsSynced, Status, CreatedAt)
                           VALUES (@id, @co, @u, @k, @p, @s, @cc, 0, 'Waiting', @at)",
                    ("@id", row.ClientRowId.ToString()), ("@co", Company), ("@u", User), ("@k", row.Kind), ("@p", row.Payload), ("@s", row.Summary),
                    ("@cc", row.CustomerClientRowId?.ToString()), ("@at", Iso(row.CreatedAt)));
        }

        /// <summary>Rows of this company and user, newest last; statuses: null for all.</summary>
        public static List<OfflineRow> Rows(string table, params string[] statuses)
        {
            var list = new List<OfflineRow>();
            using (var c = Open())
            using (var cmd = c.CreateCommand())
            {
                var filter = statuses.Length == 0 ? "" : " AND Status IN (" + string.Join(",", Array.ConvertAll(statuses, s => "'" + s.Replace("'", "") + "'")) + ")";
                cmd.CommandText = $"SELECT * FROM {table} WHERE CompanyId = @co AND UserId = @u{filter} ORDER BY CreatedAt, Id";
                Bind(cmd, new[] { ("@co", (object)Company), ("@u", (object)User) });
                using (var r = cmd.ExecuteReader())
                    while (r.Read())
                        list.Add(new OfflineRow
                        {
                            Table = table, Id = (long)r["Id"], ClientRowId = Guid.Parse((string)r["ClientRowId"]), Kind = (string)r["Kind"],
                            Payload = (string)r["Payload"], Summary = (string)r["Summary"],
                            CustomerClientRowId = r["CustomerClientRowId"] is string cc ? Guid.Parse(cc) : (Guid?)null,
                            IsSynced = (long)r["IsSynced"] == 1, Status = (string)r["Status"], CreatedAt = ParseDate(r["CreatedAt"]).Value,
                            SyncedAt = ParseDate(r["SyncedAt"]), LastError = r["LastError"] as string, ErrorField = r["ErrorField"] as string,
                            ServerId = r["ServerId"] is long sid ? (int?)sid : null, ReceiptNo = r["ReceiptNo"] as string, UserId = (string)r["UserId"]
                        });
            }
            return list;
        }

        public static List<OfflineRow> AllRows(params string[] statuses)
        {
            var all = new List<OfflineRow>();
            foreach (var t in ActionTables) all.AddRange(Rows(t, statuses));
            all.Sort((a, b) => a.CreatedAt.CompareTo(b.CreatedAt));
            return all;
        }

        /// <summary>
        /// The records waiting to sync and those with a sync issue, in one statement on one connection (PERF-17: the shell asks
        /// every 30 seconds, off the UI thread).
        /// </summary>
        public static (int Waiting, int Issues) Counts()
        {
            using (var c = Open())
            using (var cmd = c.CreateCommand())
            {
                cmd.CommandText = "SELECT COALESCE(SUM(Status = 'Waiting'), 0), COALESCE(SUM(Status = 'Issue'), 0) FROM ("
                    + string.Join(" UNION ALL ", ActionTables.Select(t => $"SELECT Status FROM {t} WHERE CompanyId = @co AND UserId = @u"))
                    + ")";
                Bind(cmd, new[] { ("@co", (object)Company), ("@u", (object)User) });
                using (var r = cmd.ExecuteReader())
                {
                    r.Read();
                    return (Convert.ToInt32(r.GetValue(0)), Convert.ToInt32(r.GetValue(1)));
                }
            }
        }

        public static int Count(string status)
        {
            using (var c = Open())
            {
                var n = 0;
                foreach (var t in ActionTables)
                    using (var cmd = c.CreateCommand())
                    {
                        cmd.CommandText = $"SELECT COUNT(*) FROM {t} WHERE CompanyId = @co AND UserId = @u AND Status = @s";
                        Bind(cmd, new[] { ("@co", (object)Company), ("@u", (object)User), ("@s", (object)status) });
                        n += Convert.ToInt32(cmd.ExecuteScalar());
                    }
                return n;
            }
        }

        public static void MarkSynced(OfflineRow row, int? serverId, string receiptNo, DateTime at)
        {
            using (var c = Open())
                Exec(c, $"UPDATE {row.Table} SET IsSynced = 1, Status = 'Synced', SyncedAt = @at, ServerId = @sid, ReceiptNo = @r, LastError = NULL, ErrorField = NULL WHERE Id = @id AND CompanyId = @co AND UserId = @u",
                    ("@at", Iso(at)), ("@sid", serverId), ("@r", receiptNo), ("@id", row.Id), ("@co", Company), ("@u", User));
        }

        public static void MarkIssue(OfflineRow row, string error, string field)
        {
            using (var c = Open())
                Exec(c, $"UPDATE {row.Table} SET Status = 'Issue', LastError = @e, ErrorField = @f WHERE Id = @id AND CompanyId = @co AND UserId = @u",
                    ("@e", error), ("@f", field), ("@id", row.Id), ("@co", Company), ("@u", User));
        }

        /// <summary>Fix: the edited payload goes back in the queue with the same ClientRowId.</summary>
        public static void Requeue(OfflineRow row, string payload = null, string summary = null)
        {
            using (var c = Open())
                Exec(c, $"UPDATE {row.Table} SET Status = 'Waiting', LastError = NULL, ErrorField = NULL, Payload = COALESCE(@p, Payload), Summary = COALESCE(@s, Summary) WHERE Id = @id AND CompanyId = @co AND UserId = @u",
                    ("@p", payload), ("@s", summary), ("@id", row.Id), ("@co", Company), ("@u", User));
        }

        /// <summary>Discard (after the user confirms): kept in the file, marked Discarded, never uploaded.</summary>
        public static void Discard(OfflineRow row)
        {
            using (var c = Open())
                Exec(c, $"UPDATE {row.Table} SET Status = 'Discarded' WHERE Id = @id AND CompanyId = @co AND UserId = @u", ("@id", row.Id), ("@co", Company), ("@u", User));
        }

        // ---------------- caches for working offline ----------------
        public static void ReplaceCustomers(IEnumerable<CachedCustomer> customers)
        {
            using (var c = Open())
            using (var tx = c.BeginTransaction())
            {
                Exec(c, "DELETE FROM CacheCustomers WHERE CompanyId = @co AND UserId = @u", ("@co", Company), ("@u", User));
                foreach (var x in customers)
                    Exec(c, "INSERT OR REPLACE INTO CacheCustomers VALUES (@co, @u, @id, @n, @m, @e, @s)",
                        ("@co", Company), ("@u", User), ("@id", x.CustomerId), ("@n", x.Name), ("@m", x.Mobile), ("@e", x.Email), ("@s", x.Status));
                tx.Commit();
            }
        }

        public static void AddCustomer(CachedCustomer x)
        {
            using (var c = Open())
                Exec(c, "INSERT OR REPLACE INTO CacheCustomers VALUES (@co, @u, @id, @n, @m, @e, @s)",
                    ("@co", Company), ("@u", User), ("@id", x.CustomerId), ("@n", x.Name), ("@m", x.Mobile), ("@e", x.Email), ("@s", x.Status));
        }

        public static List<CachedCustomer> Customers()
        {
            var list = new List<CachedCustomer>();
            using (var c = Open())
            using (var cmd = c.CreateCommand())
            {
                cmd.CommandText = "SELECT CustomerId, Name, Mobile, Email, Status FROM CacheCustomers WHERE CompanyId = @co AND UserId = @u ORDER BY Name";
                Bind(cmd, new[] { ("@co", (object)Company), ("@u", (object)User) });
                using (var r = cmd.ExecuteReader())
                    while (r.Read())
                        list.Add(new CachedCustomer { CustomerId = (int)(long)r[0], Name = (string)r[1], Mobile = r[2] as string, Email = r[3] as string, Status = r[4] as string });
            }
            return list;
        }

        public static void ReplaceItems(IEnumerable<CachedItem> items)
        {
            using (var c = Open())
            using (var tx = c.BeginTransaction())
            {
                Exec(c, "DELETE FROM CacheItems WHERE CompanyId = @co AND UserId = @u", ("@co", Company), ("@u", User));
                foreach (var x in items)
                    Exec(c, "INSERT OR REPLACE INTO CacheItems VALUES (@co, @u, @id, @n, @k, @cid, @cn, @oh, @a)",
                        ("@co", Company), ("@u", User), ("@id", x.ProductId), ("@n", x.Name), ("@k", x.Kind), ("@cid", x.CategoryId), ("@cn", x.CategoryName),
                        ("@oh", x.OnHand), ("@a", x.Availability));
                tx.Commit();
            }
        }

        public static List<CachedItem> Items()
        {
            var list = new List<CachedItem>();
            using (var c = Open())
            using (var cmd = c.CreateCommand())
            {
                cmd.CommandText = "SELECT ProductId, Name, Kind, CategoryId, CategoryName, OnHand, Availability FROM CacheItems WHERE CompanyId = @co AND UserId = @u ORDER BY Name";
                Bind(cmd, new[] { ("@co", (object)Company), ("@u", (object)User) });
                using (var r = cmd.ExecuteReader())
                    while (r.Read())
                        list.Add(new CachedItem
                        {
                            ProductId = (int)(long)r[0], Name = (string)r[1], Kind = r[2] as string, CategoryId = r[3] is long cid ? (int?)cid : null,
                            CategoryName = r[4] as string, OnHand = (int)(long)r[5], Availability = r[6] as string
                        });
            }
            return list;
        }

        /// <summary>When this person's copy of the customers and items was last refreshed (PERF-03: kept across app starts).</summary>
        public static DateTime? CacheRefreshedAt()
        {
            using (var c = Open())
            using (var cmd = c.CreateCommand())
            {
                cmd.CommandText = "SELECT RefreshedAt FROM CacheState WHERE CompanyId = @co AND UserId = @u";
                Bind(cmd, new[] { ("@co", (object)Company), ("@u", (object)User) });
                return ParseDate(cmd.ExecuteScalar());
            }
        }

        public static void SetCacheRefreshedAt(DateTime at)
        {
            using (var c = Open())
                Exec(c, "INSERT OR REPLACE INTO CacheState VALUES (@co, @u, @at)", ("@co", Company), ("@u", User), ("@at", Iso(at)));
        }

        /// <summary>The last answer to a GET of the store's lists (categories, complaint types, custom fields), for offline forms.</summary>
        public static void SaveResponse(string path, string body)
        {
            using (var c = Open())
                Exec(c, "INSERT OR REPLACE INTO CacheResponses VALUES (@co, @u, @p, @b, @at)", ("@co", Company), ("@u", User), ("@p", path), ("@b", body), ("@at", Iso(DateTime.Now)));
        }

        public static string LoadResponse(string path)
        {
            using (var c = Open())
            using (var cmd = c.CreateCommand())
            {
                cmd.CommandText = "SELECT Body FROM CacheResponses WHERE CompanyId = @co AND UserId = @u AND Path = @p";
                Bind(cmd, new[] { ("@co", (object)Company), ("@u", (object)User), ("@p", (object)path) });
                return cmd.ExecuteScalar() as string;
            }
        }
    }
}
