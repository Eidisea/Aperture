using Aperture.Domain.Entities;
using Aperture.Domain.Interfaces;
using Aperture.Domain.Models.Common;
using Aperture.Domain.Models.Interactions;
using Aperture.Domain.Rules;
using Aperture.Infrastructure.Data;
using Aperture.Infrastructure.Tenancy;
using Aperture.Infrastructure.Time;
using Microsoft.EntityFrameworkCore;
using static Aperture.Infrastructure.Repositories.RepoHelpers;
using static Aperture.Infrastructure.Repositories.SharedQueryHelpers;
using StatusChangeRequest = Aperture.Domain.Models.Interactions.StatusChange;

namespace Aperture.Infrastructure.Repositories
{
    public sealed class InteractionRepository : IInteractionRepository
    {
        private readonly ITenantDbContextFactory _factory;

        public InteractionRepository(ITenantDbContextFactory factory) => _factory = factory;

        public async Task<RepoResult<InquiryView?>> CreateInquiryAsync(int companyId, Actor actor, InquirySave body, SyncStamp? sync = null)
        {
            await using var db = await _factory.CreateAsync(companyId);
            return await SaveInquiryCoreAsync(body, db, actor, sync);
        }

        public async Task<RepoResult<ComplaintView?>> CreateComplaintAsync(int companyId, Actor actor, ComplaintSave body, SyncStamp? sync = null)
        {
            await using var db = await _factory.CreateAsync(companyId);
            return await SaveComplaintCoreAsync(body, db, actor, sync);
        }

        public async Task<RepoResult<FeedbackView?>> CreateFeedbackAsync(int companyId, Actor actor, FeedbackSave body, SyncStamp? sync = null)
        {
            await using var db = await _factory.CreateAsync(companyId);
            return await SaveFeedbackCoreAsync(body, db, actor, sync);
        }

        public static async Task<RepoResult<InquiryView?>> SaveInquiryCoreAsync(InquirySave body, TenantCrmDbContext db, Actor a, SyncStamp? sync)
        {
            var status = Clean(body.Status) ?? InquiryStatus.Open;
            if (string.IsNullOrWhiteSpace(body.Subject) || body.Subject.Trim().Length > 150)
                return RepoResult<InquiryView?>.Fail(RepoErrors.Field("subject", "Enter what the customer asked about (150 characters or fewer)."));
            if (!InquiryChannels.All.Contains(body.Channel))
                return RepoResult<InquiryView?>.Fail(RepoErrors.Field("channel", "Choose a channel: Walk-in, Phone, Chat or Email."));
            if (!InquiryStatus.All.Contains(status))
                return RepoResult<InquiryView?>.Fail(RepoErrors.Field("status", "Unknown inquiry status."));
            if (status == InquiryStatus.WaitingForStock && body.ProductId == null)
                return RepoResult<InquiryView?>.Fail(RepoErrors.Field("productId", "Choose the product the customer is waiting for."));
            if (status == InquiryStatus.Converted)
                return RepoResult<InquiryView?>.Fail(RepoErrors.Field("status", "An inquiry becomes Converted automatically when the customer buys the item."));

            var check = await db.Customers.AsNoTracking().Where(c => c.CustomerId == body.CustomerId && c.IsActive)
                .Select(c => new
                {
                    Category = body.CategoryId == null || db.ProductCategories.Any(k => k.CategoryId == body.CategoryId && k.IsActive),
                    Product = body.ProductId == null || db.Products.Any(p => p.ProductId == body.ProductId && p.IsActive)
                }).FirstOrDefaultAsync();
            if (check == null) return RepoResult<InquiryView?>.Fail(RepoErrors.NotFound("The customer"));
            if (!check.Category) return RepoResult<InquiryView?>.Fail(RepoErrors.BadRequest("That category is not in use."));
            if (!check.Product) return RepoResult<InquiryView?>.Fail(RepoErrors.BadRequest("That product is not in use."));

            var row = new Inquiry
            {
                BranchId = a.BranchId, CustomerId = body.CustomerId, CategoryId = body.CategoryId, ProductId = body.ProductId,
                Subject = body.Subject.Trim(), Channel = body.Channel, Status = status,
                CreatedAt = sync?.CreatedAt ?? StoreClock.Now, CreatedBy = a.UserId,
                SyncedAt = sync?.SyncedAt, ClientRowId = sync?.ClientRowId
            };
            if (status == InquiryStatus.WaitingForStock)
            {
                row.WaitlistStatus = WaitlistStatus.Waiting;
                row.WaitlistUpdatedAt = row.CreatedAt;
            }
            db.Inquiries.Add(row);
            await db.SaveChangesAsync();
            await RecordStatusChangeAsync(db, StatusChangeKinds.Inquiry, row.InquiryId, null, status, null, a, sync);
            var view = sync != null ? null : await db.Inquiries.AsNoTracking().Where(x => x.InquiryId == row.InquiryId).Select(InquiryDto).FirstAsync();
            return RepoResult<InquiryView?>.Ok(view);
        }

