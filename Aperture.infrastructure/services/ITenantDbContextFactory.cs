using Aperture.infrastructure.data;

namespace Aperture.infrastructure.services
{
    public interface ITenantDbContextFactory
    {
        Task<TenantCrmDbContext> CreateAsync(int companyId);
    }
}
