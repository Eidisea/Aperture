using Aperture.Domain.Entities;
using Aperture.Domain.Interfaces;
using Aperture.Domain.Models.Branches;
using Aperture.Domain.Models.Common;
using Aperture.Infrastructure.Data;
using Aperture.Infrastructure.Tenancy;
using Microsoft.EntityFrameworkCore;
using static Aperture.Infrastructure.Repositories.RepoHelpers;

namespace Aperture.Infrastructure.Repositories
{
    public sealed class BranchRepository : IBranchRepository
    {
        private readonly ITenantDbContextFactory _factory;
        private readonly MasterCrmDbContext _master;

        public BranchRepository(ITenantDbContextFactory factory, MasterCrmDbContext master)
        {
            _factory = factory;
            _master = master;
        }

        public async Task<Paged<BranchView>> ListAsync(int companyId, string? q, bool showInactive, int? page, int? size, CancellationToken ct = default)
        {
            await using var db = await _factory.CreateAsync(companyId);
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

        public async Task<RepoResult<BranchView>> CreateAsync(int companyId, string name, string? address, bool isActive, CancellationToken ct = default)
        {
            await using var db = await _factory.CreateAsync(companyId);
            var exists = await db.Branches.AsNoTracking()
                .AnyAsync(b => b.BranchName.ToLower() == name.ToLower(), ct);
            if (exists)
                return RepoResult<BranchView>.Fail(RepoErrors.Field("branchName", $"A branch named '{name}' already exists.", 409));

            var branch = new Branch
            {
                BranchName = name,
                Address = address,
                IsActive = isActive
            };
            db.Branches.Add(branch);
            await db.SaveChangesAsync(ct);
            if (branch.IsActive)
                await MessagingRepository.EnsureBranchTeamConversationAsync(db, branch.BranchId, ct);

            return RepoResult<BranchView>.Ok(new BranchView(branch.BranchId, branch.BranchName, branch.Address, branch.IsActive, 0,
                branch.BranchId == Branch.MainBranchId));
        }

        public async Task<RepoResult<BranchView>> UpdateAsync(int companyId, int id, string name, string? address, bool isActive, CancellationToken ct = default)
        {
            await using var db = await _factory.CreateAsync(companyId);
            var branch = await db.Branches.FirstOrDefaultAsync(b => b.BranchId == id, ct);
            if (branch == null) return RepoResult<BranchView>.Fail(RepoErrors.NotFound("The branch"));

            if (branch.BranchId == Branch.MainBranchId && !isActive)
                return RepoResult<BranchView>.Fail(RepoErrors.Field("isActive", "Main Branch cannot be deactivated."));

            var duplicate = await db.Branches.AsNoTracking()
                .AnyAsync(b => b.BranchId != id && b.BranchName.ToLower() == name.ToLower(), ct);
            if (duplicate)
                return RepoResult<BranchView>.Fail(RepoErrors.Field("branchName", $"A branch named '{name}' already exists.", 409));

            branch.BranchName = name;
            branch.Address = address;
            branch.IsActive = isActive;
            await db.SaveChangesAsync(ct);

            var userCount = await _master.Users.AsNoTracking()
                .CountAsync(x => x.CompanyId == companyId && x.IsActive && x.BranchId == branch.BranchId, ct);

            return RepoResult<BranchView>.Ok(new BranchView(branch.BranchId, branch.BranchName, branch.Address, branch.IsActive,
                userCount, branch.BranchId == Branch.MainBranchId));
        }

        public async Task<bool> ExistsAsync(int companyId, int branchId, CancellationToken ct = default)
        {
            await using var db = await _factory.CreateAsync(companyId);
            return await db.Branches.AsNoTracking().AnyAsync(b => b.BranchId == branchId, ct);
        }

        public async Task<string> GetNameAsync(int companyId, int? branchId, CancellationToken ct = default)
        {
            if (branchId == null) return "All branches";
            await using var db = await _factory.CreateAsync(companyId);
            return await ResolveBranchNameAsync(db, branchId, ct);
        }
    }
}
