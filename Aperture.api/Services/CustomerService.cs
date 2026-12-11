using System.Security.Claims;
using Aperture.api.Auth;
using Aperture.api.Endpoints.Tenant;
using Aperture.domain.entities;
using Aperture.infrastructure.data;
using Aperture.infrastructure.services;
using Microsoft.EntityFrameworkCore;
using static Aperture.api.Endpoints.Tenant.TenantApi;

namespace Aperture.api.Services
{
    /// <summary>
    /// UC-03 customer profiles, picks, duplicate mobile checks, history timeline, consent and custom field values
    /// (extracted from CustomerEndpoints in Phase 8).
    /// </summary>
    public sealed class CustomerService
    {
        private static readonly string[] CustomerSortKeys = { "name", "code", "lifetimeValue", "lastPurchaseDate", "salesCount", "createdAt" };

        private readonly ITenantDbContextFactory _factory;

        public CustomerService(ITenantDbContextFactory factory) => _factory = factory;

        public async Task<IResult> ListAsync(string? q, string? search, string? segment, string? status, bool? includeInactive,
            DateTime? addedFrom, DateTime? addedTo, DateTime? repeatFrom, DateTime? repeatTo, bool? detailsMissing,
            int? branchId, int? page, int? size, string? sortBy, string? sortDir, ClaimsPrincipal u, CancellationToken ct)
        {
            if (!TryParseSort(sortBy, sortDir, CustomerSortKeys, false, out var sort, out var sortErr)) return sortErr!;
            if (repeatFrom != null && repeatTo != null && repeatFrom.Value.Date > repeatTo.Value.Date)
                return FieldError("repeatFrom", "The start date must be on or before the end date.");
            var segments = u.IsStandardOrUp();
            var segList = (Clean(segment) ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            var wantInactiveSeg = segList.Contains(CustomerSegments.Inactive);
            var hasRepeatFilter = repeatFrom != null || repeatTo != null;
            var rStart = repeatFrom?.Date;
            var rEnd = repeatTo?.Date;
            await using var db = await _factory.OpenAsync(u);
            var (scopeBranch, scopeErr) = await ResolveBranchScopeAsync(db, u, branchId, ct);
            if (scopeErr != null) return scopeErr;
            await using var countDb = await _factory.OpenAsync(u);
            return Results.Ok(await TenantApi.ToPagedAsync(List(countDb), List(db), page, size, ct));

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
                        ctx.Purchases.Any(p => p.CustomerId == c.CustomerId && !p.IsVoided && p.ReceiptNo != null
                            && (scopeBranch == null || p.BranchId == scopeBranch.Value)
                            && (rStart == null || p.PurchaseDate >= rStart.Value)
                            && (rEnd == null || p.PurchaseDate <= rEnd.Value))
                        && ctx.Purchases.Where(p => p.CustomerId == c.CustomerId && !p.IsVoided && p.ReceiptNo != null
                            && (rEnd == null || p.PurchaseDate <= rEnd.Value))
                            .Select(p => p.ReceiptNo).Distinct().Count() >= 2);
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
                    Count = ctx.Purchases.Count(p => p.CustomerId == c.CustomerId && !p.IsVoided),
                    Value = ctx.Purchases.Where(p => p.CustomerId == c.CustomerId && !p.IsVoided).Sum(p => (decimal?)p.Amount) ?? 0m,
                    Last = ctx.Purchases.Where(p => p.CustomerId == c.CustomerId && !p.IsVoided).Max(p => (DateTime?)p.PurchaseDate),
                    Sales = ctx.Purchases.Where(p => p.CustomerId == c.CustomerId && !p.IsVoided).Select(p => p.ReceiptNo).Distinct().Count(),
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

        public async Task<IResult> PicksAsync(ClaimsPrincipal u, CancellationToken ct)
        {
            await using var db = await _factory.OpenAsync(u);
            var items = await db.Customers.AsNoTracking().Where(c => c.IsActive).OrderBy(c => c.CustomerName)
                .Take(5000)
                .Select(c => new CustomerPick(c.CustomerId, c.CustomerName, c.ContactNumber, c.EmailAddress,
                    db.Purchases.Any(p => p.CustomerId == c.CustomerId && !p.IsVoided) ? PersonStatus.Customer : PersonStatus.Contact))
                .ToListAsync(ct);
            return Results.Ok(new { items, total = items.Count });
        }

        public async Task<IResult> ByMobileAsync(string n, ClaimsPrincipal u)
        {
            var key = MobileNumber.DuplicateKey(n);
            if (key == null) return BadRequest("Enter a mobile number with at least 7 digits.");
            await using var db = await _factory.OpenAsync(u);
            var candidates = await db.Customers.AsNoTracking()
                .Where(c => c.ContactNumber != null && c.ContactNumber.Replace(" ", "").Replace("-", "").Replace("(", "")
                    .Replace(")", "").Replace("+", "").Replace(".", "").EndsWith(key))
                .OrderByDescending(c => c.IsActive).ThenBy(c => c.CustomerId)
                .Select(c => new
                {
                    c.CustomerId, c.CustomerCode, c.CustomerName, c.ContactNumber, c.EmailAddress, c.IsActive,
                    Bought = db.Purchases.Any(p => p.CustomerId == c.CustomerId && !p.IsVoided)
                }).ToListAsync();
            var match = candidates.FirstOrDefault(c => MobileNumber.DuplicateKey(c.ContactNumber) == key);
            if (match == null) return Results.NoContent();
            return Results.Ok(new MobileMatch(match.CustomerId, match.CustomerCode, match.CustomerName, match.ContactNumber,
                match.EmailAddress, match.IsActive,
                !match.IsActive ? PersonStatus.Inactive : match.Bought ? PersonStatus.Customer : PersonStatus.Contact));
        }

        public async Task<IResult> HistoryAsync(int id, string? kind, string? q, int? branchId, int? page, int? size,
            ClaimsPrincipal u, CancellationToken ct)
        {
            var k = Clean(kind);
            if (k != null && !HistoryKinds.All.Contains(k)) return BadRequest("kind must be Sale, Inquiry, Waitlist, Complaint, Feedback or Retention.");
            if (k != null)
            {
                await using var db = await _factory.OpenAsync(u);
                if (!await db.Customers.AsNoTracking().AnyAsync(c => c.CustomerId == id, ct)) return NotFound("The customer");
                var sales = k == HistoryKinds.Sale
                    ? await (branchId == null ? SaleLines(db, id) : SaleLines(db, id, branchId)).ToListAsync(ct) : null;
                var inquiries = k is HistoryKinds.Inquiry or HistoryKinds.Waitlist
                    ? await db.Inquiries.AsNoTracking().Where(x => x.CustomerId == id && (branchId == null || x.BranchId == branchId.Value)).Select(InteractionService.InquiryDto).ToListAsync(ct) : null;
                var complaints = k == HistoryKinds.Complaint
                    ? await db.Complaints.AsNoTracking().Where(x => x.CustomerId == id && (branchId == null || x.BranchId == branchId.Value)).Select(InteractionService.ComplaintDto).ToListAsync(ct) : null;
                var feedback = k == HistoryKinds.Feedback
                    ? await db.Feedback.AsNoTracking().Where(x => x.CustomerId == id && (branchId == null || x.BranchId == branchId.Value)).Select(InteractionService.FeedbackDto).ToListAsync(ct) : null;
                var retention = k == HistoryKinds.Retention && u.IsStandardOrUp()
                    ? await RetentionLines(db, id, u, branchId).ToListAsync(ct) : null;
                return Results.Ok(HistoryPage(HistoryEntries(k, sales, inquiries, complaints, feedback, retention), q, page, size));
            }

            var segments = u.IsStandardOrUp();
            await using var db1 = await _factory.OpenAsync(u);
            await using var db2 = await _factory.OpenAsync(u);
            await using var db3 = await _factory.OpenAsync(u);
            async Task<(bool Exists, List<SaleLine> Sales)> First()
            {
                var exists = await db1.Customers.AsNoTracking().AnyAsync(c => c.CustomerId == id, ct);
                return (exists, exists ? await SaleLines(db1, id, branchId).ToListAsync(ct) : new());
            }
            async Task<(List<InquiryView>, List<ComplaintView>)> Second() =>
                (await db2.Inquiries.AsNoTracking().Where(x => x.CustomerId == id && (branchId == null || x.BranchId == branchId.Value)).Select(InteractionService.InquiryDto).ToListAsync(ct),
                 await db2.Complaints.AsNoTracking().Where(x => x.CustomerId == id && (branchId == null || x.BranchId == branchId.Value)).Select(InteractionService.ComplaintDto).ToListAsync(ct));
            async Task<(List<FeedbackView>, List<RetentionLine>?)> Third() =>
                (await db3.Feedback.AsNoTracking().Where(x => x.CustomerId == id && (branchId == null || x.BranchId == branchId.Value)).Select(InteractionService.FeedbackDto).ToListAsync(ct),
                 segments ? await RetentionLines(db3, id, u, branchId).ToListAsync(ct) : null);
            var t1 = First(); var t2 = Second(); var t3 = Third();
            await Task.WhenAll(t1, t2, t3);
            var (found, allSales) = await t1;
            if (!found) return NotFound("The customer");
            var (allInq, allCmp) = await t2;
            var (allFb, allRet) = await t3;
            return Results.Ok(HistoryPage(HistoryEntries(null, allSales, allInq, allCmp, allFb, allRet), q, page, size));
        }

        public async Task<IResult> GetDetailAsync(int id, ClaimsPrincipal u, CancellationToken ct)
        {
            var detail = await DetailAsync(_factory, u, id, ct);
            return detail == null ? NotFound("The customer") : Results.Ok(detail);
        }

        public async Task<IResult> UpdateAsync(int id, CustomerSave body, ClaimsPrincipal u)
        {
            var error = Validate(body);
            if (error != null) return error;
            await using var db = await _factory.OpenAsync(u);
            var customer = await db.Customers.FirstOrDefaultAsync(x => x.CustomerId == id);
            if (customer == null) return NotFound("The customer");
            if (await DuplicateMobileAsync(db, body.ContactNumber, id) is IResult taken) return taken;

            customer.CustomerName = body.CustomerName.Trim();
            customer.ContactNumber = MobileNumber.Normalize(body.ContactNumber);
            customer.EmailAddress = Clean(body.EmailAddress);
            customer.Address = Clean(body.Address);
            ApplyConsent(customer, body.EmailOptIn, u.Actor().Name, ConsentSources.Edit, StoreClock.Now);

            await using var tx = await db.Database.BeginTransactionAsync();
            await db.SaveChangesAsync();
            var fieldError = await SaveFieldValuesAsync(db, id, body.FieldValues);
            if (fieldError != null) { await tx.RollbackAsync(); return fieldError; }
            await tx.CommitAsync();

            return Results.Ok(await BuildDetailAsync(db, customer, u));
        }

        public async Task<IResult> SetActiveAsync(int id, bool active, ClaimsPrincipal u)
        {
            await using var db = await _factory.OpenAsync(u);
            var rows = await db.Customers.Where(x => x.CustomerId == id)
                .ExecuteUpdateAsync(s => s.SetProperty(x => x.IsActive, active));
            return rows == 0 ? NotFound("The customer") : Results.NoContent();
        }

        public async Task<IResult> SaveCustomerAsync(CustomerSave body, ClaimsPrincipal u, SyncStamp? sync = null)
        {
            await using var db = await _factory.OpenAsync(u);
            return await SaveCustomerAsync(body, db, u, sync);
        }

        public static async Task<IResult> SaveCustomerAsync(CustomerSave body, TenantCrmDbContext db, ClaimsPrincipal u, SyncStamp? sync,
            CodeSeries? codes = null)
        {
            var error = Validate(body);
            if (error != null) return error;
            if (await DuplicateMobileAsync(db, body.ContactNumber, null) is IResult taken) return taken;

            var customer = new Customer
            {
                CustomerCode = codes?.Next() ?? await NextCodeAsync(db),
                CustomerName = body.CustomerName.Trim(),
                ContactNumber = MobileNumber.Normalize(body.ContactNumber),
                EmailAddress = Clean(body.EmailAddress),
                Address = Clean(body.Address),
                BranchId = u.Actor().BranchId,
                IsActive = true,
                CreatedAt = sync?.CreatedAt ?? StoreClock.Now,
                SyncedAt = sync?.SyncedAt, ClientRowId = sync?.ClientRowId
            };
            ApplyConsent(customer, body.EmailOptIn, u.Actor().Name, ConsentSources.Counter, customer.CreatedAt);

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
                if (fieldError != null) { await tx.RollbackAsync(); return fieldError; }
                if (sync != null)
                    await db.CustomerFieldValues.Where(v => v.CustomerId == customer.CustomerId)
                        .ExecuteUpdateAsync(x => x.SetProperty(v => v.SyncedAt, sync.SyncedAt));
                await tx.CommitAsync();
            }

            return Results.Created($"/tenant/customers/{customer.CustomerId}", sync != null ? null : await BuildDetailAsync(db, customer, u));
        }

