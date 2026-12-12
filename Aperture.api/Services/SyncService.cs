using System.Security.Claims;
using Aperture.Api.Auth;
using static Aperture.Api.Services.TenantApi;

namespace Aperture.Api.Services
{
    /// <summary>POST /tenant/sync (Revisions R1): validates batch limits &amp; ordering; DB/lanes live in ISyncRepository.</summary>
    public sealed class SyncService
    {
        public const int MaxBatch = 100;

        private readonly ISyncRepository _repo;

        public SyncService(ISyncRepository repo) => _repo = repo;

        public async Task<IResult> SyncAsync(SyncBatch body, ClaimsPrincipal u)
        {
            if (body.Items == null || body.Items.Count == 0) return BadRequest("Nothing to sync.");
            if (body.Items.Count > MaxBatch) return BadRequest($"Send up to {MaxBatch} items at a time.");
            // contacts first (the others may point at them), then in the order they were made
            var ordered = body.Items.Select((x, i) => (x, i))
                .OrderBy(t => t.x.Kind == SyncKinds.Contact ? 0 : 1).ThenBy(t => t.x.CreatedAt ?? DateTime.MaxValue).ThenBy(t => t.i)
                .Select(t => t.x).ToList();
            return Results.Ok(await _repo.SyncBatchAsync(u.RequireCompanyId(), u.Actor(), u.IsStandardOrUp(), ordered));
        }
    }
}