        public static async Task<RepoResult<ComplaintView?>> SaveComplaintCoreAsync(ComplaintSave body, TenantCrmDbContext db, Actor a, SyncStamp? sync)
        {
            var priority = Clean(body.Priority) ?? ComplaintPriority.Medium;
            if (!ComplaintPriority.All.Contains(priority))
                return RepoResult<ComplaintView?>.Fail(RepoErrors.Field("priority", "Choose a priority: Low, Medium or High."));
            if (string.IsNullOrWhiteSpace(body.Details) || body.Details.Trim().Length > 500)
                return RepoResult<ComplaintView?>.Fail(RepoErrors.Field("details", "Describe the complaint (500 characters or fewer)."));
            var receiptNo = Clean(body.ReceiptNo);
            var check = await db.Customers.AsNoTracking().Where(c => c.CustomerId == body.CustomerId && c.IsActive)
                .Select(c => new
                {
                    Type = db.ComplaintTypes.Any(t => t.ComplaintTypeId == body.ComplaintTypeId && t.IsActive),
                    ReceiptId = receiptNo == null ? (int?)null
                        : db.Receipts.Where(r => r.ReceiptNo == receiptNo && r.CustomerId == c.CustomerId).Select(r => (int?)r.ReceiptId).FirstOrDefault()
                }).FirstOrDefaultAsync();
            if (check == null) return RepoResult<ComplaintView?>.Fail(RepoErrors.NotFound("The customer"));
            if (!check.Type) return RepoResult<ComplaintView?>.Fail(RepoErrors.Field("complaintTypeId", "That complaint type is not in use."));
            if (receiptNo != null && check.ReceiptId == null) return RepoResult<ComplaintView?>.Fail(RepoErrors.Field("receiptNo", $"OR {receiptNo} is not one of this customer's sales."));

            var row = new Complaint
            {
                BranchId = a.BranchId, CustomerId = body.CustomerId, ComplaintTypeId = body.ComplaintTypeId,
                Priority = priority, Details = body.Details.Trim(), Status = ComplaintStatus.Open,
                ReceiptId = check.ReceiptId,
                CreatedAt = sync?.CreatedAt ?? StoreClock.Now, CreatedBy = a.UserId,
                SyncedAt = sync?.SyncedAt, ClientRowId = sync?.ClientRowId
            };
            db.Complaints.Add(row);
            await db.SaveChangesAsync();
            await RecordStatusChangeAsync(db, StatusChangeKinds.Complaint, row.ComplaintId, null, ComplaintStatus.Open, null, a, sync);
            var view = sync != null ? null : await db.Complaints.AsNoTracking().Where(x => x.ComplaintId == row.ComplaintId).Select(ComplaintDto).FirstAsync();
            return RepoResult<ComplaintView?>.Ok(view);
        }

