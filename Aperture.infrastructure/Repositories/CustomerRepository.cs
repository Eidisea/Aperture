using Aperture.Domain.Entities;
using Aperture.Domain.Interfaces;
using Aperture.Domain.Models.Common;
using Aperture.Domain.Models.Customers;
using Aperture.Domain.Models.Interactions;
using Aperture.Domain.Models.Sales;
using Aperture.Domain.Rules;
using Aperture.Infrastructure.Data;
using Aperture.Infrastructure.Tenancy;
using Aperture.Infrastructure.Time;
using Microsoft.EntityFrameworkCore;
using static Aperture.Infrastructure.Repositories.RepoHelpers;
using static Aperture.Infrastructure.Repositories.SharedQueryHelpers;

namespace Aperture.Infrastructure.Repositories
{
    public sealed class CustomerRepository : ICustomerRepository
    {
        private readonly ITenantDbContextFactory _factory;

        public CustomerRepository(ITenantDbContextFactory factory) => _factory = factory;

        public async Task<RepoResult<Paged<CustomerSummary>>> ListAsync(
            int companyId, Actor actor, bool isStandardOrUp,
            string? q, string? search, string? segment, string? status, bool? includeInactive,
            DateTime? addedFrom, DateTime? addedTo, DateTime? repeatFrom, DateTime? repeatTo,
            bool? detailsMissing, int? branchId, int? page, int? size, SortRequest sort, CancellationToken ct = default)
        {
            var segments = isStandardOrUp;
            var segList = (Clean(segment) ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            var wantInactiveSeg = segList.Contains(CustomerSegments.Inactive);
            var hasRepeatFilter = repeatFrom != null || repeatTo != null;
            var rStart = repeatFrom?.Date;
            var rEnd = repeatTo?.Date;

            await using var db = await _factory.CreateAsync(companyId);
            var (scopeBranch, scopeErr) = await ResolveBranchScopeAsync(db, actor, branchId, ct);
            if (scopeErr != null) return RepoResult<Paged<CustomerSummary>>.Fail(scopeErr);
            await using var countDb = await _factory.CreateAsync(companyId);
            return RepoResult<Paged<CustomerSummary>>.Ok(await PagingExtensions.ToPagedAsync(List(countDb), List(db), page, size, ct));

            IQueryable<CustomerSummary> List(TenantCrmDbContext ctx)
            {
                var showInactive = includeInactive == true
                    || (includeInactive == null && hasRepeatFilter)
                    || wantInactiveSeg
                    || status == PersonStatus.Inactive;
                var query = ctx.Customers.AsNoTracking()
                    .Where(c => showInactive || c.IsActive);
                if (scopeBranch != null && !hasRepeatFilter) query = query.Where(c => c.BranchId == scopeBranch.Value);
                if (addedFrom != null) query = query.Where(c => c.CreatedAt >= addedFrom.Value.Date);
                if (detailsMissing == true)
                    query = query.Where(c => ctx.CustomFields.Any(x => x.IsActive && x.IsRequired
                        && !ctx.CustomerFieldValues.Any(v => v.CustomerId == c.CustomerId && v.FieldId == x.FieldId)));
                if (addedTo != null) { var end = addedTo.Value.Date.AddDays(1); query = query.Where(c => c.CreatedAt < end); }
                if (hasRepeatFilter)
                {
                    query = query.Where(c =>
                        ctx.Receipts.Any(r => r.CustomerId == c.CustomerId
                            && (scopeBranch == null || r.BranchId == scopeBranch.Value)
                            && (rStart == null || r.PurchaseDate >= rStart.Value)
                            && (rEnd == null || r.PurchaseDate <= rEnd.Value)
                            && r.Lines.Any(p => !p.IsVoided))
                        && ctx.Receipts.Count(r => r.CustomerId == c.CustomerId
                            && (rEnd == null || r.PurchaseDate <= rEnd.Value)
                            && r.Lines.Any(p => !p.IsVoided)) >= 2);
                }
                var term = Clean(q) ?? Clean(search);
                if (term != null)
                {
                    var phoneDigits = MobileNumber.SearchDigits(term);
                    query = query.Where(c => c.CustomerName.Contains(term) || c.CustomerCode.Contains(term)
                        || (c.ContactNumber != null && (c.ContactNumber.Contains(term)
                            || (phoneDigits != null && c.ContactNumber.Replace(" ", "").Replace("-", "").Replace("(", "")
                                .Replace(")", "").Replace("+", "").Replace(".", "").Contains(phoneDigits))))
                        || (c.EmailAddress != null && c.EmailAddress.Contains(term))
                        || ctx.CustomerFieldValues.Any(v => v.CustomerId == c.CustomerId && v.Value.Contains(term)));
                }

                var rows = query.Select(c => new
                {
                    c.CustomerId, c.CustomerCode, c.CustomerName, c.ContactNumber, c.EmailAddress, c.IsActive, c.CreatedAt, c.BranchId,
                    BranchName = ctx.Branches.Where(b => b.BranchId == c.BranchId).Select(b => b.BranchName).FirstOrDefault(),
                    Count = ctx.Purchases.Count(p => p.Receipt!.CustomerId == c.CustomerId && !p.IsVoided),
                    Value = ctx.Purchases.Where(p => p.Receipt!.CustomerId == c.CustomerId && !p.IsVoided).Sum(p => (decimal?)p.Amount) ?? 0m,
                    Last = ctx.Receipts.Where(r => r.CustomerId == c.CustomerId && r.Lines.Any(p => !p.IsVoided)).Max(r => (DateTime?)r.PurchaseDate),
                    Sales = ctx.Receipts.Count(r => r.CustomerId == c.CustomerId && r.Lines.Any(p => !p.IsVoided)),
                    Risk = ctx.CustomerRisk.Where(r => segments && r.CustomerId == c.CustomerId).Select(r => r.Segment).FirstOrDefault()
                })
                .Select(x => new
                {
                    x.CustomerId, x.CustomerCode, x.CustomerName, x.ContactNumber, x.EmailAddress, x.IsActive, x.CreatedAt,
                    x.BranchId, x.BranchName, x.Count, x.Value, x.Last, x.Sales,
                    Status = !x.IsActive ? PersonStatus.Inactive : x.Count > 0 ? PersonStatus.Customer : PersonStatus.Contact,
                    Segment = x.IsActive ? x.Risk : null
                });

                if (segList.Length > 0)
                {
                    var riskSegs = segList.Where(s => s != CustomerSegments.Inactive).ToArray();
                    if (wantInactiveSeg && riskSegs.Length == 0)
                        rows = rows.Where(r => !r.IsActive);
                    else if (wantInactiveSeg)
                        rows = segments ? rows.Where(r => !r.IsActive || (r.Segment != null && riskSegs.Contains(r.Segment)))
                            : rows.Where(r => !r.IsActive);
                    else
                        rows = segments ? rows.Where(r => r.Segment != null && riskSegs.Contains(r.Segment))
                            : rows.Where(r => false);
                }
                if (Clean(status) is string st)
                {
                    if (st.Equals("prospect", StringComparison.OrdinalIgnoreCase)) st = PersonStatus.Contact;
                    rows = rows.Where(r => r.Status == st);
                }
                var ordered = sort.Key switch
                {
                    "code" => sort.Descending ? rows.OrderByDescending(r => r.CustomerCode).ThenBy(r => r.CustomerId) : rows.OrderBy(r => r.CustomerCode).ThenBy(r => r.CustomerId),
                    "lifetimeValue" => sort.Descending ? rows.OrderByDescending(r => r.Value).ThenBy(r => r.CustomerName) : rows.OrderBy(r => r.Value).ThenBy(r => r.CustomerName),
                    "lastPurchaseDate" => sort.Descending ? rows.OrderByDescending(r => r.Last).ThenBy(r => r.CustomerName) : rows.OrderBy(r => r.Last).ThenBy(r => r.CustomerName),
                    "salesCount" => sort.Descending ? rows.OrderByDescending(r => r.Sales).ThenBy(r => r.CustomerName) : rows.OrderBy(r => r.Sales).ThenBy(r => r.CustomerName),
                    "createdAt" => sort.Descending ? rows.OrderByDescending(r => r.CreatedAt).ThenByDescending(r => r.CustomerId) : rows.OrderBy(r => r.CreatedAt).ThenBy(r => r.CustomerId),
                    "name" => sort.Descending ? rows.OrderByDescending(r => r.CustomerName) : rows.OrderBy(r => r.CustomerName),
                    _ => sort.Descending ? rows.OrderByDescending(r => r.CustomerName) : rows.OrderBy(r => r.CustomerName)
                };
                return ordered
                    .Select(x => new CustomerSummary(x.CustomerId, x.CustomerCode, x.CustomerName, x.ContactNumber,
                        x.EmailAddress, x.IsActive, x.Count, x.Value, x.Last, x.Segment, x.Status, x.Sales, x.BranchId, x.BranchName));
            }
        }

        public async Task<CustomerPicksResponse> PicksAsync(int companyId, CancellationToken ct = default)
        {
            await using var db = await _factory.CreateAsync(companyId);
            var items = await db.Customers.AsNoTracking().Where(c => c.IsActive).OrderBy(c => c.CustomerName)
                .Take(5000)
                .Select(c => new CustomerPick(c.CustomerId, c.CustomerName, c.ContactNumber, c.EmailAddress,
                    db.Receipts.Any(r => r.CustomerId == c.CustomerId && r.Lines.Any(p => !p.IsVoided)) ? PersonStatus.Customer : PersonStatus.Contact))
                .ToListAsync(ct);
            return new CustomerPicksResponse(items, items.Count);
        }

        public async Task<MobileMatch?> FindByMobileAsync(int companyId, string duplicateKey)
        {
            await using var db = await _factory.CreateAsync(companyId);
            var candidates = await db.Customers.AsNoTracking()
                .Where(c => c.ContactNumber != null && c.ContactNumber.Replace(" ", "").Replace("-", "").Replace("(", "")
                    .Replace(")", "").Replace("+", "").Replace(".", "").EndsWith(duplicateKey))
                .OrderByDescending(c => c.IsActive).ThenBy(c => c.CustomerId)
                .Select(c => new
                {
                    c.CustomerId, c.CustomerCode, c.CustomerName, c.ContactNumber, c.EmailAddress, c.IsActive,
                    Bought = db.Receipts.Any(r => r.CustomerId == c.CustomerId && r.Lines.Any(p => !p.IsVoided))
                }).ToListAsync();
            var match = candidates.FirstOrDefault(c => MobileNumber.DuplicateKey(c.ContactNumber) == duplicateKey);
            if (match == null) return null;
            return new MobileMatch(match.CustomerId, match.CustomerCode, match.CustomerName, match.ContactNumber,
                match.EmailAddress, match.IsActive,
                !match.IsActive ? PersonStatus.Inactive : match.Bought ? PersonStatus.Customer : PersonStatus.Contact);
        }

        public async Task<RepoResult<Paged<HistoryEntry>>> GetHistoryAsync(
            int companyId, Actor actor, bool isStandardOrUp,
            int id, string? kind, string? q, int? branchId, int? page, int? size, CancellationToken ct = default)
        {
            var k = Clean(kind);
            if (k != null)
            {
                await using var db = await _factory.CreateAsync(companyId);
                if (!await db.Customers.AsNoTracking().AnyAsync(c => c.CustomerId == id, ct))
                    return RepoResult<Paged<HistoryEntry>>.Fail(RepoErrors.NotFound("The customer"));
                var sales = k == HistoryKinds.Sale
                    ? await (branchId == null ? SaleLines(db, id) : SaleLines(db, id, branchId)).ToListAsync(ct) : null;
                var inquiries = k is HistoryKinds.Inquiry or HistoryKinds.Waitlist
                    ? await db.Inquiries.AsNoTracking().Where(x => x.CustomerId == id && (branchId == null || x.BranchId == branchId.Value)).Select(InquiryDto).ToListAsync(ct) : null;
                var complaints = k == HistoryKinds.Complaint
                    ? await db.Complaints.AsNoTracking().Where(x => x.CustomerId == id && (branchId == null || x.BranchId == branchId.Value)).Select(ComplaintDto).ToListAsync(ct) : null;
                var feedback = k == HistoryKinds.Feedback
                    ? await db.Feedback.AsNoTracking().Where(x => x.CustomerId == id && (branchId == null || x.BranchId == branchId.Value)).Select(FeedbackDto).ToListAsync(ct) : null;
                var retention = k == HistoryKinds.Retention && isStandardOrUp
                    ? await RetentionLines(db, id, actor, branchId).ToListAsync(ct) : null;
                return RepoResult<Paged<HistoryEntry>>.Ok(HistoryPage(HistoryEntries(k, sales, inquiries, complaints, feedback, retention), q, page, size));
            }

            await using var db1 = await _factory.CreateAsync(companyId);
            await using var db2 = await _factory.CreateAsync(companyId);
            await using var db3 = await _factory.CreateAsync(companyId);
            async Task<(bool Exists, List<SaleLine> Sales)> First()
            {
                var exists = await db1.Customers.AsNoTracking().AnyAsync(c => c.CustomerId == id, ct);
                return (exists, exists ? await SaleLines(db1, id, branchId).ToListAsync(ct) : new());
            }
            async Task<(List<InquiryView>, List<ComplaintView>)> Second() =>
                (await db2.Inquiries.AsNoTracking().Where(x => x.CustomerId == id && (branchId == null || x.BranchId == branchId.Value)).Select(InquiryDto).ToListAsync(ct),
                 await db2.Complaints.AsNoTracking().Where(x => x.CustomerId == id && (branchId == null || x.BranchId == branchId.Value)).Select(ComplaintDto).ToListAsync(ct));
            async Task<(List<FeedbackView>, List<RetentionLine>?)> Third() =>
                (await db3.Feedback.AsNoTracking().Where(x => x.CustomerId == id && (branchId == null || x.BranchId == branchId.Value)).Select(FeedbackDto).ToListAsync(ct),
                 isStandardOrUp ? await RetentionLines(db3, id, actor, branchId).ToListAsync(ct) : null);
            var t1 = First(); var t2 = Second(); var t3 = Third();
            await Task.WhenAll(t1, t2, t3);
            var (found, allSales) = await t1;
            if (!found) return RepoResult<Paged<HistoryEntry>>.Fail(RepoErrors.NotFound("The customer"));
            var (allInq, allCmp) = await t2;
            var (allFb, allRet) = await t3;
            return RepoResult<Paged<HistoryEntry>>.Ok(HistoryPage(HistoryEntries(null, allSales, allInq, allCmp, allFb, allRet), q, page, size));
        }

        public async Task<CustomerDetail?> GetDetailAsync(int companyId, Actor actor, bool isStandardOrUp, int id, CancellationToken ct = default)
        {
            await using var db1 = await _factory.CreateAsync(companyId);
            await using var db2 = await _factory.CreateAsync(companyId);
            await using var db3 = await _factory.CreateAsync(companyId);
            async Task<(DetailHead?, List<PurchaseRow>)> First()
            {
                var head = await HeadAsync(db1, id, actor, isStandardOrUp, ct);
                return (head, head == null ? new() : await PurchasesAsync(db1, id, ct));
            }
            async Task<(List<InquiryView>, List<ComplaintView>)> Second() => (await InquiriesAsync(db2, id, ct), await ComplaintsAsync(db2, id, ct));
            async Task<(List<FieldRow>, List<FeedbackView>, List<RetentionLine>?)> Third() =>
                (await FieldsAsync(db3, id, ct), await FeedbackAsync(db3, id, ct), isStandardOrUp ? await RetentionLines(db3, id, actor).ToListAsync(ct) : null);
            var first = First(); var second = Second(); var third = Third();
            await Task.WhenAll(first, second, third);
            var (head, purchases) = await first;
            if (head == null) return null;
            var (inquiries, complaints) = await second;
            var (fields, feedback, retention) = await third;
            return Compose(head.Customer, head, purchases, fields, inquiries, complaints, feedback, retention);
        }

        public async Task<RepoResult<CustomerDetail>> CreateAsync(int companyId, Actor actor, bool isStandardOrUp, CustomerSave body, SyncStamp? sync = null)
        {
            await using var db = await _factory.CreateAsync(companyId);
            var res = await SaveCustomerCoreAsync(body, db, actor, isStandardOrUp, sync, codes: null);
            if (res.IsError) return RepoResult<CustomerDetail>.Fail(res.Error!);
            return RepoResult<CustomerDetail>.Ok(res.Value!.Detail!);
        }

        public async Task<RepoResult<CustomerDetail>> UpdateAsync(int companyId, Actor actor, bool isStandardOrUp, int id, CustomerSave body)
        {
            await using var db = await _factory.CreateAsync(companyId);
            var customer = await db.Customers.FirstOrDefaultAsync(x => x.CustomerId == id);
            if (customer == null) return RepoResult<CustomerDetail>.Fail(RepoErrors.NotFound("The customer"));
            if (await DuplicateMobileAsync(db, body.ContactNumber, id) is RepoError taken)
                return RepoResult<CustomerDetail>.Fail(taken);

            customer.CustomerName = body.CustomerName.Trim();
            customer.ContactNumber = MobileNumber.Normalize(body.ContactNumber)!;
            customer.EmailAddress = Clean(body.EmailAddress);
            ApplyConsent(customer, body.EmailOptIn, actor.UserId, actor.Name, ConsentSources.Edit, StoreClock.Now);

            await using var tx = await db.Database.BeginTransactionAsync();
            await db.SaveChangesAsync();
            var fieldError = await SaveFieldValuesAsync(db, id, body.FieldValues);
            if (fieldError != null) { await tx.RollbackAsync(); return RepoResult<CustomerDetail>.Fail(fieldError); }
            await tx.CommitAsync();

            return RepoResult<CustomerDetail>.Ok(await BuildDetailAsync(db, customer, actor, isStandardOrUp));
        }

        public async Task<bool> SetActiveAsync(int companyId, int id, bool active)
        {
            await using var db = await _factory.CreateAsync(companyId);
            var rows = await db.Customers.Where(x => x.CustomerId == id)
                .ExecuteUpdateAsync(s => s.SetProperty(x => x.IsActive, active));
            return rows > 0;
        }

        // ---------- Shared core save (reused by SyncRepository) ----------

        public sealed record SavedCustomer(int CustomerId, CustomerDetail? Detail);

        public static async Task<RepoResult<SavedCustomer>> SaveCustomerCoreAsync(
            CustomerSave body, TenantCrmDbContext db, Actor actor, bool isStandardOrUp, SyncStamp? sync, CodeSeries? codes = null)
        {
            if (ValidateCustomer(body) is RepoError bad) return RepoResult<SavedCustomer>.Fail(bad);
            if (await DuplicateMobileAsync(db, body.ContactNumber, null) is RepoError taken)
                return RepoResult<SavedCustomer>.Fail(taken);

            var customer = new Customer
            {
                CustomerCode = codes?.Next() ?? await NextCodeAsync(db),
                CustomerName = body.CustomerName.Trim(),
                ContactNumber = MobileNumber.Normalize(body.ContactNumber)!,
                EmailAddress = Clean(body.EmailAddress),
                BranchId = actor.BranchId,
                IsActive = true,
                CreatedAt = sync?.CreatedAt ?? StoreClock.Now,
                SyncedAt = sync?.SyncedAt, ClientRowId = sync?.ClientRowId
            };
            ApplyConsent(customer, body.EmailOptIn, actor.UserId, actor.Name, ConsentSources.Counter, customer.CreatedAt);

            var values = body.FieldValues is { Count: 0 } ? null : body.FieldValues;
            if (values == null)
            {
                db.Customers.Add(customer);
                await db.SaveChangesAsync();
            }
            else
            {
                await using var tx = await db.Database.BeginTransactionAsync();
                db.Customers.Add(customer);
                await db.SaveChangesAsync();
                var fieldError = await SaveFieldValuesAsync(db, customer.CustomerId, values);
                if (fieldError != null) { await tx.RollbackAsync(); return RepoResult<SavedCustomer>.Fail(fieldError); }
                if (sync != null)
                    await db.CustomerFieldValues.Where(v => v.CustomerId == customer.CustomerId)
                        .ExecuteUpdateAsync(x => x.SetProperty(v => v.SyncedAt, sync.SyncedAt));
                await tx.CommitAsync();
            }

            var detail = sync != null ? null : await BuildDetailAsync(db, customer, actor, isStandardOrUp);
            return RepoResult<SavedCustomer>.Ok(new SavedCustomer(customer.CustomerId, detail));
        }

        public static RepoError? ValidateCustomer(CustomerSave b)
        {
            if (string.IsNullOrWhiteSpace(b.CustomerName)) return RepoErrors.Field("customerName", "Enter the full name.");
            if (b.CustomerName.Trim().Length > 200) return RepoErrors.Field("customerName", "Full name: 200 characters or fewer.");
            var digits = MobileNumber.DigitsOnly(b.ContactNumber);
            if (digits.Length == 0) return RepoErrors.Field("contactNumber", "Enter the mobile number.");
            if (MobileNumber.Normalize(b.ContactNumber) == null)
                return RepoErrors.Field("contactNumber", "Enter the 11-digit mobile number, like 0917 555 0142.");
            if (b.EmailAddress is { Length: > 0 } email && !System.Text.RegularExpressions.Regex.IsMatch(email.Trim(), @"^[^@\s]+@[^@\s]+\.[^@\s]+$"))
                return RepoErrors.Field("emailAddress", "Check the email address, like name@example.com.");
            if (b.EmailOptIn == true && string.IsNullOrWhiteSpace(b.EmailAddress))
                return RepoErrors.Field("emailAddress", "Add the email address before ticking OK to send promos by email.");
            return null;
        }

        public static void ApplyConsent(Customer c, bool? optIn, string byUserId, string byName, string source, DateTime now)
        {
            if (c.EmailAddress == null && c.EmailOptIn) optIn = false;
            if (optIn == true && !c.EmailOptIn)
            {
                c.EmailOptIn = true; c.EmailOptInAt = now; c.EmailOptInSource = source;
                c.EmailOptInByUserId = byUserId;
                c.EmailOptOutAt = null;
                c.UnsubscribeToken ??= Guid.NewGuid();
            }
            else if (optIn == false && c.EmailOptIn)
            {
                c.EmailOptIn = false; c.EmailOptOutAt = now;
            }
        }

        private static async Task<RepoError?> DuplicateMobileAsync(TenantCrmDbContext db, string? mobile, int? selfId)
        {
            var key = MobileNumber.DuplicateKey(mobile);
            if (key == null) return null;
            var candidates = await db.Customers.AsNoTracking()
                .Where(c => c.CustomerId != selfId && c.ContactNumber != null && c.ContactNumber.Replace(" ", "").Replace("-", "")
                    .Replace("(", "").Replace(")", "").Replace("+", "").Replace(".", "").EndsWith(key))
                .Select(c => new { c.CustomerId, c.CustomerName, c.ContactNumber }).ToListAsync();
            var other = candidates.FirstOrDefault(c => MobileNumber.DuplicateKey(c.ContactNumber) == key);
            if (other == null) return null;
            return RepoErrors.Field("contactNumber", $"This number belongs to {other.CustomerName}.", 409,
                new Dictionary<string, object?> { ["customerId"] = other.CustomerId, ["customerName"] = other.CustomerName });
        }

        private static async Task<string> NextCodeAsync(TenantCrmDbContext db) => (await CodeSeries.ReadAsync(db)).Next();

        public sealed class CodeSeries
        {
            private int _last;
            private CodeSeries(int last) => _last = last;
            public string Next() => $"CUST{Interlocked.Increment(ref _last):000}";

            public static async Task<CodeSeries> ReadAsync(TenantCrmDbContext db)
            {
                var codes = await db.Customers.Where(c => c.CustomerCode.StartsWith("CUST")).Select(c => c.CustomerCode).ToListAsync();
                return new CodeSeries(codes.Select(c => int.TryParse(c.Substring(4), out var n) ? n : 0).DefaultIfEmpty(0).Max());
            }
        }

        private static async Task<RepoError?> SaveFieldValuesAsync(TenantCrmDbContext db, int customerId, Dictionary<int, string?>? values)
        {
            if (values == null) return null;
            foreach (var req in await db.CustomFields.AsNoTracking().Where(x => x.IsActive && x.IsRequired).ToListAsync())
                if (!values.TryGetValue(req.FieldId, out var given) || string.IsNullOrWhiteSpace(given))
                    return RepoErrors.Field($"fieldValues.{req.FieldId}", $"Enter {req.Label}.");
            if (values.Count == 0) return null;
            var fields = await db.CustomFields.Include(x => x.Options).Where(x => values.Keys.Contains(x.FieldId)).ToDictionaryAsync(x => x.FieldId);
            var existing = await db.CustomerFieldValues.Where(v => v.CustomerId == customerId).ToDictionaryAsync(v => v.FieldId);

            foreach (var (fieldId, raw) in values)
            {
                var key = $"fieldValues.{fieldId}";
                if (!fields.TryGetValue(fieldId, out var field)) return RepoErrors.Field(key, $"Custom field {fieldId} does not exist.");
                var (value, error) = CustomFieldRules.ValidateFieldValue(field, raw);
                if (error != null) return RepoErrors.Field(key, error);

                existing.TryGetValue(fieldId, out var row);
                if (value == null)
                {
                    if (row != null) db.CustomerFieldValues.Remove(row);
                }
                else if (row == null)
                {
                    if (!field.IsActive) return RepoErrors.Field(key, $"{field.Label} is no longer in use.");
                    db.CustomerFieldValues.Add(new CustomerFieldValue { CustomerId = customerId, FieldId = fieldId, Value = value });
                }
                else row.Value = value;
            }
            await db.SaveChangesAsync();
            return null;
        }

        // ---------------- the customer panel (PERF-09) ----------------

        private sealed class PurchaseRow
        {
            public PurchaseView View { get; init; } = null!;
            public DateTime CreatedAt { get; init; }
        }

        private sealed class SaleLine
        {
            public int PurchaseId { get; init; }
            public string ReceiptNo { get; init; } = "";
            public DateTime PurchaseDate { get; init; }
            public DateTime CreatedAt { get; init; }
            public string ItemName { get; init; } = "";
            public decimal Amount { get; init; }
            public bool IsVoided { get; init; }
            public string CreatedByName { get; init; } = "";
        }

        private sealed class RetentionLine
        {
            public int ActionId { get; init; }
            public string Type { get; init; } = "";
            public string Justification { get; init; } = "";
            public string Status { get; init; } = "";
            public DateTime CreatedAt { get; init; }
            public string CreatedByName { get; init; } = "";
            public string AssignedToName { get; init; } = "";
        }

        private sealed class DetailHead
        {
            public Customer Customer { get; init; } = null!;
            public string? EmailOptInByName { get; init; }
            public RiskBit? Risk { get; init; }
            public int? PendingActionId { get; init; }
        }

        private sealed class RiskBit
        {
            public string? Segment { get; init; }
            public string? Reasons { get; init; }
        }

        private sealed class FieldRow
        {
            public CustomField Field { get; init; } = null!;
            public List<string> Options { get; init; } = new();
            public bool Has { get; init; }
            public string? Value { get; init; }
        }

        private static IQueryable<SaleLine> SaleLines(TenantCrmDbContext db, int id, int? branchId = null) =>
            db.Purchases.AsNoTracking().Where(p => p.Receipt!.CustomerId == id && (branchId == null || p.Receipt.BranchId == branchId.Value))
                .Select(p => new SaleLine
                {
                    PurchaseId = p.PurchaseId, ReceiptNo = p.Receipt!.ReceiptNo, PurchaseDate = p.Receipt.PurchaseDate, CreatedAt = p.CreatedAt,
                    ItemName = p.ItemName, Amount = p.Amount, IsVoided = p.IsVoided,
                    CreatedByName = p.Receipt.CreatedByUser != null ? p.Receipt.CreatedByUser.FullName : ""
                });

        private static IQueryable<RetentionLine> RetentionLines(TenantCrmDbContext db, int id, Actor actor, int? branchId = null)
        {
            var me = actor.UserId;
            var staff = actor.Role == AppRoles.Staff;
            return db.RetentionActions.AsNoTracking().Where(a => a.CustomerId == id && (!staff || a.AssignedToUserId == me) && (branchId == null || a.BranchId == branchId.Value))
                .Select(a => new RetentionLine
                {
                    ActionId = a.ActionId, Type = a.ActionType!.Name, Justification = a.Justification, Status = a.Status,
                    CreatedAt = a.CreatedAt,
                    CreatedByName = a.CreatedByUser != null ? a.CreatedByUser.FullName : "",
                    AssignedToName = a.AssignedToUser != null ? a.AssignedToUser.FullName : ""
                });
        }

        private static Task<DetailHead?> HeadAsync(TenantCrmDbContext db, int id, Actor actor, bool segments, CancellationToken ct)
        {
            var me = actor.UserId;
            var staff = actor.Role == AppRoles.Staff;
            return db.Customers.AsNoTracking().Where(c => c.CustomerId == id)
                .Select(c => new DetailHead
                {
                    Customer = c,
                    EmailOptInByName = c.EmailOptInByUser != null ? c.EmailOptInByUser.FullName : null,
                    Risk = db.CustomerRisk.Where(r => r.CustomerId == id && segments && c.IsActive)
                        .Select(r => new RiskBit { Segment = r.Segment, Reasons = r.Reasons }).FirstOrDefault(),
                    PendingActionId = segments
                        ? db.RetentionActions.Where(a => a.CustomerId == id && a.Status == RetentionStatus.Pending && (!staff || a.AssignedToUserId == me))
                            .OrderByDescending(a => a.CreatedAt).ThenByDescending(a => a.ActionId).Select(a => (int?)a.ActionId).FirstOrDefault()
                        : null
                })
                .FirstOrDefaultAsync(ct);
        }

        private static Task<List<PurchaseRow>> PurchasesAsync(TenantCrmDbContext db, int id, CancellationToken ct) =>
            db.Purchases.AsNoTracking().Where(p => p.Receipt!.CustomerId == id)
                .OrderByDescending(p => p.Receipt!.PurchaseDate).ThenByDescending(p => p.PurchaseId)
                .Select(p => new PurchaseRow
                {
                    View = new PurchaseView(p.PurchaseId, p.Receipt!.CustomerId, p.Receipt.Customer!.CustomerName, p.Receipt.ReceiptNo, p.ProductId, p.ItemName, p.CategoryId,
                        p.Category!.Name, p.Quantity, p.Amount, p.Receipt.PaymentMethod, p.Receipt.PurchaseDate, p.IsVoided, p.VoidReason, p.VoidedAt,
                        p.Receipt.CreatedByUser != null ? p.Receipt.CreatedByUser.FullName : ""),
                    CreatedAt = p.CreatedAt
                })
                .ToListAsync(ct);

        private static Task<List<FieldRow>> FieldsAsync(TenantCrmDbContext db, int id, CancellationToken ct) =>
            db.CustomFields.AsNoTracking()
                .Select(x => new FieldRow
                {
                    Field = x,
                    Options = x.Options.OrderBy(o => o.SortOrder).Select(o => o.OptionValue).ToList(),
                    Has = db.CustomerFieldValues.Any(v => v.CustomerId == id && v.FieldId == x.FieldId),
                    Value = db.CustomerFieldValues.Where(v => v.CustomerId == id && v.FieldId == x.FieldId).Select(v => v.Value).FirstOrDefault()
                })
                .Where(r => r.Field.IsActive || r.Has)
                .OrderBy(r => r.Field.SortOrder).ThenBy(r => r.Field.Label)
                .ToListAsync(ct);

        private static Task<List<InquiryView>> InquiriesAsync(TenantCrmDbContext db, int id, CancellationToken ct) =>
            db.Inquiries.AsNoTracking().Where(x => x.CustomerId == id).OrderByDescending(x => x.CreatedAt).Select(InquiryDto).ToListAsync(ct);

        private static Task<List<ComplaintView>> ComplaintsAsync(TenantCrmDbContext db, int id, CancellationToken ct) =>
            db.Complaints.AsNoTracking().Where(x => x.CustomerId == id).OrderByDescending(x => x.CreatedAt).Select(ComplaintDto).ToListAsync(ct);

        private static Task<List<FeedbackView>> FeedbackAsync(TenantCrmDbContext db, int id, CancellationToken ct) =>
            db.Feedback.AsNoTracking().Where(x => x.CustomerId == id).OrderByDescending(x => x.CreatedAt).Select(FeedbackDto).ToListAsync(ct);

        private static async Task<CustomerDetail> BuildDetailAsync(TenantCrmDbContext db, Customer c, Actor actor, bool segments)
        {
            var id = c.CustomerId;
            var head = await HeadAsync(db, id, actor, segments, CancellationToken.None);
            var purchases = await PurchasesAsync(db, id, CancellationToken.None);
            var fields = await FieldsAsync(db, id, CancellationToken.None);
            var inquiries = await InquiriesAsync(db, id, CancellationToken.None);
            var complaints = await ComplaintsAsync(db, id, CancellationToken.None);
            var feedback = await FeedbackAsync(db, id, CancellationToken.None);
            var retention = segments ? await RetentionLines(db, id, actor).ToListAsync() : null;
            return Compose(c, head, purchases, fields, inquiries, complaints, feedback, retention);
        }

        private static CustomerDetail Compose(Customer c, DetailHead? head, List<PurchaseRow> purchases, List<FieldRow> fields,
            List<InquiryView> inquiries, List<ComplaintView> complaints, List<FeedbackView> feedback, List<RetentionLine>? retention)
        {
            var live = purchases.Select(p => p.View).Where(p => !p.IsVoided).ToList();
            var sales = purchases.Where(p => p.View.ReceiptNo != null).Select(p => new SaleLine
            {
                PurchaseId = p.View.PurchaseId, ReceiptNo = p.View.ReceiptNo!, PurchaseDate = p.View.PurchaseDate, CreatedAt = p.CreatedAt,
                ItemName = p.View.ItemName, Amount = p.View.Amount, IsVoided = p.View.IsVoided, CreatedByName = p.View.CreatedByName
            }).ToList();
            return new CustomerDetail(
                c.CustomerId, c.CustomerCode, c.CustomerName, c.ContactNumber, c.EmailAddress,
                c.IsActive, c.CreatedAt, c.BranchId,
                c.EmailOptIn, c.EmailOptInAt, c.EmailOptInSource, head?.EmailOptInByName, c.EmailOptOutAt,
                live.Count,
                live.Select(p => p.ReceiptNo).Distinct().Count(),
                live.Count == 0 ? null : live.Min(p => p.PurchaseDate),
                complaints.Count(x => x.Status != ComplaintStatus.Resolved),
                !c.IsActive ? PersonStatus.Inactive : live.Count > 0 ? PersonStatus.Customer : PersonStatus.Contact,
                live.Sum(p => p.Amount),
                live.Count == 0 ? null : live.Max(p => p.PurchaseDate),
                head?.Risk?.Segment,
                head?.Risk?.Reasons,
                fields.Where(x => x.Field.IsActive && x.Field.IsRequired && !x.Has).Select(x => x.Field.Label).ToList(),
                fields.Select(x => new FieldValueDto(x.Field.FieldId, x.Field.Label, x.Field.FieldType,
                    x.Options.Count > 0 ? string.Join("|", x.Options) : null, x.Field.IsActive,
                    x.Has ? x.Value : null)).ToList(),
                inquiries,
                complaints,
                feedback,
                purchases.Select(p => p.View).ToList(),
                head?.PendingActionId,
                HistoryPage(HistoryEntries(null, sales, inquiries, complaints, feedback, retention), null, 1, 50));
        }

        private static List<HistoryEntry> HistoryEntries(string? k, List<SaleLine>? sales, List<InquiryView>? inquiries,
            List<ComplaintView>? complaints, List<FeedbackView>? feedback, List<RetentionLine>? retention)
        {
            var entries = new List<HistoryEntry>();
            if (sales != null)
                entries.AddRange(sales.OrderBy(l => l.PurchaseId).GroupBy(l => l.ReceiptNo).Select(g =>
                {
                    var first = g.OrderBy(l => l.PurchaseId).First();
                    var voided = g.All(l => l.IsVoided);
                    var n = g.Count();
                    return new HistoryEntry(HistoryKinds.Sale, g.Key, first.PurchaseDate.Date + first.CreatedAt.TimeOfDay,
                        $"OR {g.Key}", n > 1 ? $"{first.ItemName} + {n - 1} more" : first.ItemName,
                        voided ? SaleStatus.Voided : SaleStatus.Recorded, g.Sum(l => l.Amount), first.CreatedByName);
                }));
            if (inquiries != null)
                foreach (var x in inquiries.OrderBy(x => x.InquiryId))
                {
                    var onWaitlist = x.WaitlistStatus != null;
                    if (k == HistoryKinds.Waitlist && !onWaitlist) continue;
                    if (k == HistoryKinds.Inquiry && onWaitlist) continue;
                    entries.Add(onWaitlist
                        ? new HistoryEntry(HistoryKinds.Waitlist, x.InquiryId.ToString(), x.CreatedAt, $"Waiting for {x.ProductName ?? "an item"}",
                            x.Subject, x.WaitlistStatus!, null, x.CreatedByName)
                        : new HistoryEntry(HistoryKinds.Inquiry, x.InquiryId.ToString(), x.CreatedAt, x.Subject,
                            x.ProductName ?? "", x.Status, null, x.CreatedByName));
                }
            if (complaints != null)
                entries.AddRange(complaints.OrderBy(x => x.ComplaintId).Select(x => new HistoryEntry(HistoryKinds.Complaint, x.ComplaintId.ToString(), x.CreatedAt,
                    $"{x.ComplaintTypeName} · {x.Priority}" + (x.ReceiptNo != null ? $" · OR {x.ReceiptNo}" : ""), x.Details, x.Status, null, x.CreatedByName)));
            if (feedback != null)
                entries.AddRange(feedback.OrderBy(x => x.FeedbackId).Select(x => new HistoryEntry(HistoryKinds.Feedback, x.FeedbackId.ToString(), x.CreatedAt,
                    $"Rated {x.Rating} of 5", x.Comment ?? "", "Recorded", null, x.CreatedByName)));
            if (retention != null)
                entries.AddRange(retention.OrderBy(a => a.ActionId).Select(a => new HistoryEntry(HistoryKinds.Retention, a.ActionId.ToString(), a.CreatedAt,
                    $"{a.Type} · for {a.AssignedToName}", a.Justification, a.Status, null, a.CreatedByName)));
            return entries;
        }

        private static Paged<HistoryEntry> HistoryPage(List<HistoryEntry> entries, string? q, int? page, int? size)
        {
            IEnumerable<HistoryEntry> rows = entries.OrderByDescending(e => e.At);
            if (Clean(q) is string term)
                rows = rows.Where(e => e.Title.Contains(term, StringComparison.OrdinalIgnoreCase)
                    || e.Detail.Contains(term, StringComparison.OrdinalIgnoreCase) || e.Ref.Contains(term, StringComparison.OrdinalIgnoreCase));
            return rows.ToPaged(page, size);
        }
    }
}
