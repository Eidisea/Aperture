using System.Collections.Concurrent;
using System.Security.Claims;
using System.Text.Json;
using Aperture.Api.Auth;
using Aperture.Domain.Entities;
using Aperture.Domain.Models.Interactions;
using Aperture.Infrastructure.Data;
using Aperture.Infrastructure.Repositories;
using Aperture.Infrastructure.Tenancy;
using Aperture.Infrastructure.Time;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace Aperture.Api.Services
{
    /// <summary>
    /// POST /tenant/sync (Revisions R1): uploads what the counter saved offline. Each item goes through the same save as the online
    /// route, so every rule still applies (duplicate mobile, stock, receipt numbers). The same ClientRowId sent again never makes a
    /// new row: it comes back as Duplicate with the existing row. Each item is accepted or rejected on its own; contacts go first,
    /// so the sales and interactions that point at them find them.
    /// </summary>
    public sealed class SyncService
    {
        public const int MaxBatch = 100;
        /// <summary>At most this many contexts work on one batch at once (the tenant pool keeps 3 connections open, PERF-06).</summary>
        public const int MaxLanes = 4;

        private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

        private readonly ITenantDbContextFactory _factory;

        public SyncService(ITenantDbContextFactory factory) => _factory = factory;

        public async Task<IResult> SyncAsync(SyncBatch body, ClaimsPrincipal u)
        {
            if (body.Items == null || body.Items.Count == 0) return TenantApi.BadRequest("Nothing to sync.");
            if (body.Items.Count > MaxBatch) return TenantApi.BadRequest($"Send up to {MaxBatch} items at a time.");
            var results = new List<SyncResult>();
            // contacts first (the others may point at them), then in the order they were made
            var ordered = body.Items.Select((x, i) => (x, i))
                .OrderBy(t => t.x.Kind == SyncKinds.Contact ? 0 : 1).ThenBy(t => t.x.CreatedAt ?? DateTime.MaxValue).ThenBy(t => t.i)
                .Select(t => t.x).ToList();
            // PERF-11: what is already uploaded and the contacts the items point at, read once; then each contact with the items
            // that point at it runs in a lane of its own (up to MaxLanes contexts at once), in order within the lane
            await using var db = await _factory.OpenAsync(u);
            var batch = await Batch.ReadAsync(db, ordered);
            var lanes = Lanes(ordered);
            var slots = new SyncResult[ordered.Count];
            async Task RunAsync(TenantCrmDbContext ldb, List<int> lane)
            {
                foreach (var i in lane) slots[i] = await SyncOneAsync(ordered[i], ldb, batch, u);
            }
            async Task RunOwnAsync(List<int> lane)
            {
                await using var ldb = await _factory.OpenAsync(u);
                await RunAsync(ldb, lane);
            }
            await Task.WhenAll(lanes.Select((lane, n) => n == 0 ? RunAsync(db, lane) : RunOwnAsync(lane)));
            results.AddRange(slots);
            return Results.Ok(new
            {
                results,
                accepted = results.Count(r => r.Status == "Accepted"),
                duplicates = results.Count(r => r.Status == "Duplicate"),
                rejected = results.Count(r => r.Status == "Rejected")
            });
        }

        private static List<List<int>> Lanes(List<SyncItem> ordered)
        {
            var group = new int[ordered.Count];
            var byKey = new Dictionary<string, int>();
            var byRow = new Dictionary<Guid, int>();
            var byMobile = new Dictionary<string, int>();
            for (var i = 0; i < ordered.Count; i++)
            {
                var item = ordered[i];
                if (item.ClientRowId == Guid.Empty || !byRow.TryGetValue(item.ClientRowId, out var g))
                {
                    var key = item.Kind == SyncKinds.Contact ? $"c:{item.ClientRowId}"
                        : item.CustomerClientRowId is Guid c ? $"c:{c}" : $"id:{Prop(item.Payload, "customerId")}";
                    var mobile = item.Kind == SyncKinds.Contact ? MobileNumber.DuplicateKey(Prop(item.Payload, "contactNumber")) : null;
                    if (byKey.TryGetValue(key, out g)) { }
                    else if (mobile != null && byMobile.TryGetValue(mobile, out g)) byKey[key] = g;
                    else { g = byKey.Count == 0 ? 0 : byKey.Values.Max() + 1; byKey[key] = g; }
                    if (mobile != null) byMobile.TryAdd(mobile, g);
                }
                if (item.ClientRowId != Guid.Empty) byRow.TryAdd(item.ClientRowId, g);
                group[i] = g;
            }
            var groups = group.Distinct().ToList();   // in order of first appearance
            var count = Math.Max(1, Math.Min(MaxLanes, groups.Count));
            var laneOf = groups.Select((g, n) => (g, n)).ToDictionary(t => t.g, t => t.n % count);
            var lanes = Enumerable.Range(0, count).Select(_ => new List<int>()).ToList();
            for (var i = 0; i < ordered.Count; i++) lanes[laneOf[group[i]]].Add(i);
            return lanes;
        }

        private static string? Prop(JsonElement payload, string name)
        {
            if (payload.ValueKind != JsonValueKind.Object) return null;
            foreach (var p in payload.EnumerateObject())
                if (string.Equals(p.Name, name, StringComparison.OrdinalIgnoreCase))
                    return p.Value.ValueKind switch { JsonValueKind.String => p.Value.GetString(), JsonValueKind.Number => p.Value.GetRawText(), _ => null };
            return null;
        }

        private sealed class BatchRow
        {
            public string Kind { get; set; } = "";
            public Guid? ClientRowId { get; set; }
            public int ServerId { get; set; }
            public string? ReceiptNo { get; set; }
        }

        private sealed class Batch
        {
            public readonly ConcurrentDictionary<Guid, SyncResult> Existing = new();
            public readonly ConcurrentDictionary<Guid, int> Customers = new();
            public CustomerRepository.CodeSeries? Codes;
            public readonly SemaphoreSlim Sales = new(1, 1);   // one sale's transaction at a time across the lanes

            public static async Task<Batch> ReadAsync(TenantCrmDbContext db, List<SyncItem> items)
            {
                var b = new Batch();
                List<Guid> Ids(string kind) => items.Where(x => x.Kind == kind && x.ClientRowId != Guid.Empty).Select(x => x.ClientRowId).Distinct().ToList();
                var contacts = Ids(SyncKinds.Contact);
                var inquiries = Ids(SyncKinds.Inquiry);
                var complaints = Ids(SyncKinds.Complaint);
                var feedback = Ids(SyncKinds.Feedback);
                var sales = Ids(SyncKinds.Sale);
                var pointed = items.Where(x => x.CustomerClientRowId != null).Select(x => x.CustomerClientRowId!.Value).Distinct().ToList();
                IQueryable<BatchRow>? q = null;
                void Union(IQueryable<BatchRow> part) => q = q == null ? part : q.Concat(part);
                if (contacts.Count > 0)
                    Union(db.Customers.Where(x => contacts.Contains(x.ClientRowId!.Value))
                        .Select(x => new BatchRow { Kind = SyncKinds.Contact, ClientRowId = x.ClientRowId, ServerId = x.CustomerId, ReceiptNo = null }));
                if (inquiries.Count > 0)
                    Union(db.Inquiries.Where(x => inquiries.Contains(x.ClientRowId!.Value))
                        .Select(x => new BatchRow { Kind = SyncKinds.Inquiry, ClientRowId = x.ClientRowId, ServerId = x.InquiryId, ReceiptNo = null }));
                if (complaints.Count > 0)
                    Union(db.Complaints.Where(x => complaints.Contains(x.ClientRowId!.Value))
                        .Select(x => new BatchRow { Kind = SyncKinds.Complaint, ClientRowId = x.ClientRowId, ServerId = x.ComplaintId, ReceiptNo = null }));
                if (feedback.Count > 0)
                    Union(db.Feedback.Where(x => feedback.Contains(x.ClientRowId!.Value))
                        .Select(x => new BatchRow { Kind = SyncKinds.Feedback, ClientRowId = x.ClientRowId, ServerId = x.FeedbackId, ReceiptNo = null }));
                if (sales.Count > 0)
                    Union(db.Purchases.Where(x => sales.Contains(x.ClientRowId!.Value))
                        .Select(x => new BatchRow { Kind = SyncKinds.Sale, ClientRowId = x.ClientRowId, ServerId = x.PurchaseId, ReceiptNo = x.ReceiptNo }));
                if (pointed.Count > 0)
                    Union(db.Customers.Where(x => pointed.Contains(x.ClientRowId!.Value))
                        .Select(x => new BatchRow { Kind = "pointed", ClientRowId = x.ClientRowId, ServerId = x.CustomerId, ReceiptNo = null }));
                if (q != null)
                    foreach (var r in await q.ToListAsync())
                    {
                        if (r.ClientRowId is not Guid g) continue;
                        if (r.Kind == "pointed") b.Customers[g] = r.ServerId;
                        else b.Existing[g] = new SyncResult(g, r.Kind, "Duplicate", r.ServerId, r.ReceiptNo, null, null, null, null);
                    }
                if (contacts.Any(c => !b.Existing.ContainsKey(c))) b.Codes = await CustomerRepository.CodeSeries.ReadAsync(db);
                return b;
            }
        }

        private static async Task<SyncResult> SyncOneAsync(SyncItem item, TenantCrmDbContext db, Batch batch, ClaimsPrincipal u)
        {
            for (var attempt = 1; ; attempt++)
            {
                try { return await SaveOneAsync(item, db, batch, u); }
                catch (Exception ex) when (attempt < 3 && IsDeadlock(ex))
                {
                    db.ChangeTracker.Clear();
                    if (await FindAsync(item, db) is SyncResult found) return Remember(item, batch, found) with { Status = "Accepted" };
                    await Task.Delay(50 * attempt);
                }
            }
        }

        private static bool IsDeadlock(Exception? ex)
        {
            for (; ex != null; ex = ex.InnerException)
                if (ex is SqlException { Number: 1205 }) return true;
            return false;
        }

        private static SyncResult Remember(SyncItem item, Batch batch, SyncResult saved)
        {
            batch.Existing[item.ClientRowId] = saved;
            if (item.Kind == SyncKinds.Contact && saved.ServerId is int sid) batch.Customers[item.ClientRowId] = sid;
            return saved;
        }

        private static async Task<SyncResult> SaveOneAsync(SyncItem item, TenantCrmDbContext db, Batch batch, ClaimsPrincipal u)
        {
            SyncResult Rejected(string reason, string? field = null, int? line = null, int? onHand = null) =>
                new(item.ClientRowId, item.Kind, "Rejected", null, null, reason, field, line, onHand);

            if (item.ClientRowId == Guid.Empty) return Rejected("The item has no ClientRowId.");
            if (!SyncKinds.All.Contains(item.Kind)) return Rejected($"Unknown kind '{item.Kind}'.");

            // already uploaded? return the existing row, never a second one
            if (batch.Existing.TryGetValue(item.ClientRowId, out var existing) && existing.Kind == item.Kind) return existing;
            if (batch.Existing.ContainsKey(item.ClientRowId)) return await FindAsync(item, db) ?? Rejected("This ID was already used by another kind of record.");

            try
            {
                int? customerId = null;
                if (item.CustomerClientRowId is Guid cid)
                {
                    if (batch.Customers.TryGetValue(cid, out var known)) customerId = known;
                    if (customerId == null) return Rejected("The contact this was for hasn't uploaded yet. Fix or resend the contact first.", "customer");
                }

                var stamp = new SyncStamp(item.ClientRowId, StoreClock.Now, item.CreatedAt ?? StoreClock.Now);
                IResult result;
                switch (item.Kind)
                {
                    case SyncKinds.Contact:
                        var cRes = await CustomerRepository.SaveCustomerCoreAsync(Read<CustomerSave>(item), db, u.Actor(), u.IsStandardOrUp(), stamp, batch.Codes);
                        result = cRes.IsError ? TenantApi.ToErrorResult(cRes.Error!) : Results.Created($"/tenant/customers/{cRes.Value!.CustomerId}", null);
                        break;
                    case SyncKinds.Inquiry:
                        var inquiry = Read<InquirySave>(item);
                        var iRes = await InteractionRepository.SaveInquiryCoreAsync(customerId is int i1 ? inquiry with { CustomerId = i1 } : inquiry, db, u.Actor(), stamp);
                        result = iRes.IsError ? TenantApi.ToErrorResult(iRes.Error!) : Results.Created("/tenant/inquiries", null);
                        break;
                    case SyncKinds.Complaint:
                        var complaint = Read<ComplaintSave>(item);
                        var cmpRes = await InteractionRepository.SaveComplaintCoreAsync(customerId is int i2 ? complaint with { CustomerId = i2 } : complaint, db, u.Actor(), stamp);
                        result = cmpRes.IsError ? TenantApi.ToErrorResult(cmpRes.Error!) : Results.Created("/tenant/complaints", null);
                        break;
                    case SyncKinds.Feedback:
                        var feedback = Read<FeedbackSave>(item);
                        var fbRes = await InteractionRepository.SaveFeedbackCoreAsync(customerId is int i3 ? feedback with { CustomerId = i3 } : feedback, db, u.Actor(), stamp);
                        result = fbRes.IsError ? TenantApi.ToErrorResult(fbRes.Error!) : Results.Created("/tenant/feedback", null);
                        break;
                    default:
                        var sale = Read<SaleSave>(item);
                        result = await SalesService.SaveSaleAsync(customerId is int i4 ? sale with { CustomerId = i4 } : sale, db, u, stamp, batch.Sales);
                        break;
                }

                var status = (result as IStatusCodeHttpResult)?.StatusCode ?? 500;
                if (status is >= 200 and < 300)
                {
                    var saved = Saved(item, db) ?? await FindAsync(item, db);
                    if (saved == null) return Rejected("Saved, but the row could not be found again.");
                    return Remember(item, batch, saved) with { Status = "Accepted" };
                }
                var problem = (result as ProblemHttpResult)?.ProblemDetails;
                object? Ext(string key) => problem != null && problem.Extensions.TryGetValue(key, out var v) ? v : null;
                return Rejected(problem?.Detail ?? $"The server answered {status}.", Ext("field")?.ToString(),
                    Ext("line") is object l ? Convert.ToInt32(l.ToString()) : null, Ext("onHand") is object o ? Convert.ToInt32(o.ToString()) : null);
            }
            catch (JsonException) { return Rejected("The saved record could not be read. Discard it and enter it again."); }
            catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: 2601 or 2627 })
            {
                db.ChangeTracker.Clear();
                return await FindAsync(item, db) ?? Rejected("This record was uploaded twice at once. Try again.");
            }
            finally { db.ChangeTracker.Clear(); }   // nothing one item left behind is saved with the next
        }

        private static SyncResult? Saved(SyncItem item, TenantCrmDbContext db)
        {
            var id = item.ClientRowId;
            int? serverId = null; string? receiptNo = null;
            switch (item.Kind)
            {
                case SyncKinds.Contact: serverId = db.ChangeTracker.Entries<Customer>().Where(e => e.Entity.ClientRowId == id).Select(e => (int?)e.Entity.CustomerId).FirstOrDefault(); break;
                case SyncKinds.Inquiry: serverId = db.ChangeTracker.Entries<Inquiry>().Where(e => e.Entity.ClientRowId == id).Select(e => (int?)e.Entity.InquiryId).FirstOrDefault(); break;
                case SyncKinds.Complaint: serverId = db.ChangeTracker.Entries<Complaint>().Where(e => e.Entity.ClientRowId == id).Select(e => (int?)e.Entity.ComplaintId).FirstOrDefault(); break;
                case SyncKinds.Feedback: serverId = db.ChangeTracker.Entries<Feedback>().Where(e => e.Entity.ClientRowId == id).Select(e => (int?)e.Entity.FeedbackId).FirstOrDefault(); break;
                default:
                    var line = db.ChangeTracker.Entries<Purchase>().Select(e => e.Entity).FirstOrDefault(p => p.ClientRowId == id);
                    serverId = line?.PurchaseId; receiptNo = line?.ReceiptNo;
                    break;
            }
            return serverId is null or <= 0 ? null : new SyncResult(id, item.Kind, "Duplicate", serverId, receiptNo, null, null, null, null);
        }

        private static T Read<T>(SyncItem item) =>
            item.Payload.Deserialize<T>(Json) ?? throw new JsonException("empty payload");

        private static async Task<SyncResult?> FindAsync(SyncItem item, TenantCrmDbContext db)
        {
            var id = item.ClientRowId;
            int? serverId;
            string? receiptNo = null;
            switch (item.Kind)
            {
                case SyncKinds.Contact: serverId = await db.Customers.Where(x => x.ClientRowId == id).Select(x => (int?)x.CustomerId).FirstOrDefaultAsync(); break;
                case SyncKinds.Inquiry: serverId = await db.Inquiries.Where(x => x.ClientRowId == id).Select(x => (int?)x.InquiryId).FirstOrDefaultAsync(); break;
                case SyncKinds.Complaint: serverId = await db.Complaints.Where(x => x.ClientRowId == id).Select(x => (int?)x.ComplaintId).FirstOrDefaultAsync(); break;
                case SyncKinds.Feedback: serverId = await db.Feedback.Where(x => x.ClientRowId == id).Select(x => (int?)x.FeedbackId).FirstOrDefaultAsync(); break;
                default:
                    var line = await db.Purchases.Where(x => x.ClientRowId == id).Select(x => new { x.PurchaseId, x.ReceiptNo }).FirstOrDefaultAsync();
                    serverId = line?.PurchaseId;
                    receiptNo = line?.ReceiptNo;
                    break;
            }
            return serverId == null ? null : new SyncResult(id, item.Kind, "Duplicate", serverId, receiptNo, null, null, null, null);
        }
    }
}
