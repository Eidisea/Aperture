using Aperture.api.Auth;
using Aperture.api.Services;
using System.Linq.Expressions;
using System.Security.Claims;
using Aperture.domain.entities;
using Aperture.infrastructure.data;
using Aperture.infrastructure.services;
using Microsoft.EntityFrameworkCore;
using static Aperture.api.Endpoints.Tenant.TenantApi;

namespace Aperture.api.Endpoints.Tenant
{
    public sealed record CustomerSave(
        string CustomerName, string? ContactNumber, string? EmailAddress, string? Address,
        Dictionary<int, string?>? FieldValues, bool? EmailOptIn = null);   // EmailOptIn null: not sent (older client, or "+ Add contact"), keep as is

    public sealed record CustomerSummary(
        int CustomerId, string CustomerCode, string CustomerName, string? ContactNumber, string? EmailAddress,
        bool IsActive, int PurchaseCount, decimal LifetimeValue, DateTime? LastPurchaseDate, string? Segment,
        string Status, int SalesCount, int BranchId = 1, string? BranchName = null);

    /// <summary>One sale line in a customer's detail (its Purchases list, and the totals worked out from it).</summary>
    public sealed record PurchaseView(int PurchaseId, int CustomerId, string CustomerName, string? ReceiptNo, int? ProductId,
        string ItemName, int CategoryId, string CategoryName, short Quantity, decimal Amount, string PaymentMethod,
        DateTime PurchaseDate, bool IsVoided, string? VoidReason, DateTime? VoidedAt, string CreatedByName);

    /// <summary>
    /// Contact or Customer is worked out, never stored (plan 3, 5.4): a person is a Customer once they
    /// have at least one sale that is not voided; Inactive when deactivated.
    /// </summary>
    /// <summary>One person in the offline copy (GET /tenant/customers/picks).</summary>
    public sealed record CustomerPick(int CustomerId, string CustomerName, string? ContactNumber, string? EmailAddress, string Status);

    public static class PersonStatus
    {
        public const string Contact = "Contact";
        public const string Customer = "Customer";
        public const string Inactive = "Inactive";
    }

    public sealed record MobileMatch(int CustomerId, string CustomerCode, string CustomerName, string? ContactNumber,
        string? EmailAddress, bool IsActive, string Status);

    /// <summary>One entry of a customer's timeline. Ref is the receipt number for a sale, otherwise the record id.</summary>
    public sealed record HistoryEntry(string Kind, string Ref, DateTime At, string Title, string Detail, string Status,
        decimal? Amount, string By);

    public static class HistoryKinds
    {
        public const string Sale = "Sale", Inquiry = "Inquiry", Waitlist = "Waitlist", Complaint = "Complaint", Feedback = "Feedback",
            Retention = "Retention";   // Lab 2, Standard and up
        public static readonly string[] All = { Sale, Inquiry, Waitlist, Complaint, Feedback, Retention };
    }

    /// <summary>
    /// The old fixed-window segments (New 30 days, Active 1 year, Dormant) are gone (Lab 2, Phase 11): the segment is the
    /// risk view's (New, Active, At risk, Lost), only on Standard and up. Inactive is a person's status, not a segment;
    /// "segment=Inactive" is still accepted as a filter for inactive people.
    /// </summary>
    public static class CustomerSegments
    {
        public const string Inactive = "Inactive";
    }

    public sealed record FieldValueDto(int FieldId, string Label, string FieldType, string? Choices, bool IsActive, string? Value);

    /// <summary>UC-03 customer profiles with lifetime value and the store's custom fields (UC-11).</summary>
    public static class CustomerEndpoints
    {
        private static readonly string[] CustomerSortKeys = { "name", "code", "lifetimeValue", "lastPurchaseDate", "salesCount", "createdAt" };