        public static void ApplyConsent(Customer c, bool? optIn, string by, string source, DateTime now)
        {
            if (c.EmailAddress == null && c.EmailOptIn) optIn = false;
            if (optIn == true && !c.EmailOptIn)
            {
                c.EmailOptIn = true; c.EmailOptInAt = now; c.EmailOptInSource = source; c.EmailOptInBy = by; c.EmailOptOutAt = null;
                c.UnsubscribeToken ??= Guid.NewGuid();
            }
            else if (optIn == false && c.EmailOptIn)
            {
                c.EmailOptIn = false; c.EmailOptOutAt = now;
            }
        }

        private static IResult? Validate(CustomerSave b)
        {
            if (string.IsNullOrWhiteSpace(b.CustomerName)) return FieldError("customerName", "Enter the full name.");
            if (b.CustomerName.Trim().Length > 200) return FieldError("customerName", "Full name: 200 characters or fewer.");
            var digits = MobileNumber.DigitsOnly(b.ContactNumber);
            if (digits.Length == 0) return FieldError("contactNumber", "Enter the mobile number.");
            if (MobileNumber.Normalize(b.ContactNumber) == null)
                return FieldError("contactNumber", "Enter the 11-digit mobile number, like 0917 555 0142.");
            if (b.EmailAddress is { Length: > 0 } email && !System.Text.RegularExpressions.Regex.IsMatch(email.Trim(), @"^[^@\s]+@[^@\s]+\.[^@\s]+$"))
                return FieldError("emailAddress", "Check the email address, like name@example.com.");
            if (b.EmailOptIn == true && string.IsNullOrWhiteSpace(b.EmailAddress))
                return FieldError("emailAddress", "Add the email address before ticking OK to send promos by email.");
            return null;
        }

