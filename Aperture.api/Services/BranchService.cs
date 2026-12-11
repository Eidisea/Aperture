using System.Security.Claims;
using Aperture.api.Auth;
using Aperture.api.Endpoints.Tenant;
using Aperture.domain.entities;
using Aperture.infrastructure.data;
using Aperture.infrastructure.identity;
using Aperture.infrastructure.services;
using Microsoft.EntityFrameworkCore;
using static Aperture.api.Endpoints.Tenant.TenantApi;

namespace Aperture.api.Services
{
    public sealed record BranchSave(string? BranchName, string? Address, bool IsActive = true);

    public sealed record BranchView(int BranchId, string BranchName, string? Address, bool IsActive, int UserCount, bool IsMain);

    /// <summary>UC-08 Branch management (Final Lab, LF-R1 / LF-R2): list, create, and update branches without schema changes.</summary>
    public sealed class BranchService
    {
        private readonly ITenantDbContextFactory _factory;
        private readonly MasterCrmDbContext _master;

        public BranchService(ITenantDbContextFactory factory, MasterCrmDbContext master)
        {
            _factory = factory;
            _master = master;
        }

        public async Task<Paged<BranchView>> ListAsync(ClaimsPrincipal u, string? q, bool? includeInactive,
            int? page, int? size, CancellationToken ct = default)
        {
            var companyId = u.RequireCompanyId();
            var showInactive = includeInactive == true && u.IsInRole(AppRoles.AdminClient);

            await using var db = await _factory.OpenAsync(u);
            var query = db.Branches.AsNoTracking().Where(b => showInactive || b.IsActive);
            if (Clean(q) is string term)
                query = query.Where(b => b.BranchName.Contains(term) || (b.Address != null && b.Address.Contains(term)));

            var branchesTask = query.OrderBy(b => b.BranchId).ToListAsync(ct);
            var countsTask = _master.Users.AsNoTracking()
                .Where(x => x.CompanyId == companyId && x.IsActive)
                .GroupBy(x => x.BranchId)
                .Select(g => new { BranchId = g.Key, Count = g.Count() })
                .ToDictionaryAsync(x => x.BranchId, x => x.Count, ct);
            await Task.WhenAll(branchesTask, countsTask);

            var counts = await countsTask;
            var views = (await branchesTask).Select(b => new BranchView(
                b.BranchId, b.BranchName, b.Address, b.IsActive,
                counts.TryGetValue(b.BranchId, out var c) ? c : 0,
                b.BranchId == Branch.MainBranchId));
            return views.ToPaged(page, size);
        }

        public async Task<IResult> CreateAsync(ClaimsPrincipal u, BranchSave body, CancellationToken ct = default)
        {
            if (!u.IsPremium())
                return Forbidden("Branch management comes with the Premium plan.");

            var name = Clean(body.BranchName);
            var address = Clean(body.Address);
            if (name == null) return FieldError("branchName", "Enter a branch name.");
            if (name.Length > 80) return FieldError("branchName", "Keep the branch name under 80 characters.");
            if (address is { Length: > 200 }) return FieldError("address", "Keep the address under 200 characters.");

            await using var db = await _factory.OpenAsync(u);
            var exists = await db.Branches.AsNoTracking()
                .AnyAsync(b => b.BranchName.ToLower() == name.ToLower(), ct);
            if (exists)
                return FieldError("branchName", $"A branch named '{name}' already exists.", status: 409);

            var branch = new Branch
            {
                BranchName = name,
                Address = address,
                IsActive = body.IsActive
            };
            db.Branches.Add(branch);
            await db.SaveChangesAsync(ct);

            var view = new BranchView(branch.BranchId, branch.BranchName, branch.Address, branch.IsActive, 0,
                branch.BranchId == Branch.MainBranchId);
            return Results.Created($"/tenant/branches/{branch.BranchId}", view);
        }

        public async Task<IResult> UpdateAsync(ClaimsPrincipal u, int id, BranchSave body, CancellationToken ct = default)
        {
            if (!u.IsPremium())
                return Forbidden("Branch management comes with the Premium plan.");

            var name = Clean(body.BranchName);
            var address = Clean(body.Address);
            if (name == null) return FieldError("branchName", "Enter a branch name.");
            if (name.Length > 80) return FieldError("branchName", "Keep the branch name under 80 characters.");
            if (address is { Length: > 200 }) return FieldError("address", "Keep the address under 200 characters.");

            await using var db = await _factory.OpenAsync(u);
            var branch = await db.Branches.FirstOrDefaultAsync(b => b.BranchId == id, ct);
            if (branch == null) return NotFound("The branch");

            if (branch.BranchId == Branch.MainBranchId && !body.IsActive)
                return FieldError("isActive", "Main Branch cannot be deactivated.");

            var duplicate = await db.Branches.AsNoTracking()
                .AnyAsync(b => b.BranchId != id && b.BranchName.ToLower() == name.ToLower(), ct);
            if (duplicate)
                return FieldError("branchName", $"A branch named '{name}' already exists.", status: 409);

            branch.BranchName = name;
            branch.Address = address;
            branch.IsActive = body.IsActive;
            await db.SaveChangesAsync(ct);

            var companyId = u.RequireCompanyId();
            var userCount = await _master.Users.AsNoTracking()
                .CountAsync(x => x.CompanyId == companyId && x.IsActive && x.BranchId == branch.BranchId, ct);

            return Results.Ok(new BranchView(branch.BranchId, branch.BranchName, branch.Address, branch.IsActive,
                userCount, branch.BranchId == Branch.MainBranchId));
        }
    }
}