        public static void MapCustomerEndpoints(this RouteGroupBuilder tenant)
        {
            // List and search (q: name, code, phone, email, or any custom field value). Segment (Standard and up):
            // New, Active, At risk or Lost from vw_CustomerRisk; null for contacts with no sale, inactive people and Basic stores.
            // status: Contact, Customer or Inactive ("prospect" is accepted for Contact).
            // addedFrom / addedTo: people added in a period (Home's "New customers").
            tenant.MapGet("/customers", async (string? q, string? search, string? segment, string? status, bool? includeInactive,
                DateTime? addedFrom, DateTime? addedTo, DateTime? repeatFrom, DateTime? repeatTo, bool? detailsMissing,
                int? branchId, int? page, int? size, string? sortBy, string? sortDir, ITenantDbContextFactory f, ClaimsPrincipal u,
                CancellationToken ct) =>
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
                // the count and the page run at the same time on two contexts (PERF-04 follow-up), over the same filters
                await using var db = await f.OpenAsync(u);
                var (scopeBranch, scopeErr) = await ResolveBranchScopeAsync(db, u, branchId, ct);
                if (scopeErr != null) return scopeErr;
                await using var countDb = await f.OpenAsync(u);
                return Results.Ok(await TenantApi.ToPagedAsync(List(countDb), List(db), page, size, ct));

                IQueryable<CustomerSummary> List(TenantCrmDbContext db)
                {
                    var showInactive = includeInactive == true
                        || (includeInactive == null && hasRepeatFilter)
                        || wantInactiveSeg
                        || status == PersonStatus.Inactive;
                    var query = db.Customers.AsNoTracking()
                        .Where(c => showInactive || c.IsActive);
                    if (scopeBranch != null && !hasRepeatFilter) query = query.Where(c => c.BranchId == scopeBranch.Value);
                    if (addedFrom != null) query = query.Where(c => c.CreatedAt >= addedFrom.Value.Date);
                    // "Details missing" (Lab 2 plan, Phase 9): an active Required custom field with no value
                    if (detailsMissing == true)
                        query = query.Where(c => db.CustomFields.Any(x => x.IsActive && x.IsRequired
                            && !db.CustomerFieldValues.Any(v => v.CustomerId == c.CustomerId && v.FieldId == x.FieldId)));
                    if (addedTo != null) { var end = addedTo.Value.Date.AddDays(1); query = query.Where(c => c.CreatedAt < end); }
                    if (hasRepeatFilter)
                    {
                        // Decision 10: >=1 recorded receipt in [rStart, rEnd] (at scopeBranch if scoped)
                        // AND >=2 distinct store-wide recorded receipts on or before rEnd.
                        query = query.Where(c =>
                            db.Purchases.Any(p => p.CustomerId == c.CustomerId && !p.IsVoided && p.ReceiptNo != null
                                && (scopeBranch == null || p.BranchId == scopeBranch.Value)
                                && (rStart == null || p.PurchaseDate >= rStart.Value)
                                && (rEnd == null || p.PurchaseDate <= rEnd.Value))
                            && db.Purchases.Where(p => p.CustomerId == c.CustomerId && !p.IsVoided && p.ReceiptNo != null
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
                            || db.CustomerFieldValues.Any(v => v.CustomerId == c.CustomerId && v.Value.Contains(term)));
                    }

                    var rows = query.Select(c => new
                    {
                        c.CustomerId, c.CustomerCode, c.CustomerName, c.ContactNumber, c.EmailAddress, c.IsActive, c.CreatedAt, c.BranchId,
                        BranchName = db.Branches.Where(b => b.BranchId == c.BranchId).Select(b => b.BranchName).FirstOrDefault(),
                        Count = db.Purchases.Count(p => p.CustomerId == c.CustomerId && !p.IsVoided),
                        Value = db.Purchases.Where(p => p.CustomerId == c.CustomerId && !p.IsVoided).Sum(p => (decimal?)p.Amount) ?? 0m,
                        Last = db.Purchases.Where(p => p.CustomerId == c.CustomerId && !p.IsVoided).Max(p => (DateTime?)p.PurchaseDate),
                        Sales = db.Purchases.Where(p => p.CustomerId == c.CustomerId && !p.IsVoided).Select(p => p.ReceiptNo).Distinct().Count(),
                        Risk = db.CustomerRisk.Where(r => segments && r.CustomerId == c.CustomerId).Select(r => r.Segment).FirstOrDefault()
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
            });

            // The offline copy's customers (Revisions R1, PERF-03): every active person, lean (no totals), in one call, the same
            // people and status the default list shows. Not a paged list: the client keeps all of them for offline pickers.
            tenant.MapGet("/customers/picks", async (ITenantDbContextFactory f, ClaimsPrincipal u, CancellationToken ct) =>
            {
                await using var db = await f.OpenAsync(u);
                var items = await db.Customers.AsNoTracking().Where(c => c.IsActive).OrderBy(c => c.CustomerName)
                    .Take(5000)
                    .Select(c => new CustomerPick(c.CustomerId, c.CustomerName, c.ContactNumber, c.EmailAddress,
                        db.Purchases.Any(p => p.CustomerId == c.CustomerId && !p.IsVoided) ? PersonStatus.Customer : PersonStatus.Contact))
                    .ToListAsync(ct);
                return Results.Ok(new { items, total = items.Count });
            });

            // Duplicate mobile check (plan 5.4): the person with this mobile number, or 204 when there is none.
            // Compares digits only, so "0917 123 4567", "+63 917-123-4567" and "09171234567" are the same number.
            tenant.MapGet("/customers/by-mobile/{n}", async (string n, ITenantDbContextFactory f, ClaimsPrincipal u) =>
            {
                var key = MobileKey(n);
                if (key == null) return BadRequest("Enter a mobile number with at least 7 digits.");
                await using var db = await f.OpenAsync(u);
                var candidates = await db.Customers.AsNoTracking()
                    .Where(c => c.ContactNumber != null && c.ContactNumber.Replace(" ", "").Replace("-", "").Replace("(", "")
                        .Replace(")", "").Replace("+", "").Replace(".", "").EndsWith(key))
                    .OrderByDescending(c => c.IsActive).ThenBy(c => c.CustomerId)
                    .Select(c => new
                    {
                        c.CustomerId, c.CustomerCode, c.CustomerName, c.ContactNumber, c.EmailAddress, c.IsActive,
                        Bought = db.Purchases.Any(p => p.CustomerId == c.CustomerId && !p.IsVoided)
                    }).ToListAsync();
                var match = candidates.FirstOrDefault(c => MobileKey(c.ContactNumber) == key);
                if (match == null) return Results.NoContent();
                return Results.Ok(new MobileMatch(match.CustomerId, match.CustomerCode, match.CustomerName, match.ContactNumber,
                    match.EmailAddress, match.IsActive,
                    !match.IsActive ? PersonStatus.Inactive : match.Bought ? PersonStatus.Customer : PersonStatus.Contact));
            });

            // One timeline (plan 5.4): sales (one per receipt), inquiries, waitlist entries, complaints and feedback,
            // newest first. kind: Sale, Inquiry, Waitlist, Complaint or Feedback; q searches the text.
            tenant.MapGet("/customers/{id:int}/history", async (int id, string? kind, string? q, int? branchId, int? page, int? size,
                ITenantDbContextFactory f, ClaimsPrincipal u, CancellationToken ct) =>
            {
                var k = Clean(kind);
                if (k != null && !HistoryKinds.All.Contains(k)) return BadRequest("kind must be Sale, Inquiry, Waitlist, Complaint, Feedback or Retention.");
                if (k != null)
                {
                    await using var db = await f.OpenAsync(u);
                    if (!await db.Customers.AsNoTracking().AnyAsync(c => c.CustomerId == id, ct)) return NotFound("The customer");
                    var sales = k == HistoryKinds.Sale
                        ? await (branchId == null ? SaleLines(db, id) : SaleLines(db, id, branchId)).ToListAsync(ct) : null;
                    var inquiries = k is HistoryKinds.Inquiry or HistoryKinds.Waitlist
                        ? await db.Inquiries.AsNoTracking().Where(x => x.CustomerId == id && (branchId == null || x.BranchId == branchId.Value)).Select(InteractionEndpoints.InquiryDto).ToListAsync(ct) : null;
                    var complaints = k == HistoryKinds.Complaint
                        ? await db.Complaints.AsNoTracking().Where(x => x.CustomerId == id && (branchId == null || x.BranchId == branchId.Value)).Select(InteractionEndpoints.ComplaintDto).ToListAsync(ct) : null;
                    var feedback = k == HistoryKinds.Feedback
                        ? await db.Feedback.AsNoTracking().Where(x => x.CustomerId == id && (branchId == null || x.BranchId == branchId.Value)).Select(InteractionEndpoints.FeedbackDto).ToListAsync(ct) : null;
                    var retention = k == HistoryKinds.Retention && u.IsStandardOrUp()
                        ? await RetentionLines(db, id, u, branchId).ToListAsync(ct) : null;
                    return Results.Ok(HistoryPage(HistoryEntries(k, sales, inquiries, complaints, feedback, retention), q, page, size));
                }

                // All kinds: run across three parallel contexts (cuts 6 sequential round trips to 2)
                var segments = u.IsStandardOrUp();
                await using var db1 = await f.OpenAsync(u);
                await using var db2 = await f.OpenAsync(u);
                await using var db3 = await f.OpenAsync(u);
                async Task<(bool Exists, List<SaleLine> Sales)> First()
                {
                    var exists = await db1.Customers.AsNoTracking().AnyAsync(c => c.CustomerId == id, ct);
                    return (exists, exists ? await SaleLines(db1, id, branchId).ToListAsync(ct) : new());
                }
                async Task<(List<InquiryView>, List<ComplaintView>)> Second() =>
                    (await db2.Inquiries.AsNoTracking().Where(x => x.CustomerId == id && (branchId == null || x.BranchId == branchId.Value)).Select(InteractionEndpoints.InquiryDto).ToListAsync(ct),
                     await db2.Complaints.AsNoTracking().Where(x => x.CustomerId == id && (branchId == null || x.BranchId == branchId.Value)).Select(InteractionEndpoints.ComplaintDto).ToListAsync(ct));
                async Task<(List<FeedbackView>, List<RetentionLine>?)> Third() =>
                    (await db3.Feedback.AsNoTracking().Where(x => x.CustomerId == id && (branchId == null || x.BranchId == branchId.Value)).Select(InteractionEndpoints.FeedbackDto).ToListAsync(ct),
                     segments ? await RetentionLines(db3, id, u, branchId).ToListAsync(ct) : null);
                var t1 = First(); var t2 = Second(); var t3 = Third();
                await Task.WhenAll(t1, t2, t3);
                var (found, allSales) = await t1;
                if (!found) return NotFound("The customer");
                var (allInq, allCmp) = await t2;
                var (allFb, allRet) = await t3;
                return Results.Ok(HistoryPage(HistoryEntries(null, allSales, allInq, allCmp, allFb, allRet), q, page, size));
            });

            // Detail: profile, lifetime value, additional details and the full interaction / purchase history.
            tenant.MapGet("/customers/{id:int}", async (int id, ITenantDbContextFactory f, ClaimsPrincipal u, CancellationToken ct) =>
            {
                var detail = await DetailAsync(f, u, id, ct);
                return detail == null ? NotFound("The customer") : Results.Ok(detail);
            });

            tenant.MapPost("/customers", (CustomerSave body, ITenantDbContextFactory f, ClaimsPrincipal u) => SaveCustomerAsync(body, f, u, null));

            tenant.MapPut("/customers/{id:int}", async (int id, CustomerSave body, ITenantDbContextFactory f, ClaimsPrincipal u) =>
            {
                var error = Validate(body);
                if (error != null) return error;
                await using var db = await f.OpenAsync(u);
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
            });

            // Deactivate (never delete): history and lifetime value stay intact. Manager and Admin Client only (Decision 11).
            tenant.MapPost("/customers/{id:int}/deactivate", async (int id, ITenantDbContextFactory f, ClaimsPrincipal u) =>
            {
                await using var db = await f.OpenAsync(u);
                var rows = await db.Customers.Where(x => x.CustomerId == id)
                    .ExecuteUpdateAsync(s => s.SetProperty(x => x.IsActive, false));
                return rows == 0 ? NotFound("The customer") : Results.NoContent();
            }).RequireAuthorization(Policies.ManagerOrAdmin);

            tenant.MapPost("/customers/{id:int}/reactivate", async (int id, ITenantDbContextFactory f, ClaimsPrincipal u) =>
            {
                await using var db = await f.OpenAsync(u);
                var rows = await db.Customers.Where(x => x.CustomerId == id)
                    .ExecuteUpdateAsync(s => s.SetProperty(x => x.IsActive, true));
                return rows == 0 ? NotFound("The customer") : Results.NoContent();
            }).RequireAuthorization(Policies.ManagerOrAdmin);
        }


        /// <summary>The save behind POST /customers, also used by POST /tenant/sync with a SyncStamp (Revisions R1).</summary>
        public static async Task<IResult> SaveCustomerAsync(CustomerSave body, ITenantDbContextFactory f, ClaimsPrincipal u, SyncStamp? sync)
        {
            await using var db = await f.OpenAsync(u);
            return await SaveCustomerAsync(body, db, u, sync);
        }

        /// <summary>The same save on a context the caller owns (POST /tenant/sync runs a whole batch on one, PERF-11).</summary>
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
                SyncedAt = sync?.SyncedAt, ClientRowId = sync?.ClientRowId   // set when it arrived through sync (Revisions R1)
            };
            ApplyConsent(customer, body.EmailOptIn, u.Actor().Name, ConsentSources.Counter, customer.CreatedAt);

            // An empty map is "not given": the short "+ Add contact" box queued {} before FLD-01 was fixed, and those items still sync
            var values = body.FieldValues is { Count: 0 } ? null : body.FieldValues;
            if (values == null)
            {
                // no Additional details: one insert, nothing to keep together in a transaction (PERF-11)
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
                if (sync != null)   // the contact's field values arrived with it
                    await db.CustomerFieldValues.Where(v => v.CustomerId == customer.CustomerId)
                        .ExecuteUpdateAsync(x => x.SetProperty(v => v.SyncedAt, sync.SyncedAt));
                await tx.CommitAsync();
            }

            return Results.Created($"/tenant/customers/{customer.CustomerId}", sync != null ? null : await BuildDetailAsync(db, customer, u));   // sync reads only the status
        }

        /// <summary>
        /// FLD-02: ticking gives consent (date, source, who, and the unsubscribe token the first time) and clears an old opt-out;
        /// unticking records the opt-out date. Null changes nothing. Removing the email withdraws consent, since there is
        /// nowhere left to send to.
        /// </summary>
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

        /// <summary>The last 10 digits of a mobile number (63 country code dropped), or null if it has under 7 digits.</summary>
        public static string? MobileKey(string? raw) => MobileNumber.DuplicateKey(raw);

        private static IResult FieldProblem(string field, string message, int status = 400, Dictionary<string, object?>? extra = null) =>
            FieldError(field, message, status, extra);

        /// <summary>Plan 5.4 + task 6.1: full name required; PH mobile required (accepts 09/+63/63/9, stored as 09XXXXXXXXX); email optional.</summary>
        private static IResult? Validate(CustomerSave b)
        {
            if (string.IsNullOrWhiteSpace(b.CustomerName)) return FieldProblem("customerName", "Enter the full name.");
            if (b.CustomerName.Trim().Length > 200) return FieldProblem("customerName", "Full name: 200 characters or fewer.");
            var digits = MobileNumber.DigitsOnly(b.ContactNumber);
            if (digits.Length == 0) return FieldProblem("contactNumber", "Enter the mobile number.");
            if (MobileNumber.Normalize(b.ContactNumber) == null)
                return FieldProblem("contactNumber", "Enter the 11-digit mobile number, like 0917 555 0142.");
            if (b.EmailAddress is { Length: > 0 } email && !System.Text.RegularExpressions.Regex.IsMatch(email.Trim(), @"^[^@\s]+@[^@\s]+\.[^@\s]+$"))
                return FieldProblem("emailAddress", "Check the email address, like name@example.com.");
            if (b.EmailOptIn == true && string.IsNullOrWhiteSpace(b.EmailAddress))
                return FieldProblem("emailAddress", "Add the email address before ticking OK to send promos by email.");
            return null;
        }

        /// <summary>Another person already has this mobile number: 409 with their id and name (plan 5.4, 7).</summary>
        private static async Task<IResult?> DuplicateMobileAsync(TenantCrmDbContext db, string? mobile, int? selfId)
        {
            var key = MobileKey(mobile);
            if (key == null) return null;
            var candidates = await db.Customers.AsNoTracking()
                .Where(c => c.CustomerId != selfId && c.ContactNumber != null && c.ContactNumber.Replace(" ", "").Replace("-", "")
                    .Replace("(", "").Replace(")", "").Replace("+", "").Replace(".", "").EndsWith(key))
                .Select(c => new { c.CustomerId, c.CustomerName, c.ContactNumber }).ToListAsync();
            var other = candidates.FirstOrDefault(c => MobileKey(c.ContactNumber) == key);
            if (other == null) return null;
            return FieldProblem("contactNumber", $"This number belongs to {other.CustomerName}.", 409,
                new Dictionary<string, object?> { ["customerId"] = other.CustomerId, ["customerName"] = other.CustomerName });
        }

        private static async Task<string> NextCodeAsync(TenantCrmDbContext db) => (await CodeSeries.ReadAsync(db)).Next();

        /// <summary>
        /// The next customer codes (CUST001, CUST002, ...), read once: POST /tenant/sync reads it once per batch and hands out codes
        /// to the batch's contacts in turn, safely from parallel lanes (PERF-11); a single save reads it and takes one.
        /// </summary>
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

        /// <summary>Saves "Additional details". Empty value = remove; only active fields can be filled in.</summary>
        private static async Task<IResult?> SaveFieldValuesAsync(TenantCrmDbContext db, int customerId, Dictionary<int, string?>? values)
        {
            if (values == null) return null;   // the short inline contact form has no Additional details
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

        /// <summary>One purchase line as the record and the timeline need it (CreatedAt gives a sale its time of day).</summary>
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

        /// <summary>The customer row with its risk row and the pending retention action, in one statement.</summary>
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

        /// <summary>The customer's retention actions for the timeline; Staff see only their own (as before).</summary>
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
            // the pending action is GET retention/actions?customerId=&status=Pending&page=1&size=1's first row (newest first;
            // Staff see only their own), which the panel asked for separately before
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

        /// <summary>The store's active fields, and any inactive one this record has a value for, with this record's value (one statement).</summary>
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
            db.Inquiries.AsNoTracking().Where(x => x.CustomerId == id).OrderByDescending(x => x.CreatedAt).Select(InteractionEndpoints.InquiryDto).ToListAsync(ct);

        private static Task<List<ComplaintView>> ComplaintsAsync(TenantCrmDbContext db, int id, CancellationToken ct) =>
            db.Complaints.AsNoTracking().Where(x => x.CustomerId == id).OrderByDescending(x => x.CreatedAt).Select(InteractionEndpoints.ComplaintDto).ToListAsync(ct);

        private static Task<List<FeedbackView>> FeedbackAsync(TenantCrmDbContext db, int id, CancellationToken ct) =>
            db.Feedback.AsNoTracking().Where(x => x.CustomerId == id).OrderByDescending(x => x.CreatedAt).Select(InteractionEndpoints.FeedbackDto).ToListAsync(ct);

        /// <summary>
        /// GET /customers/{id} (PERF-09): the record, its first history page (All, 50 rows) and the pending retention action, on three
        /// contexts at once: the head and the purchases; the inquiries and complaints; the fields, the feedback and the retention
        /// actions. Six or seven statements, two or three on the longest path (was 9 in a row, then 6 for the history and 3 for the
        /// action). The history is built from the same rows. Null when there is no such customer.
        /// </summary>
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

        /// <summary>The same answer on one context, in a row: after a save (POST, PUT), where the customer row is at hand.</summary>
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
                // Lab 2, Phase 11: the segment and its reasons (Standard and up; null otherwise)
                Segment = head?.Risk?.Segment,
                RiskReasons = head?.Risk?.Reasons,
                // flag and nudge (Lab 2 plan, Phase 9): active Required fields this record has no value for
                MissingRequired = fields.Where(x => x.Field.IsActive && x.Field.IsRequired && !x.Has).Select(x => x.Field.Label).ToList(),
                FieldValues = fields.Select(x => new FieldValueDto(x.Field.FieldId, x.Field.Label, x.Field.FieldType, x.Field.Choices, x.Field.IsActive,
                    x.Has ? x.Value : null)).ToList(),
                Inquiries = inquiries,
                Complaints = complaints,
                Feedback = feedback,
                Purchases = purchases.Select(p => p.View).ToList(),
                // PERF-09: the panel's pending retention action (Standard and up) and its history's first page (All, 50 rows)
                PendingActionId = head?.PendingActionId,
                History = HistoryPage(HistoryEntries(null, sales, inquiries, complaints, feedback, retention), null, 1, 50)
            };
        }

        /// <summary>
        /// One timeline (plan 5.4): sales (one per receipt), inquiries, waitlist entries, complaints, feedback and retention actions.
        /// Each kind in id order before the newest-first sort (the order the rows came from the database before), so ties keep their order.
        /// </summary>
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

        /// <summary>Newest first, q searching the title, the detail and the reference, then one page.</summary>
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
