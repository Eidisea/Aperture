using Aperture.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Aperture.Infrastructure.Data.Configurations.Tenant
{
    public sealed class RetentionActionTypeConfiguration : IEntityTypeConfiguration<RetentionActionType>
    {
        public void Configure(EntityTypeBuilder<RetentionActionType> e)
        {
            e.HasKey(x => x.ActionTypeId);
            e.Property(x => x.Name).HasMaxLength(60).IsRequired();
            e.HasIndex(x => x.Name).IsUnique();
            e.Property(x => x.Code).HasMaxLength(20);
            e.HasIndex(x => x.Code).IsUnique().HasFilter("[Code] IS NOT NULL");
            e.HasData(
                new RetentionActionType { ActionTypeId = 1, Name = "Maintenance voucher", SortOrder = 1 },
                new RetentionActionType { ActionTypeId = 2, Name = "Sensor cleaning reminder", SortOrder = 2 },
                new RetentionActionType { ActionTypeId = 3, Name = "Personal offer", SortOrder = 3 },
                new RetentionActionType { ActionTypeId = 4, Name = "Follow-up call", SortOrder = 4 },
                new RetentionActionType { ActionTypeId = 5, Name = "Priority service", SortOrder = 5 },
                new RetentionActionType { ActionTypeId = 6, Name = "Loyalty discount", SortOrder = 6 });
        }
    }
}
