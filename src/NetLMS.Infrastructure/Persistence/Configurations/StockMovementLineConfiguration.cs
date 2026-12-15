using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NetLMS.Domain.Inventory;

namespace NetLMS.Infrastructure.Persistence.Configurations;

internal sealed class StockMovementLineConfiguration : IEntityTypeConfiguration<StockMovementLine>
{
    public void Configure(EntityTypeBuilder<StockMovementLine> builder)
    {
        builder.ToTable("StockMovementLines");
        builder.HasOne(line => line.Copy).WithMany().HasForeignKey(line => line.CopyId);
        // A loss is recovered once
        builder.HasOne<StockMovementLine>().WithOne().HasForeignKey<StockMovementLine>(line => line.RecoveredLineId);
        builder.HasIndex(line => new { line.MovementId, line.CopyId }).IsUnique();
    }
}
