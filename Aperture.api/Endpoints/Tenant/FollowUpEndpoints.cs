using Aperture.Api.Auth;
using System.Security.Claims;
using Aperture.Api.Services;
using Aperture.Infrastructure.Tenancy;
using Aperture.Infrastructure.Time;
using static Aperture.Api.Endpoints.Tenant.TenantApi;

namespace Aperture.Api.Endpoints.Tenant
{
    public sealed record ComplaintFollowUp(int ComplaintId, int CustomerId, string CustomerName, string? ContactNumber,
        string ComplaintType, string Priority, string Details, string Status, string? ReceiptNo, DateTime CreatedAt,
        int AgeDays, bool Overdue, string CreatedByName);

    public sealed record ReadyToCall(int InquiryId, int CustomerId, string CustomerName, string? ContactNumber, int ProductId,
        string ItemName, int QuantityOnHand, string WaitlistStatus, DateTime WaitingSince, int WaitedDays, string CreatedByName);

    public sealed record InquiryFollowUp(int InquiryId, int CustomerId, string CustomerName, string? ContactNumber,
        string Subject, string? ItemName, DateTime CreatedAt, int AgeDays, string CreatedByName);

    /// <summary>
    /// Follow-ups (plan 5.3): work that needs someone to act now, computed and never stored. Three groups,
    /// each with its count: complaints to resolve, ready to call (back in stock with people waiting) and
    /// inquiries still Open past the store's follow-up days, plus retention actions due on Standard and up.
    /// scope: "mine" (what I logged) or "everyone"; Staff default to mine, everyone else to everyone. Each group
    /// is paged the same way (page, size). countsOnly=true answers the counts alone (the badge), with empty item lists.
    /// The queries live in <see cref="FollowUpService"/>.
    /// </summary>
    public static class FollowUpEndpoints
    {
        public const string Mine = FollowUpService.Mine, Everyone = FollowUpService.Everyone;

        public static void MapFollowUpEndpoints(this RouteGroupBuilder tenant)
        {
            tenant.MapGet("/follow-ups", async (string? scope, string? q, int? branchId, int? page, int? size, bool? countsOnly, ITenantDbContextFactory f,
                ClaimsPrincipal u, CancellationToken ct) =>
            {
                var sc = (Clean(scope) ?? FollowUpAsk.DefaultScope(u)).ToLowerInvariant();
                if (sc is not (Mine or Everyone)) return BadRequest("scope must be mine or everyone.");
                await using var db = await f.OpenAsync(u);
                var (scopeBranch, scopeErr) = await ResolveBranchScopeAsync(db, u, branchId, ct);
                if (scopeErr != null) return scopeErr;
                var settings = await SettingsEndpoints.GetAsync(db);
                var ask = new FollowUpAsk(u.Actor(), sc == Mine, Clean(q), settings, u.IsStandardOrUp(), StoreClock.Now, scopeBranch);
                if (countsOnly == true) return Results.Ok(await FollowUpService.PageAsync(db, null, sc, ask, page, size, ct));
                await using var db2 = await f.OpenAsync(u);
                return Results.Ok(await FollowUpService.PageAsync(db, db2, sc, ask, page, size, ct));
            });
        }
    }
}