        public static async Task<RepoResult<FeedbackView?>> SaveFeedbackCoreAsync(FeedbackSave body, TenantCrmDbContext db, Actor a, SyncStamp? sync)
        {
            if (body.Rating < 1 || body.Rating > 5)
                return RepoResult<FeedbackView?>.Fail(RepoErrors.Field("rating", "The rating must be from 1 to 5."));
            if (body.Comment is { Length: > 500 })
                return RepoResult<FeedbackView?>.Fail(RepoErrors.Field("comment", "Comment: 500 characters or fewer."));
            if (!await db.Customers.AnyAsync(c => c.CustomerId == body.CustomerId && c.IsActive))
                return RepoResult<FeedbackView?>.Fail(RepoErrors.NotFound("The customer"));

            var row = new Feedback
            {
                BranchId = a.BranchId, CustomerId = body.CustomerId, Rating = body.Rating, Comment = Clean(body.Comment),
                CreatedAt = sync?.CreatedAt ?? StoreClock.Now, CreatedBy = a.UserId,
                SyncedAt = sync?.SyncedAt, ClientRowId = sync?.ClientRowId
            };
            db.Feedback.Add(row);
            await db.SaveChangesAsync();
            var view = sync != null ? null : await db.Feedback.AsNoTracking().Where(x => x.FeedbackId == row.FeedbackId).Select(FeedbackDto).FirstAsync();
            return RepoResult<FeedbackView?>.Ok(view);
        }

        public async Task<RepoResult<Paged<InquiryView>>> ListInquiriesAsync(
            int companyId, Actor actor, string? q, int? customerId, string? status, DateTime? from, DateTime? to,
            int? branchId, int? page, int? size, SortRequest sort, CancellationToken ct = default)
        {
            await using var db = await _factory.CreateAsync(companyId);
            var (scopeBranch, scopeErr) = await ResolveBranchScopeAsync(db, actor, branchId, ct);
            if (scopeErr != null) return RepoResult<Paged<InquiryView>>.Fail(scopeErr);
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
            return RepoResult<Paged<InquiryView>>.Ok(await ordered.Select(InquiryDto).ToPagedAsync(page, size, ct));
        }

