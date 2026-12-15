using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NetLMS.Domain.Accounts;
using NetLMS.Domain.Inventory;

namespace NetLMS.Infrastructure.Persistence.Configurations;

internal sealed class CopyConfiguration : IEntityTypeConfiguration<Copy>
{
    public void Configure(EntityTypeBuilder<Copy> builder)
    {
        builder.ToTable("Copies", table =>
        {
            table.HasCheckConstraint("CK_Copies_Iteration", "[Iteration] > 0");
            table.HasCheckConstraint("CK_Copies_Damage", "([DamagedAt] IS NULL AND [DamagedById] IS NULL) OR ([DamagedAt] IS NOT NULL AND [DamagedById] IS NOT NULL)");
            table.HasCheckConstraint(
                "CK_Copies_Placed",
                "([PlacedText] IS NULL AND [PlacedAt] IS NULL AND [PlacedById] IS NULL) OR ([PlacedText] IS NOT NULL AND [PlacedAt] IS NOT NULL AND [PlacedById] IS NOT NULL)");
        });
        builder.HasOne(copy => copy.Library).WithMany().HasForeignKey(copy => copy.LibraryId);
        builder.HasOne(copy => copy.Book).WithMany().HasForeignKey(copy => copy.BookId);
        // Through the library too, so a copy cannot stand on another library's shelf
        builder.HasOne(copy => copy.Shelf).WithMany()
            .HasForeignKey(copy => new { copy.LibraryId, copy.ShelfId })
            .HasPrincipalKey(shelf => new { shelf.LibraryId, shelf.Id });
        builder.HasOne<Account>().WithMany().HasForeignKey(copy => copy.DamagedById);
        builder.HasOne<Account>().WithMany().HasForeignKey(copy => copy.PlacedById);
        builder.Property(copy => copy.PlacedText).HasMaxLength(255);
        builder.HasOne<Copy>().WithOne().HasForeignKey<Copy>(copy => copy.TransferredFromId);
        // Copies that left the stock give their number up
        builder.HasIndex(copy => new { copy.LibraryId, copy.BookId, copy.Iteration }, "UX_Copies_Number")
            .IsUnique()
            .HasFilter("[Status] IN ('Available', 'OnLoan')");
        // Two copies on the shelves never show the same label, outdated ones included
        builder.HasIndex(copy => new { copy.LibraryId, copy.PlacedText }, "UX_Copies_PlacedText")
            .IsUnique()
            .HasFilter("[PlacedText] IS NOT NULL AND [Status] IN ('Available', 'OnLoan')");
    }
}
