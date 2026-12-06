using System.Security.Claims;
using System.Text.Json;
using Aperture.infrastructure.data;
using Aperture.infrastructure.services;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace Aperture.api.Endpoints.Tenant
{
    /// <summary>
    /// One record the counter saved while offline (Revisions R1). Kind is contact, inquiry, complaint, feedback or sale.
    /// Payload is the same body the online route takes (CustomerSave, InquirySave, ComplaintSave, FeedbackSave, SaleSave).
    /// A sale or interaction for a contact that was also made offline names it by CustomerClientRowId instead of CustomerId.
    /// </summary>
    public sealed record SyncItem(Guid ClientRowId, string Kind, DateTime? CreatedAt, Guid? CustomerClientRowId, JsonElement Payload);

    public sealed record SyncBatch(List<SyncItem> Items);

    /// <summary>Accepted (saved now), Duplicate (already uploaded: the existing row) or Rejected (with the reason and field).</summary>
    public sealed record SyncResult(Guid ClientRowId, string Kind, string Status, int? ServerId, string? ReceiptNo, string? Reason,
        string? Field, int? Line, int? OnHand);

    public static class SyncKinds
    {
        public const string Contact = "contact", Inquiry = "inquiry", Complaint = "complaint", Feedback = "feedback", Sale = "sale";
        public static readonly string[] All = { Contact, Inquiry, Complaint, Feedback, Sale };
    }

    /// <summary>
    /// POST /tenant/sync (Revisions R1): uploads what the counter saved offline. Each item goes through the same save as the online
    /// route, so every rule still applies (duplicate mobile, stock, receipt numbers). The same ClientRowId sent again never makes a
    /// new row: it comes back as Duplicate with the existing row. Each item is accepted or rejected on its own; contacts go first,
    /// so the sales and interactions that point at them find them.
    /// </summary>
    public static class SyncEndpoints
    {
        public const int MaxBatch = 100;
        private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

        public static void MapSyncEndpoints(this RouteGroupBuilder tenant)
        {
            tenant.MapPost("/sync", async (SyncBatch body, ITenantDbContextFactory f, ClaimsPrincipal u) =>
            {
                if (body.Items == null || body.Items.Count == 0) return TenantApi.BadRequest("Nothing to sync.");
                if (body.Items.Count > MaxBatch) return TenantApi.BadRequest($"Send up to {MaxBatch} items at a time.");
                var results = new List<SyncResult>();
                // contacts first (the others may point at them), then in the order they were made
                var ordered = body.Items.Select((x, i) => (x, i))
                    .OrderBy(t => t.x.Kind == SyncKinds.Contact ? 0 : 1).ThenBy(t => t.x.CreatedAt ?? DateTime.MaxValue).ThenBy(t => t.i)
                    .Select(t => t.x);
                foreach (var item in ordered) results.Add(await SyncOneAsync(item, f, u));
                return Results.Ok(new
                {
                    results,
                    accepted = results.Count(r => r.Status == "Accepted"),
                    duplicates = results.Count(r => r.Status == "Duplicate"),
                    rejected = results.Count(r => r.Status == "Rejected")
                });
            });
        }

        private static async Task<SyncResult> SyncOneAsync(SyncItem item, ITenantDbContextFactory f, ClaimsPrincipal u)
        {
            SyncResult Rejected(string reason, string? field = null, int? line = null, int? onHand = null) =>
                new(item.ClientRowId, item.Kind, "Rejected", null, null, reason, field, line, onHand);

            if (item.ClientRowId == Guid.Empty) return Rejected("The item has no ClientRowId.");
            if (!SyncKinds.All.Contains(item.Kind)) return Rejected($"Unknown kind '{item.Kind}'.");

            // already uploaded? return the existing row, never a second one
            if (await FindAsync(item, f, u) is SyncResult existing) return existing;

            try
            {
                int? customerId = null;
                if (item.CustomerClientRowId is Guid cid)
                {
                    await using var db = await f.OpenAsync(u);
                    customerId = await db.Customers.Where(c => c.ClientRowId == cid).Select(c => (int?)c.CustomerId).FirstOrDefaultAsync();
                    if (customerId == null) return Rejected("The contact this was for hasn't uploaded yet. Fix or resend the contact first.", "customer");
                }

                var stamp = new SyncStamp(item.ClientRowId, DateTime.Now, item.CreatedAt ?? DateTime.Now);
                IResult result;
                switch (item.Kind)
                {
                    case SyncKinds.Contact:
                        result = await CustomerEndpoints.SaveCustomerAsync(Read<CustomerSave>(item), f, u, stamp);
                        break;
                    case SyncKinds.Inquiry:
                        var inquiry = Read<InquirySave>(item);
                        result = await InteractionEndpoints.SaveInquiryAsync(customerId is int i1 ? inquiry with { CustomerId = i1 } : inquiry, f, u, stamp);
                        break;
                    case SyncKinds.Complaint:
                        var complaint = Read<ComplaintSave>(item);
                        result = await InteractionEndpoints.SaveComplaintAsync(customerId is int i2 ? complaint with { CustomerId = i2 } : complaint, f, u, stamp);
                        break;
                    case SyncKinds.Feedback:
                        var feedback = Read<FeedbackSave>(item);
                        result = await InteractionEndpoints.SaveFeedbackAsync(customerId is int i3 ? feedback with { CustomerId = i3 } : feedback, f, u, stamp);
                        break;
                    default:
                        var sale = Read<SaleSave>(item);
                        result = await SalesEndpoints.SaveSaleAsync(customerId is int i4 ? sale with { CustomerId = i4 } : sale, f, u, stamp);
                        break;
                }

                var status = (result as IStatusCodeHttpResult)?.StatusCode ?? 500;
                if (status is >= 200 and < 300)
                {
                    var saved = await FindAsync(item, f, u);
                    return saved == null ? Rejected("Saved, but the row could not be found again.") : saved with { Status = "Accepted" };
                }
                var problem = (result as ProblemHttpResult)?.ProblemDetails;
                object? Ext(string key) => problem != null && problem.Extensions.TryGetValue(key, out var v) ? v : null;
                return Rejected(problem?.Detail ?? $"The server answered {status}.", Ext("field")?.ToString(),
                    Ext("line") is object l ? Convert.ToInt32(l.ToString()) : null, Ext("onHand") is object o ? Convert.ToInt32(o.ToString()) : null);
            }
            catch (JsonException) { return Rejected("The saved record could not be read. Discard it and enter it again."); }
            catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: 2601 or 2627 })
            {
                // the same ClientRowId arrived twice at the same moment: the unique index kept one, so return that one
                return await FindAsync(item, f, u) ?? Rejected("This record was uploaded twice at once. Try again.");
            }
        }

        private static T Read<T>(SyncItem item) =>
            item.Payload.Deserialize<T>(Json) ?? throw new JsonException("empty payload");

        /// <summary>The row an earlier upload of this ClientRowId made, as a Duplicate result; null if none.</summary>
        private static async Task<SyncResult?> FindAsync(SyncItem item, ITenantDbContextFactory f, ClaimsPrincipal u)
        {
            await using var db = await f.OpenAsync(u);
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
