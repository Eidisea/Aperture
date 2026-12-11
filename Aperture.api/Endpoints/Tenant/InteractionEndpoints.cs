using System.Linq.Expressions;
using System.Security.Claims;
using System.Text.Json.Serialization;
using Aperture.api.Auth;
using Aperture.domain.entities;
using Aperture.infrastructure.data;
using Aperture.infrastructure.identity;
using Aperture.infrastructure.services;
using Microsoft.EntityFrameworkCore;
using static Aperture.api.Endpoints.Tenant.TenantApi;

namespace Aperture.api.Endpoints.Tenant
{
    public sealed record InquirySave(int CustomerId, int? CategoryId, int? ProductId, string Subject, string Channel, string? Status);
    public sealed record StatusChange(string Status, string? ResolutionNotes, string? ConvertedReceiptNo = null);
    /// <summary>ReceiptNo is optional: the sale the complaint is about (it must be one of this customer's receipts). Priority defaults to Medium.</summary>
    public sealed record ComplaintSave(int CustomerId, int ComplaintTypeId, string? Priority, string Details, string? ReceiptNo = null);
    public sealed record FeedbackSave(int CustomerId, byte Rating, string? Comment);

    public sealed record InquiryView(int InquiryId, int CustomerId, string CustomerName, int? CategoryId, string? CategoryName,
        int? ProductId, string? ProductName, string Subject, string Channel, string Status, DateTime CreatedAt, string CreatedByName, string? WaitlistStatus,
        [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? ConvertedReceiptNo = null);

    public sealed record ComplaintView(int ComplaintId, int CustomerId, string CustomerName, int ComplaintTypeId, string ComplaintTypeName,
        string Priority, string Details, string Status, string? ResolutionNotes, DateTime CreatedAt, string CreatedByName,
        DateTime? ResolvedAt, string? ResolvedByName, string? ReceiptNo);

    /// <summary>One row of the combined interaction history (UI Guide P2).</summary>
    public sealed record InteractionRow(string Kind, int Id, int CustomerId, string CustomerName, string Details,
        string Topic, string Status, string Priority, DateTime CreatedAt, string CreatedByName, byte Rating);

    public sealed record StatusChangeView(string? FromStatus, string ToStatus, string? Notes, DateTime ChangedAt, string ChangedByName);

    public sealed record FeedbackView(int FeedbackId, int CustomerId, string CustomerName, byte Rating, string? Comment,
        DateTime CreatedAt, string CreatedByName);

    public sealed record InquiryBoardCard(int InquiryId, int CustomerId, string CustomerName, string Subject, string Channel,
        string? CategoryName, string? ProductName, DateTime CreatedAt, string CreatedByName, int BranchId);

    public sealed record InquiryBoardColumn(string Status, int Total, IReadOnlyList<InquiryBoardCard> Items);

    public sealed record InquiryBoardResponse(int? BranchId, DateTime? From, DateTime? To, int Total,
        IReadOnlyList<InquiryBoardColumn> Columns);

    /// <summary>UC-02 interaction log: inquiries, complaints and feedback from one form.</summary>
    public static class InteractionEndpoints
    {
        /// <summary>The save behind POST /inquiries, also used by POST /tenant/sync with a SyncStamp (Revisions R1).</summary>
        public static async Task<IResult> SaveInquiryAsync(InquirySave body, ITenantDbContextFactory f, ClaimsPrincipal u, SyncStamp? sync)
        {
            await using var db = await f.OpenAsync(u);
            return await SaveInquiryAsync(body, db, u, sync);
        }

        /// <summary>The same save on a context the caller owns (POST /tenant/sync runs a whole batch on one, PERF-11).</summary>
        public static async Task<IResult> SaveInquiryAsync(InquirySave body, TenantCrmDbContext db, ClaimsPrincipal u, SyncStamp? sync)
        {
            var status = Clean(body.Status) ?? InquiryStatus.Open;
            if (string.IsNullOrWhiteSpace(body.Subject) || body.Subject.Trim().Length > 150)
                return FieldError("subject", "Enter what the customer asked about (150 characters or fewer).");
            if (!InquiryChannels.All.Contains(body.Channel)) return FieldError("channel", "Choose a channel: Walk-in, Phone, Chat or Email.");
            if (!InquiryStatus.All.Contains(status)) return FieldError("status", "Unknown inquiry status.");
            if (status == InquiryStatus.WaitingForStock && body.ProductId == null)
                return FieldError("productId", "Choose the product the customer is waiting for.");
            if (status == InquiryStatus.Converted)
                return FieldError("status", "An inquiry becomes Converted automatically when the customer buys the item.");

            // the customer, the category and the product checked in one statement (PERF-11), in the same order as before
            var check = await db.Customers.AsNoTracking().Where(c => c.CustomerId == body.CustomerId && c.IsActive)
                .Select(c => new
                {
                    Category = body.CategoryId == null || db.ProductCategories.Any(k => k.CategoryId == body.CategoryId && k.IsActive),
                    Product = body.ProductId == null || db.Products.Any(p => p.ProductId == body.ProductId && p.IsActive)
                }).FirstOrDefaultAsync();
            if (check == null) return NotFound("The customer");
            if (!check.Category) return BadRequest("That category is not in use.");
            if (!check.Product) return BadRequest("That product is not in use.");

            var a = u.Actor();
            var row = new Inquiry
            {
                BranchId = a.BranchId, CustomerId = body.CustomerId, CategoryId = body.CategoryId, ProductId = body.ProductId,
                Subject = body.Subject.Trim(), Channel = body.Channel, Status = status,
                CreatedAt = sync?.CreatedAt ?? StoreClock.Now, CreatedBy = a.UserId, CreatedByName = a.Name,
                SyncedAt = sync?.SyncedAt, ClientRowId = sync?.ClientRowId   // set when it arrived through sync (Revisions R1)
            };
            if (status == InquiryStatus.WaitingForStock)   // goes on the item's waitlist
            {
                row.WaitlistStatus = WaitlistStatus.Waiting;
                row.WaitlistUpdatedAt = row.CreatedAt;
            }
            db.Inquiries.Add(row);
            await db.SaveChangesAsync();
            await RecordChangeAsync(db, StatusChangeKinds.Inquiry, row.InquiryId, null, status, null, a, sync);
            return Results.Created($"/tenant/inquiries/{row.InquiryId}",
                sync != null ? null : await db.Inquiries.AsNoTracking().Where(x => x.InquiryId == row.InquiryId).Select(InquiryDto).FirstAsync());   // sync reads only the status
        }

        /// <summary>The save behind POST /complaints, also used by POST /tenant/sync with a SyncStamp (Revisions R1).</summary>
        public static async Task<IResult> SaveComplaintAsync(ComplaintSave body, ITenantDbContextFactory f, ClaimsPrincipal u, SyncStamp? sync)
        {
            await using var db = await f.OpenAsync(u);
            return await SaveComplaintAsync(body, db, u, sync);
        }

        /// <summary>The same save on a context the caller owns (POST /tenant/sync runs a whole batch on one, PERF-11).</summary>
        public static async Task<IResult> SaveComplaintAsync(ComplaintSave body, TenantCrmDbContext db, ClaimsPrincipal u, SyncStamp? sync)
        {
            var priority = Clean(body.Priority) ?? ComplaintPriority.Medium;
            if (!ComplaintPriority.All.Contains(priority)) return FieldError("priority", "Choose a priority: Low, Medium or High.");
            if (string.IsNullOrWhiteSpace(body.Details) || body.Details.Trim().Length > 500)
                return FieldError("details", "Describe the complaint (500 characters or fewer).");
            var receiptNo = Clean(body.ReceiptNo);
            // the customer, the type and the receipt checked in one statement (PERF-11), in the same order as before
            var check = await db.Customers.AsNoTracking().Where(c => c.CustomerId == body.CustomerId && c.IsActive)
                .Select(c => new
                {
                    Type = db.ComplaintTypes.Any(t => t.ComplaintTypeId == body.ComplaintTypeId && t.IsActive),
                    Receipt = receiptNo == null || db.Purchases.Any(p => p.ReceiptNo == receiptNo && p.CustomerId == c.CustomerId)
                }).FirstOrDefaultAsync();
            if (check == null) return NotFound("The customer");
            if (!check.Type) return FieldError("complaintTypeId", "That complaint type is not in use.");
            if (!check.Receipt)
                return FieldError("receiptNo", $"OR {receiptNo} is not one of this customer's sales.");

            var a = u.Actor();
            var row = new Complaint
            {
                BranchId = a.BranchId, CustomerId = body.CustomerId, ComplaintTypeId = body.ComplaintTypeId,
                Priority = priority, Details = body.Details.Trim(), Status = ComplaintStatus.Open, ReceiptNo = receiptNo,
                CreatedAt = sync?.CreatedAt ?? StoreClock.Now, CreatedBy = a.UserId, CreatedByName = a.Name,
                SyncedAt = sync?.SyncedAt, ClientRowId = sync?.ClientRowId   // set when it arrived through sync (Revisions R1)
            };
            db.Complaints.Add(row);
            await db.SaveChangesAsync();
            await RecordChangeAsync(db, StatusChangeKinds.Complaint, row.ComplaintId, null, ComplaintStatus.Open, null, a, sync);
            return Results.Created($"/tenant/complaints/{row.ComplaintId}",
                sync != null ? null : await db.Complaints.AsNoTracking().Where(x => x.ComplaintId == row.ComplaintId).Select(ComplaintDto).FirstAsync());   // sync reads only the status
        }

        /// <summary>The save behind POST /feedback, also used by POST /tenant/sync with a SyncStamp (Revisions R1).</summary>
        public static async Task<IResult> SaveFeedbackAsync(FeedbackSave body, ITenantDbContextFactory f, ClaimsPrincipal u, SyncStamp? sync)
        {
            await using var db = await f.OpenAsync(u);
            return await SaveFeedbackAsync(body, db, u, sync);
        }

        /// <summary>The same save on a context the caller owns (POST /tenant/sync runs a whole batch on one, PERF-11).</summary>
        public static async Task<IResult> SaveFeedbackAsync(FeedbackSave body, TenantCrmDbContext db, ClaimsPrincipal u, SyncStamp? sync)
        {
            if (body.Rating < 1 || body.Rating > 5) return FieldError("rating", "The rating must be from 1 to 5.");
            if (body.Comment is { Length: > 500 }) return FieldError("comment", "Comment: 500 characters or fewer.");
            if (!await db.Customers.AnyAsync(c => c.CustomerId == body.CustomerId && c.IsActive)) return NotFound("The customer");
            var a = u.Actor();
            var row = new Feedback
            {
                BranchId = a.BranchId, CustomerId = body.CustomerId, Rating = body.Rating, Comment = Clean(body.Comment),
                CreatedAt = sync?.CreatedAt ?? StoreClock.Now, CreatedBy = a.UserId, CreatedByName = a.Name,
                SyncedAt = sync?.SyncedAt, ClientRowId = sync?.ClientRowId   // set when it arrived through sync (Revisions R1)
            };
            db.Feedback.Add(row);
            await db.SaveChangesAsync();
            return Results.Created($"/tenant/feedback/{row.FeedbackId}",
                sync != null ? null : await db.Feedback.AsNoTracking().Where(x => x.FeedbackId == row.FeedbackId).Select(FeedbackDto).FirstAsync());   // sync reads only the status
        }

        /// <summary>
        /// Adds one step to a record's status history (saved at once). A record that arrived through sync (Revisions R1) gets
        /// its first step at the time it was made offline, marked as synced.
        /// </summary>
        public static async Task RecordChangeAsync(TenantCrmDbContext db, string kind, int id, string? from, string to, string? notes, Actor a,
            SyncStamp? sync = null)
        {
            AddChange(db, kind, id, from, to, notes, a, sync);
            await db.SaveChangesAsync();
        }

        /// <summary>The same step, not saved yet: for several steps saved together (PERF-12).</summary>
        public static void AddChange(TenantCrmDbContext db, string kind, int id, string? from, string to, string? notes, Actor a,
            SyncStamp? sync = null) =>
            db.StatusChanges.Add(new Aperture.domain.entities.StatusChange
            {
                RecordKind = kind, RecordId = id, FromStatus = from, ToStatus = to, Notes = notes,
                ChangedAt = sync?.CreatedAt ?? StoreClock.Now, ChangedBy = a.UserId, ChangedByName = a.Name, SyncedAt = sync?.SyncedAt
            });

        public static readonly Expression<Func<Inquiry, InquiryView>> InquiryDto = x => new InquiryView(
            x.InquiryId, x.CustomerId, x.Customer!.CustomerName, x.CategoryId, x.Category != null ? x.Category.Name : null,
            x.ProductId, x.Product != null ? x.Product.ProductName : null, x.Subject, x.Channel, x.Status, x.CreatedAt, x.CreatedByName, x.WaitlistStatus,
            x.ConvertedReceiptNo);

        public static readonly Expression<Func<Complaint, ComplaintView>> ComplaintDto = x => new ComplaintView(
            x.ComplaintId, x.CustomerId, x.Customer!.CustomerName, x.ComplaintTypeId, x.ComplaintType!.Name,
            x.Priority, x.Details, x.Status, x.ResolutionNotes, x.CreatedAt, x.CreatedByName, x.ResolvedAt, x.ResolvedByName, x.ReceiptNo);

        public static readonly Expression<Func<Feedback, FeedbackView>> FeedbackDto = x => new FeedbackView(
            x.FeedbackId, x.CustomerId, x.Customer!.CustomerName, x.Rating, x.Comment, x.CreatedAt, x.CreatedByName);

        private static readonly string[] InquirySortKeys = { "createdAt", "customerName", "status", "channel", "subject" };
        private static readonly string[] InteractionSortKeys = { "createdAt", "customerName", "kind", "status", "priority", "rating" };
        private static readonly string[] ComplaintSortKeys = { "createdAt", "customerName", "priority", "status", "resolvedAt", "openFirst" };
        private static readonly string[] FeedbackSortKeys = { "createdAt", "customerName", "rating" };

        public static void MapInteractionEndpoints(this RouteGroupBuilder tenant)
        {
            // ================= Inquiries (L1-R2, L1-R8) =================
            tenant.MapGet("/inquiries", async (string? q, int? customerId, string? status, DateTime? from, DateTime? to,
                int? branchId, int? page, int? size, string? sortBy, string? sortDir, ITenantDbContextFactory f, ClaimsPrincipal u, CancellationToken ct) =>
            {
                if (!TryParseSort(sortBy, sortDir, InquirySortKeys, true, out var sort, out var sortErr)) return sortErr!;
                if (from != null && to != null && from.Value.Date > to.Value.Date)
                    return FieldError("from", "The start date must be on or before the end date.");
                await using var db = await f.OpenAsync(u);
                var (scopeBranch, scopeErr) = await ResolveBranchScopeAsync(db, u, branchId, ct);
                if (scopeErr != null) return scopeErr;
                var query = db.Inquiries.AsNoTracking().Where(x => customerId == null || x.CustomerId == customerId);
                if (scopeBranch != null) query = query.Where(x => x.BranchId == scopeBranch.Value);
                if (from != null) query = query.Where(x => x.CreatedAt >= from.Value.Date);
                if (to != null) { var end = to.Value.Date.AddDays(1); query = query.Where(x => x.CreatedAt < end); }
                if (Clean(status) is string s) query = query.Where(x => x.Status == s);
                if (Clean(q) is string term) query = query.Where(x => x.Subject.Contains(term) || x.Customer!.CustomerName.Contains(term));
                var ordered = sort.Key switch
                {
                    "customerName" => sort.Descending ? query.OrderByDescending(x => x.Customer!.CustomerName).ThenByDescending(x => x.InquiryId) : query.OrderBy(x => x.Customer!.CustomerName).ThenBy(x => x.InquiryId),
                    "status" => sort.Descending ? query.OrderByDescending(x => x.Status).ThenByDescending(x => x.CreatedAt) : query.OrderBy(x => x.Status).ThenByDescending(x => x.CreatedAt),
                    "channel" => sort.Descending ? query.OrderByDescending(x => x.Channel).ThenByDescending(x => x.CreatedAt) : query.OrderBy(x => x.Channel).ThenByDescending(x => x.CreatedAt),
                    "subject" => sort.Descending ? query.OrderByDescending(x => x.Subject).ThenByDescending(x => x.InquiryId) : query.OrderBy(x => x.Subject).ThenBy(x => x.InquiryId),
                    "createdAt" => sort.Descending ? query.OrderByDescending(x => x.CreatedAt) : query.OrderBy(x => x.CreatedAt),
                    _ => sort.Descending ? query.OrderByDescending(x => x.CreatedAt) : query.OrderBy(x => x.CreatedAt)
                };
                return Results.Ok(await ordered.Select(InquiryDto).ToPagedAsync(page, size, ct));
            });

            // Optional pipeline / kanban summary grouped by InquiryStatus (Phase 1 plan §4.3 F).
            tenant.MapGet("/inquiries/board", async (int? branchId, DateTime? from, DateTime? to, string? q, int? limit,
                ITenantDbContextFactory f, ClaimsPrincipal u, CancellationToken ct) =>
            {
                if (from != null && to != null && from.Value.Date > to.Value.Date)
                    return BadRequest("The start date must be on or before the end date.");
                var cap = Math.Clamp(limit ?? 15, 1, 50);
                await using var db = await f.OpenAsync(u);
                var (scopeBranch, scopeErr) = await ResolveBranchScopeAsync(db, u, branchId, ct);
                if (scopeErr != null) return scopeErr;

                var query = db.Inquiries.AsNoTracking().AsQueryable();
                if (scopeBranch != null) query = query.Where(x => x.BranchId == scopeBranch.Value);
                if (from != null) query = query.Where(x => x.CreatedAt >= from.Value.Date);
                if (to != null) { var end = to.Value.Date.AddDays(1); query = query.Where(x => x.CreatedAt < end); }
                if (Clean(q) is string term) query = query.Where(x => x.Subject.Contains(term) || x.Customer!.CustomerName.Contains(term));

                await using var db2 = await f.OpenAsync(u);
                var q2 = db2.Inquiries.AsNoTracking().AsQueryable();
                if (scopeBranch != null) q2 = q2.Where(x => x.BranchId == scopeBranch.Value);
                if (from != null) q2 = q2.Where(x => x.CreatedAt >= from.Value.Date);
                if (to != null) { var end = to.Value.Date.AddDays(1); q2 = q2.Where(x => x.CreatedAt < end); }
                if (Clean(q) is string term2) q2 = q2.Where(x => x.Subject.Contains(term2) || x.Customer!.CustomerName.Contains(term2));

                var countsTask = query.GroupBy(x => x.Status)
                    .Select(g => new { Status = g.Key, Count = g.Count() })
                    .ToDictionaryAsync(x => x.Status, x => x.Count, ct);
                var recentTask = q2.OrderByDescending(x => x.CreatedAt)
                    .Select(x => new
                    {
                        x.Status,
                        Card = new InquiryBoardCard(x.InquiryId, x.CustomerId, x.Customer!.CustomerName, x.Subject, x.Channel,
                            x.Category != null ? x.Category.Name : null, x.Product != null ? x.Product.ProductName : null,
                            x.CreatedAt, x.CreatedByName, x.BranchId)
                    })
                    .Take(cap * InquiryStatus.All.Length * 2)
                    .ToListAsync(ct);
                await Task.WhenAll(countsTask, recentTask);

                var counts = await countsTask;
                var grouped = (await recentTask).GroupBy(x => x.Status).ToDictionary(g => g.Key, g => g.Select(x => x.Card).Take(cap).ToList());
                var columns = InquiryStatus.All.Select(st => new InquiryBoardColumn(
                    st,
                    counts.TryGetValue(st, out var n) ? n : 0,
                    grouped.TryGetValue(st, out var list) ? list : new List<InquiryBoardCard>())).ToList();
                return Results.Ok(new InquiryBoardResponse(scopeBranch, from?.Date, to?.Date, columns.Sum(c => c.Total), columns));
            });

            // Interaction log history: inquiries, complaints and feedback in one list (UI Guide P2).
            // overdueOnly: complaints not resolved within the store's time limit (Store settings, default 7 days).
            tenant.MapGet("/interactions", async (string? q, string? type, string? status, int? customerId, int? branchId, DateTime? from, DateTime? to,
                bool? overdueOnly, int? categoryId, string? complaintType, int? page, int? size,
                string? sortBy, string? sortDir, ITenantDbContextFactory f, ClaimsPrincipal u, CancellationToken ct) =>
            {
                if (!TryParseSort(sortBy, sortDir, InteractionSortKeys, true, out var sort, out var sortErr)) return sortErr!;
                await using var db = await f.OpenAsync(u);
                var (scopeBranch, scopeErr) = await ResolveBranchScopeAsync(db, u, branchId, ct);
                if (scopeErr != null) return scopeErr;
                await using var countDb = await f.OpenAsync(u);
                var overdueBefore = overdueOnly == true
                    ? StoreClock.Now.AddDays(-(await SettingsEndpoints.GetAsync(db)).ComplaintTimeLimitDays)
                    : DateTime.MinValue;
                return Results.Ok(await TenantApi.ToPagedAsync(Build(countDb), Build(db), page, size, ct));

                IQueryable<InteractionRow> Build(TenantCrmDbContext ctx)
                {
                    var effectiveType = type;
                    // Same anonymous shape in all three, so EF can UNION them in SQL.
                    var inqBase = ctx.Inquiries.AsNoTracking().Where(x => scopeBranch == null || x.BranchId == scopeBranch.Value);
                    var cmpBase = ctx.Complaints.AsNoTracking().Where(x => scopeBranch == null || x.BranchId == scopeBranch.Value);
                    var fbBase = ctx.Feedback.AsNoTracking().Where(x => scopeBranch == null || x.BranchId == scopeBranch.Value);
                    var inquiries = inqBase.Select(x => new
                    {
                        Kind = "Inquiry", Id = x.InquiryId, x.CustomerId, x.Customer!.CustomerName, Details = x.Subject,
                        Topic = x.Product != null ? x.Product.ProductName : (x.Category != null ? x.Category.Name : ""),
                        x.Status, Priority = "", x.CreatedAt, x.CreatedByName, Rating = (byte)0
                    });
                    var complaints = cmpBase.Select(x => new
                    {
                        Kind = "Complaint", Id = x.ComplaintId, x.CustomerId, x.Customer!.CustomerName, x.Details,
                        Topic = x.ComplaintType!.Name, x.Status, x.Priority, x.CreatedAt, x.CreatedByName, Rating = (byte)0
                    });
                    var feedback = fbBase.Select(x => new
                    {
                        Kind = "Feedback", Id = x.FeedbackId, x.CustomerId, x.Customer!.CustomerName, Details = x.Comment ?? "",
                        Topic = "", Status = "Recorded", Priority = "", x.CreatedAt, x.CreatedByName, x.Rating
                    });

                    if (overdueOnly == true)
                    {
                        complaints = cmpBase.Where(x => x.Status != ComplaintStatus.Resolved && x.CreatedAt < overdueBefore).Select(x => new
                        {
                            Kind = "Complaint", Id = x.ComplaintId, x.CustomerId, x.Customer!.CustomerName, x.Details,
                            Topic = x.ComplaintType!.Name, x.Status, x.Priority, x.CreatedAt, x.CreatedByName, Rating = (byte)0
                        });
                        effectiveType = "Complaint";
                    }
                    // the dashboard's click-through (Lab 2, Phase 13): Graph 2 by inquiry category, Graph 3 by complaint type
                    if (categoryId != null)
                    {
                        inquiries = inqBase.Where(x => x.CategoryId == categoryId).Select(x => new
                        {
                            Kind = "Inquiry", Id = x.InquiryId, x.CustomerId, x.Customer!.CustomerName, Details = x.Subject,
                            Topic = x.Product != null ? x.Product.ProductName : (x.Category != null ? x.Category.Name : ""),
                            x.Status, Priority = "", x.CreatedAt, x.CreatedByName, Rating = (byte)0
                        });
                        effectiveType = "Inquiry";
                    }
                    if (Clean(complaintType) is string ctName)
                    {
                        complaints = complaints.Where(x => x.Topic == ctName);
                        effectiveType = "Complaint";
                    }
                    var rows = Clean(effectiveType) switch
                    {
                        "Inquiry" => inquiries,
                        "Complaint" => complaints,
                        "Feedback" => feedback,
                        _ => inquiries.Concat(complaints).Concat(feedback)
                    };
                    if (customerId != null) rows = rows.Where(r => r.CustomerId == customerId);
                    if (from != null) rows = rows.Where(r => r.CreatedAt >= from.Value.Date);
                    if (to != null) { var end = to.Value.Date.AddDays(1); rows = rows.Where(r => r.CreatedAt < end); }
                    if (Clean(status) is string st) rows = rows.Where(r => r.Status == st);
                    if (Clean(q) is string term)
                        rows = rows.Where(r => r.CustomerName.Contains(term) || r.Details.Contains(term) || r.Topic.Contains(term));
                    var ordered = sort.Key switch
                    {
                        "customerName" => sort.Descending ? rows.OrderByDescending(r => r.CustomerName).ThenByDescending(r => r.CreatedAt) : rows.OrderBy(r => r.CustomerName).ThenByDescending(r => r.CreatedAt),
                        "kind" => sort.Descending ? rows.OrderByDescending(r => r.Kind).ThenByDescending(r => r.CreatedAt) : rows.OrderBy(r => r.Kind).ThenByDescending(r => r.CreatedAt),
                        "status" => sort.Descending ? rows.OrderByDescending(r => r.Status).ThenByDescending(r => r.CreatedAt) : rows.OrderBy(r => r.Status).ThenByDescending(r => r.CreatedAt),
                        "priority" => sort.Descending ? rows.OrderByDescending(r => r.Priority).ThenByDescending(r => r.CreatedAt) : rows.OrderBy(r => r.Priority).ThenByDescending(r => r.CreatedAt),
                        "rating" => sort.Descending ? rows.OrderByDescending(r => r.Rating).ThenByDescending(r => r.CreatedAt) : rows.OrderBy(r => r.Rating).ThenByDescending(r => r.CreatedAt),
                        "createdAt" => sort.Descending ? rows.OrderByDescending(r => r.CreatedAt) : rows.OrderBy(r => r.CreatedAt),
                        _ => sort.Descending ? rows.OrderByDescending(r => r.CreatedAt) : rows.OrderBy(r => r.CreatedAt)
                    };
                    return ordered.Select(r => new InteractionRow(r.Kind, r.Id, r.CustomerId, r.CustomerName, r.Details, r.Topic,
                        r.Status, r.Priority, r.CreatedAt, r.CreatedByName, r.Rating));
                }
            });

            tenant.MapPost("/inquiries", (InquirySave body, ITenantDbContextFactory f, ClaimsPrincipal u) => SaveInquiryAsync(body, f, u, null));

            tenant.MapPut("/inquiries/{id:int}/status", async (int id, StatusChange body, ITenantDbContextFactory f, ClaimsPrincipal u) =>
            {
                if (!InquiryStatus.All.Contains(body.Status)) return BadRequest("Unknown inquiry status.");
                await using var db = await f.OpenAsync(u);
                var row = await db.Inquiries.FindAsync(id);
                if (row == null) return NotFound("The inquiry");
                // Converted and Closed are final; "Mark converted" (plan 5.3) records that the customer bought.
                if (row.Status == InquiryStatus.Converted || row.Status == InquiryStatus.Closed)
                    return Conflict($"This inquiry is already {row.Status}.");
                if (body.Status == row.Status) return Conflict($"This inquiry is already {row.Status}.");
                var previous = row.Status;
                if (body.Status == InquiryStatus.WaitingForStock && row.ProductId == null)
                    return FieldError("status", "Only an inquiry about a listed product can wait for stock.");
                var convertedReceiptNo = Clean(body.ConvertedReceiptNo);
                if (convertedReceiptNo != null)
                {
                    if (body.Status != InquiryStatus.Converted)
                        return FieldError("convertedReceiptNo", "A receipt number can only be linked when marking an inquiry Converted.");
                    if (convertedReceiptNo.Length > 20)
                        return FieldError("convertedReceiptNo", "Receipt number: 20 characters or fewer.");
                    if (!await db.Purchases.AsNoTracking().AnyAsync(p => p.ReceiptNo == convertedReceiptNo && p.CustomerId == row.CustomerId && !p.IsVoided))
                        return FieldError("convertedReceiptNo", $"OR {convertedReceiptNo} is not a recorded sale for this customer.");
                    row.ConvertedReceiptNo = convertedReceiptNo;
                }
                row.Status = body.Status;
                // Keep the waitlist entry in step: waiting again puts it back on the list; closing it ends the wait.
                if (body.Status == InquiryStatus.WaitingForStock && row.WaitlistStatus is null or WaitlistStatus.NotInterested)
                {
                    row.WaitlistStatus = WaitlistStatus.Waiting;
                    row.WaitlistUpdatedAt = StoreClock.Now;
                }
                else if (body.Status != InquiryStatus.WaitingForStock && row.WaitlistStatus is WaitlistStatus.Waiting or WaitlistStatus.Contacted)
                {
                    row.WaitlistStatus = body.Status == InquiryStatus.Converted ? WaitlistStatus.Sold : WaitlistStatus.NotInterested;
                    row.WaitlistUpdatedAt = StoreClock.Now;
                }
                await db.SaveChangesAsync();
                await RecordChangeAsync(db, StatusChangeKinds.Inquiry, id, previous, body.Status, Clean(body.ResolutionNotes), u.Actor());
                return Results.Ok(await db.Inquiries.AsNoTracking().Where(x => x.InquiryId == id).Select(InquiryDto).FirstAsync());
            });

            // ================= Complaints (L1-R3) =================
            tenant.MapGet("/complaints", async (string? q, int? customerId, bool? openOnly, DateTime? from, DateTime? to,
                string? sort, int? branchId, int? page, int? size, string? sortBy, string? sortDir,
                ITenantDbContextFactory f, ClaimsPrincipal u, CancellationToken ct) =>
            {
                var effectiveSortBy = sortBy;
                var effectiveSortDir = sortDir;
                if (Clean(sort) is string sortAlias)
                {
                    if (sortAlias.Equals("openFirst", StringComparison.OrdinalIgnoreCase))
                    {
                        effectiveSortBy ??= "openFirst";
                        effectiveSortDir ??= "desc";
                    }
                    else return FieldError("sort", "Unknown sort option. Allowed: openFirst.");
                }
                if (!TryParseSort(effectiveSortBy, effectiveSortDir, ComplaintSortKeys, true, out var sortReq, out var sortErr)) return sortErr!;
                if (from != null && to != null && from.Value.Date > to.Value.Date)
                    return FieldError("from", "The start date must be on or before the end date.");
                await using var db = await f.OpenAsync(u);
                var (scopeBranch, scopeErr) = await ResolveBranchScopeAsync(db, u, branchId, ct);
                if (scopeErr != null) return scopeErr;
                var query = db.Complaints.AsNoTracking()
                    .Where(x => customerId == null || x.CustomerId == customerId)
                    .Where(x => openOnly != true || x.Status != ComplaintStatus.Resolved);
                if (scopeBranch != null) query = query.Where(x => x.BranchId == scopeBranch.Value);
                if (from != null) query = query.Where(x => x.CreatedAt >= from.Value.Date);
                if (to != null) { var end = to.Value.Date.AddDays(1); query = query.Where(x => x.CreatedAt < end); }
                if (Clean(q) is string term) query = query.Where(x => x.Details.Contains(term) || x.Customer!.CustomerName.Contains(term));
                var ordered = sortReq.Key switch
                {
                    "customerName" => sortReq.Descending ? query.OrderByDescending(x => x.Customer!.CustomerName).ThenByDescending(x => x.ComplaintId) : query.OrderBy(x => x.Customer!.CustomerName).ThenBy(x => x.ComplaintId),
                    "priority" => sortReq.Descending
                        ? query.OrderByDescending(x => x.Priority == ComplaintPriority.High ? 3 : x.Priority == ComplaintPriority.Medium ? 2 : 1).ThenByDescending(x => x.CreatedAt)
                        : query.OrderBy(x => x.Priority == ComplaintPriority.High ? 3 : x.Priority == ComplaintPriority.Medium ? 2 : 1).ThenByDescending(x => x.CreatedAt),
                    "status" => sortReq.Descending ? query.OrderByDescending(x => x.Status).ThenByDescending(x => x.CreatedAt) : query.OrderBy(x => x.Status).ThenByDescending(x => x.CreatedAt),
                    "resolvedAt" => sortReq.Descending ? query.OrderByDescending(x => x.ResolvedAt).ThenByDescending(x => x.ComplaintId) : query.OrderBy(x => x.ResolvedAt).ThenBy(x => x.ComplaintId),
                    "openFirst" => sortReq.Descending
                        ? query.OrderByDescending(x => x.Status == ComplaintStatus.Resolved ? 0 : 1).ThenByDescending(x => x.CreatedAt)
                        : query.OrderBy(x => x.Status == ComplaintStatus.Resolved ? 1 : 0).ThenByDescending(x => x.CreatedAt),
                    "createdAt" => sortReq.Descending ? query.OrderByDescending(x => x.CreatedAt) : query.OrderBy(x => x.CreatedAt),
                    _ => sortReq.Descending ? query.OrderByDescending(x => x.CreatedAt) : query.OrderBy(x => x.CreatedAt)
                };
                return Results.Ok(await ordered.Select(ComplaintDto).ToPagedAsync(page, size, ct));
            });

            tenant.MapGet("/complaints/{id:int}", async (int id, ITenantDbContextFactory f, ClaimsPrincipal u) =>
            {
                await using var db = await f.OpenAsync(u);
                var row = await db.Complaints.AsNoTracking().Where(x => x.ComplaintId == id).Select(ComplaintDto).FirstOrDefaultAsync();
                return row == null ? NotFound("The complaint") : Results.Ok(row);
            });

            tenant.MapGet("/inquiries/{id:int}", async (int id, ITenantDbContextFactory f, ClaimsPrincipal u) =>
            {
                await using var db = await f.OpenAsync(u);
                var row = await db.Inquiries.AsNoTracking().Where(x => x.InquiryId == id).Select(InquiryDto).FirstOrDefaultAsync();
                return row == null ? NotFound("The inquiry") : Results.Ok(row);
            });

            tenant.MapPost("/complaints", (ComplaintSave body, ITenantDbContextFactory f, ClaimsPrincipal u) => SaveComplaintAsync(body, f, u, null));

            // Staff resolve Low and Medium (first-contact resolution); only a Manager resolves High.
            // Staff escalate a High complaint by setting it to In Progress.
            tenant.MapPut("/complaints/{id:int}/status", async (int id, StatusChange body, ITenantDbContextFactory f, ClaimsPrincipal u) =>
            {
                if (!ComplaintStatus.All.Contains(body.Status)) return BadRequest("Status must be Open, In Progress or Resolved.");
                await using var db = await f.OpenAsync(u);
                var row = await db.Complaints.FindAsync(id);
                if (row == null) return NotFound("The complaint");
                if (row.Status == ComplaintStatus.Resolved) return Conflict("This complaint is already resolved.");
                if (body.Status == row.Status) return Conflict($"This complaint is already {row.Status}.");
                var before = row.Status;

                if (body.Status == ComplaintStatus.Resolved)
                {
                    if (row.Priority == ComplaintPriority.High && !u.IsInRole(AppRoles.Manager))
                        return Forbidden("A High priority complaint must be resolved by a Manager. Set it to In Progress to escalate it.");
                    if (!u.IsInRole(AppRoles.Manager) && !u.IsInRole(AppRoles.Staff))
                        return Forbidden("Only Staff and Managers resolve complaints.");
                    if (string.IsNullOrWhiteSpace(body.ResolutionNotes))
                        return BadRequest("Enter resolution notes before resolving.");
                    var a = u.Actor();
                    row.ResolvedAt = StoreClock.Now;
                    row.ResolvedBy = a.UserId;
                    row.ResolvedByName = a.Name;
                }
                if (Clean(body.ResolutionNotes) is string notes)
                {
                    if (notes.Length > 500) return BadRequest("Resolution notes: 500 characters or fewer.");
                    row.ResolutionNotes = notes;
                }
                row.Status = body.Status;
                await db.SaveChangesAsync();
                await RecordChangeAsync(db, StatusChangeKinds.Complaint, id, before, body.Status, Clean(body.ResolutionNotes), u.Actor());
                return Results.Ok(await db.Complaints.AsNoTracking().Where(x => x.ComplaintId == id).Select(ComplaintDto).FirstAsync());
            });

            // ================= Feedback (L1-R4) =================
            tenant.MapGet("/feedback", async (string? q, int? customerId, DateTime? from, DateTime? to, string? sort,
                int? branchId, int? page, int? size, string? sortBy, string? sortDir,
                ITenantDbContextFactory f, ClaimsPrincipal u, CancellationToken ct) =>
            {
                var effectiveSortBy = sortBy;
                var effectiveSortDir = sortDir;
                if (Clean(sort) is string sortAlias)
                {
                    if (sortAlias.Equals("ratingAsc", StringComparison.OrdinalIgnoreCase))
                    {
                        effectiveSortBy ??= "rating";
                        effectiveSortDir ??= "asc";
                    }
                    else return FieldError("sort", "Unknown sort option. Allowed: ratingAsc.");
                }
                if (!TryParseSort(effectiveSortBy, effectiveSortDir, FeedbackSortKeys, true, out var sortReq, out var sortErr)) return sortErr!;
                if (from != null && to != null && from.Value.Date > to.Value.Date)
                    return FieldError("from", "The start date must be on or before the end date.");
                await using var db = await f.OpenAsync(u);
                var (scopeBranch, scopeErr) = await ResolveBranchScopeAsync(db, u, branchId, ct);
                if (scopeErr != null) return scopeErr;
                var query = db.Feedback.AsNoTracking().Where(x => customerId == null || x.CustomerId == customerId);
                if (scopeBranch != null) query = query.Where(x => x.BranchId == scopeBranch.Value);
                if (from != null) query = query.Where(x => x.CreatedAt >= from.Value.Date);
                if (to != null) { var end = to.Value.Date.AddDays(1); query = query.Where(x => x.CreatedAt < end); }
                if (Clean(q) is string term) query = query.Where(x => (x.Comment != null && x.Comment.Contains(term)) || x.Customer!.CustomerName.Contains(term));
                var ordered = sortReq.Key switch
                {
                    "customerName" => sortReq.Descending ? query.OrderByDescending(x => x.Customer!.CustomerName).ThenByDescending(x => x.FeedbackId) : query.OrderBy(x => x.Customer!.CustomerName).ThenBy(x => x.FeedbackId),
                    "rating" => sortReq.Descending ? query.OrderByDescending(x => x.Rating).ThenByDescending(x => x.CreatedAt) : query.OrderBy(x => x.Rating).ThenByDescending(x => x.CreatedAt),
                    "createdAt" => sortReq.Descending ? query.OrderByDescending(x => x.CreatedAt) : query.OrderBy(x => x.CreatedAt),
                    _ => sortReq.Descending ? query.OrderByDescending(x => x.CreatedAt) : query.OrderBy(x => x.CreatedAt)
                };
                return Results.Ok(await ordered.Select(FeedbackDto).ToPagedAsync(page, size, ct));
            });

            tenant.MapGet("/feedback/{id:int}", async (int id, ITenantDbContextFactory f, ClaimsPrincipal u) =>
            {
                await using var db = await f.OpenAsync(u);
                var row = await db.Feedback.AsNoTracking().Where(x => x.FeedbackId == id).Select(FeedbackDto).FirstOrDefaultAsync();
                return row == null ? NotFound("The feedback") : Results.Ok(row);
            });

            // An inquiry's or a complaint's status history, oldest first (the interaction panel, plan 5.8).
            tenant.MapGet("/interactions/{kind}/{id:int}/changes", async (string kind, int id, ITenantDbContextFactory f, ClaimsPrincipal u) =>
            {
                var k = string.Equals(kind, "complaint", StringComparison.OrdinalIgnoreCase) ? StatusChangeKinds.Complaint
                    : string.Equals(kind, "inquiry", StringComparison.OrdinalIgnoreCase) ? StatusChangeKinds.Inquiry : null;
                if (k == null) return BadRequest("kind must be inquiry or complaint.");
                await using var db = await f.OpenAsync(u);
                return Results.Ok(await db.StatusChanges.AsNoTracking().Where(c => c.RecordKind == k && c.RecordId == id)
                    .OrderBy(c => c.ChangedAt).ThenBy(c => c.StatusChangeId).Take(200)
                    .Select(c => new StatusChangeView(c.FromStatus, c.ToStatus, c.Notes, c.ChangedAt, c.ChangedByName)).ToListAsync());
            });

            tenant.MapPost("/feedback", (FeedbackSave body, ITenantDbContextFactory f, ClaimsPrincipal u) => SaveFeedbackAsync(body, f, u, null));
        }
    }
}
