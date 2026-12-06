using Aperture.api.Auth;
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
        Dictionary<int, string?>? FieldValues);

    public sealed record CustomerSummary(
        int CustomerId, string CustomerCode, string CustomerName, string? ContactNumber, string? EmailAddress,
        bool IsActive, int PurchaseCount, decimal LifetimeValue, DateTime? LastPurchaseDate, string Segment,
        string Status, int SalesCount);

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
        private static readonly Expression<Func<Purchase, PurchaseView>> ToPurchaseView = p => new PurchaseView(
            p.PurchaseId, p.CustomerId, p.Customer!.CustomerName, p.ReceiptNo, p.ProductId, p.ItemName, p.CategoryId,
            p.Category!.Name, p.Quantity, p.Amount, p.PaymentMethod, p.PurchaseDate, p.IsVoided, p.VoidReason, p.VoidedAt,
            p.CreatedByName);

        public static void MapCustomerEndpoints(this RouteGroupBuilder tenant)
        {
            // List and search (q: name, code, phone, email, or any custom field value). Segment (Standard and up):
            // New, Active, At risk or Lost from vw_CustomerRisk; null for contacts with no sale, inactive people and Basic stores.
            // status: Contact, Customer or Inactive ("prospect" is accepted for Contact).
            // addedFrom / addedTo: people added in a period (Home's "New customers").
            tenant.MapGet("/customers", async (string? q, string? search, string? segment, string? status, bool? includeInactive,
                DateTime? addedFrom, DateTime? addedTo, bool? detailsMissing, int? page, int? size, ITenantDbContextFactory f, ClaimsPrincipal u,
                CancellationToken ct) =>
            {
                await using var db = await f.OpenAsync(u);
                var segments = u.IsStandardOrUp();
                var query = db.Customers.AsNoTracking()
                    .Where(c => includeInactive == true || segment == CustomerSegments.Inactive || status == PersonStatus.Inactive || c.IsActive);
                if (addedFrom != null) query = query.Where(c => c.CreatedAt >= addedFrom.Value.Date);
                // "Details missing" (Lab 2 plan, Phase 9): an active Required custom field with no value
                if (detailsMissing == true)
                    query = query.Where(c => db.CustomFields.Any(x => x.IsActive && x.IsRequired
                        && !db.CustomerFieldValues.Any(v => v.CustomerId == c.CustomerId && v.FieldId == x.FieldId)));
                if (addedTo != null) { var end = addedTo.Value.Date.AddDays(1); query = query.Where(c => c.CreatedAt < end); }
                var term = Clean(q) ?? Clean(search);
                if (term != null)
                    query = query.Where(c => c.CustomerName.Contains(term) || c.CustomerCode.Contains(term)
                        || (c.ContactNumber != null && c.ContactNumber.Contains(term))
                        || (c.EmailAddress != null && c.EmailAddress.Contains(term))
                        || db.CustomerFieldValues.Any(v => v.CustomerId == c.CustomerId && v.Value.Contains(term)));

                var rows = query.Select(c => new
                {
                    c.CustomerId, c.CustomerCode, c.CustomerName, c.ContactNumber, c.EmailAddress, c.IsActive, c.CreatedAt,
                    Count = db.Purchases.Count(p => p.CustomerId == c.CustomerId && !p.IsVoided),
                    Value = db.Purchases.Where(p => p.CustomerId == c.CustomerId && !p.IsVoided).Sum(p => (decimal?)p.Amount) ?? 0m,
                    Last = db.Purchases.Where(p => p.CustomerId == c.CustomerId && !p.IsVoided).Max(p => (DateTime?)p.PurchaseDate),
                    Sales = db.Purchases.Where(p => p.CustomerId == c.CustomerId && !p.IsVoided).Select(p => p.ReceiptNo).Distinct().Count(),
                    Risk = db.CustomerRisk.Where(r => segments && r.CustomerId == c.CustomerId).Select(r => r.Segment).FirstOrDefault()
                })
                .Select(x => new
                {
                    x.CustomerId, x.CustomerCode, x.CustomerName, x.ContactNumber, x.EmailAddress, x.IsActive, x.Count, x.Value, x.Last,
                    x.Sales,
                    Status = !x.IsActive ? PersonStatus.Inactive : x.Count > 0 ? PersonStatus.Customer : PersonStatus.Contact,
                    Segment = x.IsActive ? x.Risk : null
                });

                if (Clean(segment) is string seg)
                    rows = seg == CustomerSegments.Inactive ? rows.Where(r => !r.IsActive)
                        : segments ? rows.Where(r => r.Segment == seg) : rows.Where(r => false);
                if (Clean(status) is string st)
                {
                    if (st.Equals("prospect", StringComparison.OrdinalIgnoreCase)) st = PersonStatus.Contact;
                    rows = rows.Where(r => r.Status == st);
                }
                return Results.Ok(await rows.OrderBy(r => r.CustomerName)
                    .Select(x => new CustomerSummary(x.CustomerId, x.CustomerCode, x.CustomerName, x.ContactNumber,
                        x.EmailAddress, x.IsActive, x.Count, x.Value, x.Last, x.Segment, x.Status, x.Sales))
                    .ToPagedAsync(page, size, ct));
            });

            // The offline copy's customers (Revisions R1, PERF-03): every active person, lean (no totals), in one call, the same
            // people and status the default list shows. Not a paged list: the client keeps all of them for offline pickers.
            tenant.MapGet("/customers/picks", async (ITenantDbContextFactory f, ClaimsPrincipal u, CancellationToken ct) =>
            {
                await using var db = await f.OpenAsync(u);
                var items = await db.Customers.AsNoTracking().Where(c => c.IsActive).OrderBy(c => c.CustomerName)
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
            tenant.MapGet("/customers/{id:int}/history", async (int id, string? kind, string? q, int? page, int? size,
                ITenantDbContextFactory f, ClaimsPrincipal u) =>
            {
                var k = Clean(kind);
                if (k != null && !HistoryKinds.All.Contains(k)) return BadRequest("kind must be Sale, Inquiry, Waitlist, Complaint, Feedback or Retention.");
                await using var db = await f.OpenAsync(u);
                if (!await db.Customers.AnyAsync(c => c.CustomerId == id)) return NotFound("The customer");
                var entries = new List<HistoryEntry>();

                if (k is null or HistoryKinds.Sale)
                {
                    var lines = await db.Purchases.AsNoTracking().Where(p => p.CustomerId == id && p.ReceiptNo != null)
                        .Select(p => new { p.ReceiptNo, p.PurchaseId, p.PurchaseDate, p.CreatedAt, p.ItemName, p.Amount, p.IsVoided, p.CreatedByName })
                        .ToListAsync();
                    entries.AddRange(lines.GroupBy(l => l.ReceiptNo!).Select(g =>
                    {
                        var first = g.OrderBy(l => l.PurchaseId).First();
                        var voided = g.All(l => l.IsVoided);
                        var n = g.Count();
                        return new HistoryEntry(HistoryKinds.Sale, g.Key, first.PurchaseDate.Date + first.CreatedAt.TimeOfDay,
                            $"OR {g.Key}", n > 1 ? $"{first.ItemName} + {n - 1} more" : first.ItemName,
                            voided ? SaleStatus.Voided : SaleStatus.Recorded, g.Sum(l => l.Amount), first.CreatedByName);
                    }));
                }
                if (k is null or HistoryKinds.Inquiry or HistoryKinds.Waitlist)
                {
                    var inquiries = await db.Inquiries.AsNoTracking().Where(x => x.CustomerId == id)
                        .Select(x => new { x.InquiryId, x.Subject, x.Status, x.WaitlistStatus, x.CreatedAt, x.CreatedByName,
                            Item = x.Product != null ? x.Product.ProductName : null }).ToListAsync();
                    foreach (var x in inquiries)
                    {
                        var onWaitlist = x.WaitlistStatus != null;
                        if (k == HistoryKinds.Waitlist && !onWaitlist) continue;
                        if (k == HistoryKinds.Inquiry && onWaitlist) continue;
                        entries.Add(onWaitlist
                            ? new HistoryEntry(HistoryKinds.Waitlist, x.InquiryId.ToString(), x.CreatedAt, $"Waiting for {x.Item ?? "an item"}",
                                x.Subject, x.WaitlistStatus!, null, x.CreatedByName)
                            : new HistoryEntry(HistoryKinds.Inquiry, x.InquiryId.ToString(), x.CreatedAt, x.Subject,
                                x.Item ?? "", x.Status, null, x.CreatedByName));
                    }
                }
                if (k is null or HistoryKinds.Complaint)
                    entries.AddRange((await db.Complaints.AsNoTracking().Where(x => x.CustomerId == id)
                        .Select(x => new { x.ComplaintId, Type = x.ComplaintType!.Name, x.Priority, x.Details, x.Status, x.CreatedAt, x.CreatedByName, x.ReceiptNo })
                        .ToListAsync())
                        .Select(x => new HistoryEntry(HistoryKinds.Complaint, x.ComplaintId.ToString(), x.CreatedAt,
                            $"{x.Type} · {x.Priority}" + (x.ReceiptNo != null ? $" · OR {x.ReceiptNo}" : ""), x.Details, x.Status, null, x.CreatedByName)));
                if (k is null or HistoryKinds.Feedback)
                    entries.AddRange((await db.Feedback.AsNoTracking().Where(x => x.CustomerId == id)
                        .Select(x => new { x.FeedbackId, x.Rating, x.Comment, x.CreatedAt, x.CreatedByName }).ToListAsync())
                        .Select(x => new HistoryEntry(HistoryKinds.Feedback, x.FeedbackId.ToString(), x.CreatedAt,
                            $"Rated {x.Rating} of 5", x.Comment ?? "", "Recorded", null, x.CreatedByName)));

                if ((k is null or HistoryKinds.Retention) && u.IsStandardOrUp())
                {
                    var me = u.GetUserId();
                    var staff = u.IsInRole(Aperture.infrastructure.identity.AppRoles.Staff);
                    entries.AddRange((await db.RetentionActions.AsNoTracking().Where(a => a.CustomerId == id && (!staff || a.AssignedToUserId == me))
                        .Select(a => new { a.ActionId, Type = a.ActionType!.Name, a.Justification, a.Status, a.CreatedAt, a.CreatedByName, a.AssignedToName })
                        .ToListAsync())
                        .Select(a => new HistoryEntry(HistoryKinds.Retention, a.ActionId.ToString(), a.CreatedAt, $"{a.Type} · for {a.AssignedToName}",
                            a.Justification, a.Status, null, a.CreatedByName)));
                }

                IEnumerable<HistoryEntry> rows = entries.OrderByDescending(e => e.At);
                if (Clean(q) is string term)
                    rows = rows.Where(e => e.Title.Contains(term, StringComparison.OrdinalIgnoreCase)
                        || e.Detail.Contains(term, StringComparison.OrdinalIgnoreCase) || e.Ref.Contains(term, StringComparison.OrdinalIgnoreCase));
                return Results.Ok(rows.ToPaged(page, size));
            });

            // Detail: profile, lifetime value, additional details and the full interaction / purchase history.
            tenant.MapGet("/customers/{id:int}", async (int id, ITenantDbContextFactory f, ClaimsPrincipal u, CancellationToken ct) =>
            {
                await using var db = await f.OpenAsync(u);
                var c = await db.Customers.AsNoTracking().FirstOrDefaultAsync(x => x.CustomerId == id, ct);
                if (c == null) return NotFound("The customer");
                return Results.Ok(await BuildDetailAsync(db, c, u.IsStandardOrUp()));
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
                customer.ContactNumber = Clean(body.ContactNumber);
                customer.EmailAddress = Clean(body.EmailAddress);
                customer.Address = Clean(body.Address);

                await using var tx = await db.Database.BeginTransactionAsync();
                await db.SaveChangesAsync();
                var fieldError = await SaveFieldValuesAsync(db, id, body.FieldValues);
                if (fieldError != null) { await tx.RollbackAsync(); return BadRequest(fieldError); }
                await tx.CommitAsync();

                return Results.Ok(await BuildDetailAsync(db, customer, u.IsStandardOrUp()));
            });

            // Deactivate (never delete): history and lifetime value stay intact.
            tenant.MapPost("/customers/{id:int}/deactivate", async (int id, ITenantDbContextFactory f, ClaimsPrincipal u) =>
            {
                await using var db = await f.OpenAsync(u);
                var rows = await db.Customers.Where(x => x.CustomerId == id)
                    .ExecuteUpdateAsync(s => s.SetProperty(x => x.IsActive, false));
                return rows == 0 ? NotFound("The customer") : Results.NoContent();
            });

            tenant.MapPost("/customers/{id:int}/reactivate", async (int id, ITenantDbContextFactory f, ClaimsPrincipal u) =>
            {
                await using var db = await f.OpenAsync(u);
                var rows = await db.Customers.Where(x => x.CustomerId == id)
                    .ExecuteUpdateAsync(s => s.SetProperty(x => x.IsActive, true));
                return rows == 0 ? NotFound("The customer") : Results.NoContent();
            });
        }


        /// <summary>The save behind POST /customers, also used by POST /tenant/sync with a SyncStamp (Revisions R1).</summary>
        public static async Task<IResult> SaveCustomerAsync(CustomerSave body, ITenantDbContextFactory f, ClaimsPrincipal u, SyncStamp? sync)
        {
            var error = Validate(body);
            if (error != null) return error;
            await using var db = await f.OpenAsync(u);
            if (await DuplicateMobileAsync(db, body.ContactNumber, null) is IResult taken) return taken;

            var customer = new Customer
            {
                CustomerCode = await NextCodeAsync(db),
                CustomerName = body.CustomerName.Trim(),
                ContactNumber = Clean(body.ContactNumber),
                EmailAddress = Clean(body.EmailAddress),
                Address = Clean(body.Address),
                BranchId = u.Actor().BranchId,
                IsActive = true,
                CreatedAt = sync?.CreatedAt ?? DateTime.Now,
                SyncedAt = sync?.SyncedAt, ClientRowId = sync?.ClientRowId   // set when it arrived through sync (Revisions R1)
            };

            await using var tx = await db.Database.BeginTransactionAsync();
            db.Customers.Add(customer);
            await db.SaveChangesAsync();
            // An empty map is "not given": the short "+ Add contact" box queued {} before FLD-01 was fixed, and those items still sync
            var values = body.FieldValues is { Count: 0 } ? null : body.FieldValues;
            var fieldError = await SaveFieldValuesAsync(db, customer.CustomerId, values);
            if (fieldError != null) { await tx.RollbackAsync(); return BadRequest(fieldError); }
            if (sync != null)   // the contact's field values arrived with it
                await db.CustomerFieldValues.Where(v => v.CustomerId == customer.CustomerId)
                    .ExecuteUpdateAsync(x => x.SetProperty(v => v.SyncedAt, sync.SyncedAt));
            await tx.CommitAsync();

            return Results.Created($"/tenant/customers/{customer.CustomerId}", await BuildDetailAsync(db, customer, u.IsStandardOrUp()));
        }

        /// <summary>The last 10 digits of a mobile number (63 country code dropped), or null if it has under 7 digits.</summary>
        public static string? MobileKey(string? raw)
        {
            var digits = new string((raw ?? "").Where(char.IsDigit).ToArray());
            if (digits.Length < 7) return null;
            return digits.Length > 10 ? digits[^10..] : digits;
        }

        private static IResult FieldProblem(string field, string message, int status = 400, Dictionary<string, object?>? extra = null)
        {
            var ext = extra ?? new Dictionary<string, object?>();
            ext["field"] = field;
            return Results.Problem(message, statusCode: status, extensions: ext);
        }

        /// <summary>Plan 5.4: full name required; mobile number required, 11 digits; email optional, a valid format.</summary>
        private static IResult? Validate(CustomerSave b)
        {
            if (string.IsNullOrWhiteSpace(b.CustomerName)) return FieldProblem("customerName", "Enter the full name.");
            if (b.CustomerName.Trim().Length > 200) return FieldProblem("customerName", "Full name: 200 characters or fewer.");
            var digits = new string((b.ContactNumber ?? "").Where(char.IsDigit).ToArray());
            if (digits.Length == 0) return FieldProblem("contactNumber", "Enter the mobile number.");
            if (digits.Length != 11 || !digits.StartsWith("09"))
                return FieldProblem("contactNumber", "Enter the 11-digit mobile number, like 0917 555 0142.");
            if (b.EmailAddress is { Length: > 0 } email && !System.Text.RegularExpressions.Regex.IsMatch(email.Trim(), @"^[^@\s]+@[^@\s]+\.[^@\s]+$"))
                return FieldProblem("emailAddress", "Check the email address, like name@example.com.");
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

        private static async Task<string> NextCodeAsync(TenantCrmDbContext db)
        {
            var codes = await db.Customers.Where(c => c.CustomerCode.StartsWith("CUST")).Select(c => c.CustomerCode).ToListAsync();
            var max = codes.Select(c => int.TryParse(c.Substring(4), out var n) ? n : 0).DefaultIfEmpty(0).Max();
            return $"CUST{max + 1:000}";
        }

        /// <summary>Saves "Additional details". Empty value = remove; only active fields can be filled in.</summary>
        private static async Task<string?> SaveFieldValuesAsync(TenantCrmDbContext db, int customerId, Dictionary<int, string?>? values)
        {
            if (values == null) return null;   // the short inline contact form has no Additional details
            foreach (var req in await db.CustomFields.AsNoTracking().Where(x => x.IsActive && x.IsRequired).ToListAsync())
                if (!values.TryGetValue(req.FieldId, out var given) || string.IsNullOrWhiteSpace(given))
                    return $"Enter {req.Label}.";
            if (values.Count == 0) return null;
            var fields = await db.CustomFields.Where(x => values.Keys.Contains(x.FieldId)).ToDictionaryAsync(x => x.FieldId);
            var existing = await db.CustomerFieldValues.Where(v => v.CustomerId == customerId).ToDictionaryAsync(v => v.FieldId);

            foreach (var (fieldId, raw) in values)
            {
                if (!fields.TryGetValue(fieldId, out var field)) return $"Custom field {fieldId} does not exist.";
                var (value, error) = StoreListEndpoints.ValidateFieldValue(field, raw);
                if (error != null) return error;

                existing.TryGetValue(fieldId, out var row);
                if (value == null)
                {
                    if (row != null) db.CustomerFieldValues.Remove(row);
                }
                else if (row == null)
                {
                    if (!field.IsActive) return $"{field.Label} is no longer in use.";
                    db.CustomerFieldValues.Add(new CustomerFieldValue { CustomerId = customerId, FieldId = fieldId, Value = value });
                }
                else row.Value = value;
            }
            await db.SaveChangesAsync();
            return null;
        }

        public static async Task<object> BuildDetailAsync(TenantCrmDbContext db, Customer c, bool segments = false)
        {
            var id = c.CustomerId;
            var risk = segments && c.IsActive ? await db.CustomerRisk.AsNoTracking().FirstOrDefaultAsync(r => r.CustomerId == id) : null;
            var purchases = await db.Purchases.AsNoTracking().Where(p => p.CustomerId == id)
                .OrderByDescending(p => p.PurchaseDate).ThenByDescending(p => p.PurchaseId)
                .Select(ToPurchaseView).ToListAsync();
            var live = purchases.Where(p => !p.IsVoided).ToList();

            var values = await db.CustomerFieldValues.AsNoTracking().Where(v => v.CustomerId == id).ToDictionaryAsync(v => v.FieldId, v => v.Value);
            var fields = await db.CustomFields.AsNoTracking().Where(x => x.IsActive || values.Keys.Contains(x.FieldId))
                .OrderBy(x => x.SortOrder).ThenBy(x => x.Label).ToListAsync();

            return new
            {
                c.CustomerId, c.CustomerCode, c.CustomerName, c.ContactNumber, c.EmailAddress, c.Address,
                c.IsActive, c.CreatedAt, c.BranchId,
                PurchaseCount = live.Count,
                SalesCount = live.Select(p => p.ReceiptNo).Distinct().Count(),
                FirstSaleDate = live.Count == 0 ? (DateTime?)null : live.Min(p => p.PurchaseDate),
                OpenComplaints = await db.Complaints.CountAsync(x => x.CustomerId == id && x.Status != ComplaintStatus.Resolved),
                Status = !c.IsActive ? PersonStatus.Inactive : live.Count > 0 ? PersonStatus.Customer : PersonStatus.Contact,
                LifetimeValue = live.Sum(p => p.Amount),
                LastPurchaseDate = live.Count == 0 ? (DateTime?)null : live.Max(p => p.PurchaseDate),
                // Lab 2, Phase 11: the segment and its reasons (Standard and up; null otherwise)
                Segment = risk?.Segment,
                RiskReasons = risk?.Reasons,
                // flag and nudge (Lab 2 plan, Phase 9): active Required fields this record has no value for
                MissingRequired = fields.Where(x => x.IsActive && x.IsRequired && !values.ContainsKey(x.FieldId)).Select(x => x.Label).ToList(),
                FieldValues = fields.Select(x => new FieldValueDto(x.FieldId, x.Label, x.FieldType, x.Choices, x.IsActive,
                    values.TryGetValue(x.FieldId, out var v) ? v : null)).ToList(),
                Inquiries = await db.Inquiries.AsNoTracking().Where(x => x.CustomerId == id)
                    .OrderByDescending(x => x.CreatedAt).Select(InteractionEndpoints.InquiryDto).ToListAsync(),
                Complaints = await db.Complaints.AsNoTracking().Where(x => x.CustomerId == id)
                    .OrderByDescending(x => x.CreatedAt).Select(InteractionEndpoints.ComplaintDto).ToListAsync(),
                Feedback = await db.Feedback.AsNoTracking().Where(x => x.CustomerId == id)
                    .OrderByDescending(x => x.CreatedAt).Select(InteractionEndpoints.FeedbackDto).ToListAsync(),
                Purchases = purchases
            };
        }
    }
}
