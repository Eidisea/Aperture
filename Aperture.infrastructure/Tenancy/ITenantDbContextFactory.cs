using Aperture.Infrastructure.Data;

namespace Aperture.Infrastructure.Tenancy
{
    public interface ITenantDbContextFactory
    {
        Task<TenantCrmDbContext> CreateAsync(int companyId);
    }
}