        private static async Task<IResult?> DuplicateMobileAsync(TenantCrmDbContext db, string? mobile, int? selfId)
        {
            var key = MobileNumber.DuplicateKey(mobile);
            if (key == null) return null;
            var candidates = await db.Customers.AsNoTracking()
                .Where(c => c.CustomerId != selfId && c.ContactNumber != null && c.ContactNumber.Replace(" ", "").Replace("-", "")
                    .Replace("(", "").Replace(")", "").Replace("+", "").Replace(".", "").EndsWith(key))
                .Select(c => new { c.CustomerId, c.CustomerName, c.ContactNumber }).ToListAsync();
            var other = candidates.FirstOrDefault(c => MobileNumber.DuplicateKey(c.ContactNumber) == key);
            if (other == null) return null;
            return FieldError("contactNumber", $"This number belongs to {other.CustomerName}.", 409,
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

        private static async Task<IResult?> SaveFieldValuesAsync(TenantCrmDbContext db, int customerId, Dictionary<int, string?>? values)
        {
            if (values == null) return null;
            foreach (var req in await db.CustomFields.AsNoTracking().Where(x => x.IsActive && x.IsRequired).ToListAsync())
                if (!values.TryGetValue(req.FieldId, out var given) || string.IsNullOrWhiteSpace(given))
                    return FieldError($"fieldValues.{req.FieldId}", $"Enter {req.Label}.");
            if (values.Count == 0) return null;
            var fields = await db.CustomFields.Where(x => values.Keys.Contains(x.FieldId)).ToDictionaryAsync(x => x.FieldId);
            var existing = await db.CustomerFieldValues.Where(v => v.CustomerId == customerId).ToDictionaryAsync(v => v.FieldId);

            foreach (var (fieldId, raw) in values)
            {
                var key = $"fieldValues.{fieldId}";
                if (!fields.TryGetValue(fieldId, out var field)) return FieldError(key, $"Custom field {fieldId} does not exist.");
                var (value, error) = StoreListEndpoints.ValidateFieldValue(field, raw);
                if (error != null) return FieldError(key, error);

                existing.TryGetValue(fieldId, out var row);
                if (value == null)
                {
                    if (row != null) db.CustomerFieldValues.Remove(row);
                }
                else if (row == null)
                {
                    if (!field.IsActive) return FieldError(key, $"{field.Label} is no longer in use.");
                    db.CustomerFieldValues.Add(new CustomerFieldValue { CustomerId = customerId, FieldId = fieldId, Value = value });
                }
                else row.Value = value;
            }
            await db.SaveChangesAsync();
            return null;
        }

        // ---------------- the customer panel (PERF-09) ----------------

        public sealed class PurchaseRow
        {
            public PurchaseView View { get; init; } = null!;
            public DateTime CreatedAt { get; init; }
        }

        public sealed class SaleLine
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

        public sealed class RetentionLine
        {
            public int ActionId { get; init; }
            public string Type { get; init; } = "";
            public string Justification { get; init; } = "";
            public string Status { get; init; } = "";
            public DateTime CreatedAt { get; init; }
            public string CreatedByName { get; init; } = "";
            public string AssignedToName { get; init; } = "";
        }

        public sealed class DetailHead
        {
            public Customer Customer { get; init; } = null!;
            public RiskBit? Risk { get; init; }
            public int? PendingActionId { get; init; }
        }

        public sealed class RiskBit
        {
            public string? Segment { get; init; }
            public string? Reasons { get; init; }
        }

        public sealed class FieldRow
        {
            public CustomField Field { get; init; } = null!;
            public bool Has { get; init; }
            public string? Value { get; init; }
        }

        private static IQueryable<SaleLine> SaleLines(TenantCrmDbContext db, int id, int? branchId = null) =>
            db.Purchases.AsNoTracking().Where(p => p.CustomerId == id && p.ReceiptNo != null && (branchId == null || p.BranchId == branchId.Value))
                .Select(p => new SaleLine { PurchaseId = p.PurchaseId, ReceiptNo = p.ReceiptNo!, PurchaseDate = p.PurchaseDate, CreatedAt = p.CreatedAt,
                    ItemName = p.ItemName, Amount = p.Amount, IsVoided = p.IsVoided, CreatedByName = p.CreatedByName });

        private static IQueryable<RetentionLine> RetentionLines(TenantCrmDbContext db, int id, ClaimsPrincipal u, int? branchId = null)
        {
            var me = u.GetUserId();
            var staff = u.IsInRole(Aperture.infrastructure.identity.AppRoles.Staff);
            return db.RetentionActions.AsNoTracking().Where(a => a.CustomerId == id && (!staff || a.AssignedToUserId == me) && (branchId == null || a.BranchId == branchId.Value))
                .Select(a => new RetentionLine { ActionId = a.ActionId, Type = a.ActionType!.Name, Justification = a.Justification, Status = a.Status,
                    CreatedAt = a.CreatedAt, CreatedByName = a.CreatedByName, AssignedToName = a.AssignedToName });
        }

        private static Task<DetailHead?> HeadAsync(TenantCrmDbContext db, int id, ClaimsPrincipal u, CancellationToken ct)
        {
            var segments = u.IsStandardOrUp();
            var me = u.GetUserId();
            var staff = u.IsInRole(Aperture.infrastructure.identity.AppRoles.Staff);
            return db.Customers.AsNoTracking().Where(c => c.CustomerId == id)
                .Select(c => new DetailHead
                {
                    Customer = c,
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
            db.Purchases.AsNoTracking().Where(p => p.CustomerId == id)
                .OrderByDescending(p => p.PurchaseDate).ThenByDescending(p => p.PurchaseId)
                .Select(p => new PurchaseRow
                {
                    View = new PurchaseView(p.PurchaseId, p.CustomerId, p.Customer!.CustomerName, p.ReceiptNo, p.ProductId, p.ItemName, p.CategoryId,
                        p.Category!.Name, p.Quantity, p.Amount, p.PaymentMethod, p.PurchaseDate, p.IsVoided, p.VoidReason, p.VoidedAt, p.CreatedByName),
                    CreatedAt = p.CreatedAt
                })
                .ToListAsync(ct);

        private static Task<List<FieldRow>> FieldsAsync(TenantCrmDbContext db, int id, CancellationToken ct) =>
            db.CustomFields.AsNoTracking()
                .Select(x => new FieldRow
                {
                    Field = x,
                    Has = db.CustomerFieldValues.Any(v => v.CustomerId == id && v.FieldId == x.FieldId),
                    Value = db.CustomerFieldValues.Where(v => v.CustomerId == id && v.FieldId == x.FieldId).Select(v => v.Value).FirstOrDefault()
                })
                .Where(r => r.Field.IsActive || r.Has)
                .OrderBy(r => r.Field.SortOrder).ThenBy(r => r.Field.Label)
                .ToListAsync(ct);

        private static Task<List<InquiryView>> InquiriesAsync(TenantCrmDbContext db, int id, CancellationToken ct) =>
            db.Inquiries.AsNoTracking().Where(x => x.CustomerId == id).OrderByDescending(x => x.CreatedAt).Select(InteractionService.InquiryDto).ToListAsync(ct);

        private static Task<List<ComplaintView>> ComplaintsAsync(TenantCrmDbContext db, int id, CancellationToken ct) =>
            db.Complaints.AsNoTracking().Where(x => x.CustomerId == id).OrderByDescending(x => x.CreatedAt).Select(InteractionService.ComplaintDto).ToListAsync(ct);

        private static Task<List<FeedbackView>> FeedbackAsync(TenantCrmDbContext db, int id, CancellationToken ct) =>
            db.Feedback.AsNoTracking().Where(x => x.CustomerId == id).OrderByDescending(x => x.CreatedAt).Select(InteractionService.FeedbackDto).ToListAsync(ct);

        public static async Task<object?> DetailAsync(ITenantDbContextFactory f, ClaimsPrincipal u, int id, CancellationToken ct)
        {
            var segments = u.IsStandardOrUp();
            await using var db1 = await f.OpenAsync(u);
            await using var db2 = await f.OpenAsync(u);
            await using var db3 = await f.OpenAsync(u);
            async Task<(DetailHead?, List<PurchaseRow>)> First()
            {
                var head = await HeadAsync(db1, id, u, ct);
                return (head, head == null ? new() : await PurchasesAsync(db1, id, ct));
            }
            async Task<(List<InquiryView>, List<ComplaintView>)> Second() => (await InquiriesAsync(db2, id, ct), await ComplaintsAsync(db2, id, ct));
            async Task<(List<FieldRow>, List<FeedbackView>, List<RetentionLine>?)> Third() =>
                (await FieldsAsync(db3, id, ct), await FeedbackAsync(db3, id, ct), segments ? await RetentionLines(db3, id, u).ToListAsync(ct) : null);
            var first = First(); var second = Second(); var third = Third();
            await Task.WhenAll(first, second, third);
            var (head, purchases) = await first;
            if (head == null) return null;
            var (inquiries, complaints) = await second;
            var (fields, feedback, retention) = await third;
            return Compose(head.Customer, head, purchases, fields, inquiries, complaints, feedback, retention);
        }

        public static async Task<object> BuildDetailAsync(TenantCrmDbContext db, Customer c, ClaimsPrincipal u)
        {
            var id = c.CustomerId;
            var head = await HeadAsync(db, id, u, CancellationToken.None);
            var purchases = await PurchasesAsync(db, id, CancellationToken.None);
            var fields = await FieldsAsync(db, id, CancellationToken.None);
            var inquiries = await InquiriesAsync(db, id, CancellationToken.None);
            var complaints = await ComplaintsAsync(db, id, CancellationToken.None);
            var feedback = await FeedbackAsync(db, id, CancellationToken.None);
            var retention = u.IsStandardOrUp() ? await RetentionLines(db, id, u).ToListAsync() : null;
            return Compose(c, head, purchases, fields, inquiries, complaints, feedback, retention);
        }

        private static object Compose(Customer c, DetailHead? head, List<PurchaseRow> purchases, List<FieldRow> fields,
            List<InquiryView> inquiries, List<ComplaintView> complaints, List<FeedbackView> feedback, List<RetentionLine>? retention)
        {
            var live = purchases.Select(p => p.View).Where(p => !p.IsVoided).ToList();
            var sales = purchases.Where(p => p.View.ReceiptNo != null).Select(p => new SaleLine
            {
                PurchaseId = p.View.PurchaseId, ReceiptNo = p.View.ReceiptNo!, PurchaseDate = p.View.PurchaseDate, CreatedAt = p.CreatedAt,
                ItemName = p.View.ItemName, Amount = p.View.Amount, IsVoided = p.View.IsVoided, CreatedByName = p.View.CreatedByName
            }).ToList();
            return new
            {
                c.CustomerId, c.CustomerCode, c.CustomerName, c.ContactNumber, c.EmailAddress, c.Address,
                c.IsActive, c.CreatedAt, c.BranchId,
                c.EmailOptIn, c.EmailOptInAt, c.EmailOptInSource, c.EmailOptInBy, c.EmailOptOutAt,
                PurchaseCount = live.Count,
                SalesCount = live.Select(p => p.ReceiptNo).Distinct().Count(),
                FirstSaleDate = live.Count == 0 ? (DateTime?)null : live.Min(p => p.PurchaseDate),
                OpenComplaints = complaints.Count(x => x.Status != ComplaintStatus.Resolved),
                Status = !c.IsActive ? PersonStatus.Inactive : live.Count > 0 ? PersonStatus.Customer : PersonStatus.Contact,
                LifetimeValue = live.Sum(p => p.Amount),
                LastPurchaseDate = live.Count == 0 ? (DateTime?)null : live.Max(p => p.PurchaseDate),
                Segment = head?.Risk?.Segment,
                RiskReasons = head?.Risk?.Reasons,
                MissingRequired = fields.Where(x => x.Field.IsActive && x.Field.IsRequired && !x.Has).Select(x => x.Field.Label).ToList(),
                FieldValues = fields.Select(x => new FieldValueDto(x.Field.FieldId, x.Field.Label, x.Field.FieldType, x.Field.Choices, x.Field.IsActive,
                    x.Has ? x.Value : null)).ToList(),
                Inquiries = inquiries,
                Complaints = complaints,
                Feedback = feedback,
                Purchases = purchases.Select(p => p.View).ToList(),
                PendingActionId = head?.PendingActionId,
                History = HistoryPage(HistoryEntries(null, sales, inquiries, complaints, feedback, retention), null, 1, 50)
            };
        }

        public static List<HistoryEntry> HistoryEntries(string? k, List<SaleLine>? sales, List<InquiryView>? inquiries,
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

        public static Paged<HistoryEntry> HistoryPage(List<HistoryEntry> entries, string? q, int? page, int? size)
        {
            IEnumerable<HistoryEntry> rows = entries.OrderByDescending(e => e.At);
            if (Clean(q) is string term)
                rows = rows.Where(e => e.Title.Contains(term, StringComparison.OrdinalIgnoreCase)
                    || e.Detail.Contains(term, StringComparison.OrdinalIgnoreCase) || e.Ref.Contains(term, StringComparison.OrdinalIgnoreCase));
            return rows.ToPaged(page, size);
        }
    }
}
