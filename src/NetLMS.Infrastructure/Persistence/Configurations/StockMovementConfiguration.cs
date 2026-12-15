using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NetLMS.Domain.Inventory;

namespace NetLMS.Infrastructure.Persistence.Configurations;

internal sealed class StockMovementConfiguration : IEntityTypeConfiguration<StockMovement>
{
    public void Configure(EntityTypeBuilder<StockMovement> builder)
    {
        builder.HasOne<Library>().WithMany().HasForeignKey(movement => movement.LibraryId);
        builder.HasOne(movement => movement.SignedBy).WithMany().HasForeignKey(movement => movement.SignedById);
        builder.HasMany(movement => movement.Lines).WithOne(line => line.Movement).HasForeignKey(line => line.MovementId);
        builder.HasIndex(movement => new { movement.LibraryId, movement.CreatedAt });
    }
}