        public async Task<RepoResult<InquiryBoardResponse>> GetBoardAsync(
            int companyId, Actor actor, int? branchId, DateTime? from, DateTime? to, string? q, int cap, CancellationToken ct = default)
        {
            await using var db = await _factory.CreateAsync(companyId);
            var (scopeBranch, scopeErr) = await ResolveBranchScopeAsync(db, actor, branchId, ct);
            if (scopeErr != null) return RepoResult<InquiryBoardResponse>.Fail(scopeErr);

            IQueryable<Inquiry> Filter(TenantCrmDbContext ctx)
            {
                var query = ctx.Inquiries.AsNoTracking().AsQueryable();
                if (scopeBranch != null) query = query.Where(x => x.BranchId == scopeBranch.Value);
                if (from != null) query = query.Where(x => x.CreatedAt >= from.Value.Date);
                if (to != null) { var end = to.Value.Date.AddDays(1); query = query.Where(x => x.CreatedAt < end); }
                if (Clean(q) is string term) query = query.Where(x => x.Subject.Contains(term) || x.Customer!.CustomerName.Contains(term));
                return query;
            }

            await using var db2 = await _factory.CreateAsync(companyId);
            var countsTask = Filter(db).GroupBy(x => x.Status)
                .Select(g => new { Status = g.Key, Count = g.Count() })
                .ToDictionaryAsync(x => x.Status, x => x.Count, ct);
            var recentTask = Filter(db2).OrderByDescending(x => x.CreatedAt)
                .Select(x => new
                {
                    x.Status,
                    Card = new InquiryBoardCard(x.InquiryId, x.CustomerId, x.Customer!.CustomerName, x.Subject, x.Channel,
                        x.Category != null ? x.Category.Name : null, x.Product != null ? x.Product.ProductName : null,
                        x.CreatedAt, x.CreatedByUser != null ? x.CreatedByUser.FullName : "", x.BranchId)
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
            return RepoResult<InquiryBoardResponse>.Ok(new InquiryBoardResponse(scopeBranch, from?.Date, to?.Date, columns.Sum(c => c.Total), columns));
        }

        public async Task<RepoResult<Paged<InteractionRow>>> ListInteractionsAsync(
            int companyId, Actor actor, string? q, string? type, string? status, int? customerId, int? branchId,
            DateTime? from, DateTime? to, bool? overdueOnly, int? categoryId, string? complaintType,
            int? page, int? size, SortRequest sort, CancellationToken ct = default)
        {
            await using var db = await _factory.CreateAsync(companyId);
            var (scopeBranch, scopeErr) = await ResolveBranchScopeAsync(db, actor, branchId, ct);
            if (scopeErr != null) return RepoResult<Paged<InteractionRow>>.Fail(scopeErr);
            await using var countDb = await _factory.CreateAsync(companyId);
            var overdueBefore = overdueOnly == true
                ? StoreClock.Now.AddDays(-(await GetSettingsAsync(db)).ComplaintTimeLimitDays)
                : DateTime.MinValue;
            return RepoResult<Paged<InteractionRow>>.Ok(await PagingExtensions.ToPagedAsync(Build(countDb), Build(db), page, size, ct));

            IQueryable<InteractionRow> Build(TenantCrmDbContext ctx)
            {
                var effectiveType = type;
                var inqBase = ctx.Inquiries.AsNoTracking().Where(x => scopeBranch == null || x.BranchId == scopeBranch.Value);
                var cmpBase = ctx.Complaints.AsNoTracking().Where(x => scopeBranch == null || x.BranchId == scopeBranch.Value);
                var fbBase = ctx.Feedback.AsNoTracking().Where(x => scopeBranch == null || x.BranchId == scopeBranch.Value);
                var inquiries = inqBase.Select(x => new
                {
                    Kind = "Inquiry", Id = x.InquiryId, x.CustomerId, x.Customer!.CustomerName, Details = x.Subject,
                    Topic = x.Product != null ? x.Product.ProductName : (x.Category != null ? x.Category.Name : ""),
                    x.Status, Priority = "", x.CreatedAt,
                    CreatedByName = x.CreatedByUser != null ? x.CreatedByUser.FullName : "",
                    Rating = (byte)0
                });
                var complaints = cmpBase.Select(x => new
                {
                    Kind = "Complaint", Id = x.ComplaintId, x.CustomerId, x.Customer!.CustomerName, x.Details,
                    Topic = x.ComplaintType!.Name, x.Status, x.Priority, x.CreatedAt,
                    CreatedByName = x.CreatedByUser != null ? x.CreatedByUser.FullName : "",
                    Rating = (byte)0
                });
                var feedback = fbBase.Select(x => new
                {
                    Kind = "Feedback", Id = x.FeedbackId, x.CustomerId, x.Customer!.CustomerName, Details = x.Comment ?? "",
                    Topic = "", Status = "Recorded", Priority = "", x.CreatedAt,
                    CreatedByName = x.CreatedByUser != null ? x.CreatedByUser.FullName : "",
                    x.Rating
                });

                if (overdueOnly == true)
                {
                    complaints = cmpBase.Where(x => x.Status != ComplaintStatus.Resolved && x.CreatedAt < overdueBefore).Select(x => new
                    {
                        Kind = "Complaint", Id = x.ComplaintId, x.CustomerId, x.Customer!.CustomerName, x.Details,
                        Topic = x.ComplaintType!.Name, x.Status, x.Priority, x.CreatedAt,
                        CreatedByName = x.CreatedByUser != null ? x.CreatedByUser.FullName : "",
                        Rating = (byte)0
                    });
                    effectiveType = "Complaint";
                }
                if (categoryId != null)
                {
                    inquiries = inqBase.Where(x => x.CategoryId == categoryId).Select(x => new
                    {
                        Kind = "Inquiry", Id = x.InquiryId, x.CustomerId, x.Customer!.CustomerName, Details = x.Subject,
                        Topic = x.Product != null ? x.Product.ProductName : (x.Category != null ? x.Category.Name : ""),
                        x.Status, Priority = "", x.CreatedAt,
                        CreatedByName = x.CreatedByUser != null ? x.CreatedByUser.FullName : "",
                        Rating = (byte)0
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
        }

        public async Task<RepoResult<InquiryView>> UpdateInquiryStatusAsync(int companyId, Actor actor, int id, StatusChangeRequest body)
        {
            await using var db = await _factory.CreateAsync(companyId);
            var row = await db.Inquiries.FindAsync(id);
            if (row == null) return RepoResult<InquiryView>.Fail(RepoErrors.NotFound("The inquiry"));
            if (StatusRules.CheckInquiryTransition(row.Status, body.Status, row.ProductId, out var statusCode, out var field) is string err)
                return RepoResult<InquiryView>.Fail(field != null ? RepoErrors.Field(field, err, statusCode) : RepoErrors.Problem(statusCode, err));
            var previous = row.Status;
            var convertedReceiptNo = Clean(body.ConvertedReceiptNo);
            if (convertedReceiptNo != null)
            {
                if (body.Status != InquiryStatus.Converted)
                    return RepoResult<InquiryView>.Fail(RepoErrors.Field("convertedReceiptNo", "A receipt number can only be linked when marking an inquiry Converted."));
                if (convertedReceiptNo.Length > 20)
                    return RepoResult<InquiryView>.Fail(RepoErrors.Field("convertedReceiptNo", "Receipt number: 20 characters or fewer."));
                var receiptId = await db.Receipts.AsNoTracking()
                    .Where(r => r.ReceiptNo == convertedReceiptNo && r.CustomerId == row.CustomerId && r.Lines.Any(p => !p.IsVoided))
                    .Select(r => (int?)r.ReceiptId)
                    .FirstOrDefaultAsync();
                if (receiptId == null)
                    return RepoResult<InquiryView>.Fail(RepoErrors.Field("convertedReceiptNo", $"OR {convertedReceiptNo} is not a recorded sale for this customer."));
                row.ConvertedReceiptId = receiptId;
            }
            row.Status = body.Status;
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
            await RecordStatusChangeAsync(db, StatusChangeKinds.Inquiry, id, previous, body.Status, Clean(body.ResolutionNotes), actor);
            return RepoResult<InquiryView>.Ok(await db.Inquiries.AsNoTracking().Where(x => x.InquiryId == id).Select(InquiryDto).FirstAsync());
        }

        public async Task<RepoResult<Paged<ComplaintView>>> ListComplaintsAsync(
            int companyId, Actor actor, string? q, int? customerId, bool? openOnly, DateTime? from, DateTime? to,
            int? branchId, int? page, int? size, SortRequest sortReq, CancellationToken ct = default)
        {
            await using var db = await _factory.CreateAsync(companyId);
            var (scopeBranch, scopeErr) = await ResolveBranchScopeAsync(db, actor, branchId, ct);
            if (scopeErr != null) return RepoResult<Paged<ComplaintView>>.Fail(scopeErr);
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
            return RepoResult<Paged<ComplaintView>>.Ok(await ordered.Select(ComplaintDto).ToPagedAsync(page, size, ct));
        }

        public async Task<ComplaintView?> GetComplaintAsync(int companyId, int id)
        {
            await using var db = await _factory.CreateAsync(companyId);
            return await db.Complaints.AsNoTracking().Where(x => x.ComplaintId == id).Select(ComplaintDto).FirstOrDefaultAsync();
        }

        public async Task<InquiryView?> GetInquiryAsync(int companyId, int id)
        {
            await using var db = await _factory.CreateAsync(companyId);
            return await db.Inquiries.AsNoTracking().Where(x => x.InquiryId == id).Select(InquiryDto).FirstOrDefaultAsync();
        }

        public async Task<RepoResult<ComplaintView>> UpdateComplaintStatusAsync(int companyId, Actor actor, int id, StatusChangeRequest body)
        {
            await using var db = await _factory.CreateAsync(companyId);
            var row = await db.Complaints.FindAsync(id);
            if (row == null) return RepoResult<ComplaintView>.Fail(RepoErrors.NotFound("The complaint"));
            if (StatusRules.CheckComplaintTransition(row.Status, body.Status, row.Priority, actor.Role, body.ResolutionNotes, out var statusCode) is string err)
                return RepoResult<ComplaintView>.Fail(RepoErrors.Problem(statusCode, err));
            var before = row.Status;

            if (body.Status == ComplaintStatus.Resolved)
            {
                row.ResolvedAt = StoreClock.Now;
                row.ResolvedBy = actor.UserId;
            }
            if (Clean(body.ResolutionNotes) is string notes)
            {
                if (notes.Length > 500) return RepoResult<ComplaintView>.Fail(RepoErrors.BadRequest("Resolution notes: 500 characters or fewer."));
                row.ResolutionNotes = notes;
            }
            row.Status = body.Status;
            await db.SaveChangesAsync();
            await RecordStatusChangeAsync(db, StatusChangeKinds.Complaint, id, before, body.Status, Clean(body.ResolutionNotes), actor);
            return RepoResult<ComplaintView>.Ok(await db.Complaints.AsNoTracking().Where(x => x.ComplaintId == id).Select(ComplaintDto).FirstAsync());
        }

        public async Task<RepoResult<Paged<FeedbackView>>> ListFeedbackAsync(
            int companyId, Actor actor, string? q, int? customerId, DateTime? from, DateTime? to,
            int? branchId, int? page, int? size, SortRequest sortReq, CancellationToken ct = default)
        {
            await using var db = await _factory.CreateAsync(companyId);
            var (scopeBranch, scopeErr) = await ResolveBranchScopeAsync(db, actor, branchId, ct);
            if (scopeErr != null) return RepoResult<Paged<FeedbackView>>.Fail(scopeErr);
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
            return RepoResult<Paged<FeedbackView>>.Ok(await ordered.Select(FeedbackDto).ToPagedAsync(page, size, ct));
        }

        public async Task<FeedbackView?> GetFeedbackAsync(int companyId, int id)
        {
            await using var db = await _factory.CreateAsync(companyId);
            return await db.Feedback.AsNoTracking().Where(x => x.FeedbackId == id).Select(FeedbackDto).FirstOrDefaultAsync();
        }

        public async Task<List<StatusChangeView>> ListStatusChangesAsync(int companyId, string recordKind, int id)
        {
            await using var db = await _factory.CreateAsync(companyId);
            if (recordKind == StatusChangeKinds.Inquiry)
            {
                return await db.InquiryStatusChanges.AsNoTracking()
                    .Where(c => c.InquiryId == id)
                    .OrderBy(c => c.ChangedAt).ThenBy(c => c.InquiryStatusChangeId).Take(200)
                    .Select(c => new StatusChangeView(c.FromStatus, c.ToStatus, c.Notes, c.ChangedAt,
                        c.ChangedByUser != null ? c.ChangedByUser.FullName : c.ChangedBy))
                    .ToListAsync();
            }
            return await db.ComplaintStatusChanges.AsNoTracking()
                .Where(c => c.ComplaintId == id)
                .OrderBy(c => c.ChangedAt).ThenBy(c => c.ComplaintStatusChangeId).Take(200)
                .Select(c => new StatusChangeView(c.FromStatus, c.ToStatus, c.Notes, c.ChangedAt,
                    c.ChangedByUser != null ? c.ChangedByUser.FullName : c.ChangedBy))
                .ToListAsync();
        }
    }
}
