using System.Security.Claims;
using Aperture.Api.Auth;
using static Aperture.Api.Services.TenantApi;

namespace Aperture.Api.Services
{
    /// <summary>
    /// UC-03 customer profiles, picks, duplicate mobile checks, history timeline, consent and custom field values.
    /// Validation rules live here; EF queries and transactions live in ICustomerRepository.
    /// </summary>
    public sealed class CustomerService
    {
        private static readonly string[] CustomerSortKeys = { "name", "code", "lifetimeValue", "lastPurchaseDate", "salesCount", "createdAt" };

        private readonly ICustomerRepository _repo;

        public CustomerService(ICustomerRepository repo) => _repo = repo;

        public async Task<IResult> ListAsync(string? q, string? search, string? segment, string? status, bool? includeInactive,
            DateTime? addedFrom, DateTime? addedTo, DateTime? repeatFrom, DateTime? repeatTo, bool? detailsMissing,
            int? branchId, int? page, int? size, string? sortBy, string? sortDir, ClaimsPrincipal u, CancellationToken ct)
        {
            if (!TryParseSort(sortBy, sortDir, CustomerSortKeys, false, out var sort, out var sortErr)) return sortErr!;
            if (repeatFrom != null && repeatTo != null && repeatFrom.Value.Date > repeatTo.Value.Date)
                return FieldError("repeatFrom", "The start date must be on or before the end date.");
            var res = await _repo.ListAsync(u.RequireCompanyId(), u.Actor(), u.IsStandardOrUp(),
                q, search, segment, status, includeInactive, addedFrom, addedTo, repeatFrom, repeatTo,
                detailsMissing, branchId, page, size, sort, ct);
            return res.IsError ? ToErrorResult(res.Error!) : Results.Ok(res.Value);
        }

        public async Task<IResult> PicksAsync(ClaimsPrincipal u, CancellationToken ct) =>
            Results.Ok(await _repo.PicksAsync(u.RequireCompanyId(), ct));

        public async Task<IResult> ByMobileAsync(string n, ClaimsPrincipal u)
        {
            var key = MobileNumber.DuplicateKey(n);
            if (key == null) return BadRequest("Enter a mobile number with at least 7 digits.");
            var match = await _repo.FindByMobileAsync(u.RequireCompanyId(), key);
            return match == null ? Results.NoContent() : Results.Ok(match);
        }

        public async Task<IResult> HistoryAsync(int id, string? kind, string? q, int? branchId, int? page, int? size,
            ClaimsPrincipal u, CancellationToken ct)
        {
            var k = Clean(kind);
            if (k != null && !HistoryKinds.All.Contains(k))
                return BadRequest("kind must be Sale, Inquiry, Waitlist, Complaint, Feedback or Retention.");
            var res = await _repo.GetHistoryAsync(u.RequireCompanyId(), u.Actor(), u.IsStandardOrUp(),
                id, k, q, branchId, page, size, ct);
            return res.IsError ? ToErrorResult(res.Error!) : Results.Ok(res.Value);
        }

        public async Task<IResult> GetDetailAsync(int id, ClaimsPrincipal u, CancellationToken ct)
        {
            var detail = await _repo.GetDetailAsync(u.RequireCompanyId(), u.Actor(), u.IsStandardOrUp(), id, ct);
            return detail == null ? NotFound("The customer") : Results.Ok(detail);
        }

        public async Task<IResult> SaveCustomerAsync(CustomerSave body, ClaimsPrincipal u, SyncStamp? sync = null)
        {
            if (Validate(body) is IResult bad) return bad;
            var res = await _repo.CreateAsync(u.RequireCompanyId(), u.Actor(), u.IsStandardOrUp(), body, sync);
            return res.IsError ? ToErrorResult(res.Error!) : Results.Created($"/tenant/customers/{res.Value!.CustomerId}", res.Value);
        }

        public async Task<IResult> UpdateAsync(int id, CustomerSave body, ClaimsPrincipal u)
        {
            if (Validate(body) is IResult bad) return bad;
            var res = await _repo.UpdateAsync(u.RequireCompanyId(), u.Actor(), u.IsStandardOrUp(), id, body);
            return res.IsError ? ToErrorResult(res.Error!) : Results.Ok(res.Value);
        }

        public async Task<IResult> SetActiveAsync(int id, bool active, ClaimsPrincipal u) =>
            await _repo.SetActiveAsync(u.RequireCompanyId(), id, active) ? Results.NoContent() : NotFound("The customer");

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
    }
}
