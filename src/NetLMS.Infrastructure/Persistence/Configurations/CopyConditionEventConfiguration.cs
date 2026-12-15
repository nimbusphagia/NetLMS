using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NetLMS.Domain.Inventory;

namespace NetLMS.Infrastructure.Persistence.Configurations;

internal sealed class CopyConditionEventConfiguration : IEntityTypeConfiguration<CopyConditionEvent>
{
    public void Configure(EntityTypeBuilder<CopyConditionEvent> builder)
    {
        builder.HasOne<Copy>().WithMany().HasForeignKey(conditionEvent => conditionEvent.CopyId);
        builder.HasOne(conditionEvent => conditionEvent.Actor).WithMany().HasForeignKey(conditionEvent => conditionEvent.ActorId);
    }
}
