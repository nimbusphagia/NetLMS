using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NetLMS.Domain.Inventory;

namespace NetLMS.Infrastructure.Persistence.Configurations;

internal sealed class ShelfConfiguration : IEntityTypeConfiguration<Shelf>
{
    public void Configure(EntityTypeBuilder<Shelf> builder)
    {
        builder.Property(shelf => shelf.Name).HasMaxLength(255);
        builder.Property(shelf => shelf.Description).HasMaxLength(255);
        builder.HasOne(shelf => shelf.Library).WithMany().HasForeignKey(shelf => shelf.LibraryId);
        builder.HasAlternateKey(shelf => new { shelf.LibraryId, shelf.Id });
        builder.HasIndex(shelf => new { shelf.LibraryId, shelf.Name }).IsUnique();
        builder.HasIndex(shelf => shelf.LibraryId, "UX_Shelves_Default").IsUnique().HasFilter("[IsDefault] = 1");
    }
}
