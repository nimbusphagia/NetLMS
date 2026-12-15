using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NetLMS.Domain.Inventory;

namespace NetLMS.Infrastructure.Persistence.Configurations;

internal sealed class BookLabelConfiguration : IEntityTypeConfiguration<BookLabel>, IEntityTypeConfiguration<BookLabelRevision>
{
    public void Configure(EntityTypeBuilder<BookLabel> builder)
    {
        builder.ToTable("BookLabels", table => table.HasCheckConstraint("CK_BookLabels_Revision", "[Revision] > 0"));
        builder.Property(pattern => pattern.Layout).IsJson();
        builder.Property(pattern => pattern.Parts).IsJson();
        builder.Property(pattern => pattern.Code).HasMaxLength(255);
        builder.HasOne(pattern => pattern.Library).WithMany().HasForeignKey(pattern => pattern.LibraryId);
        builder.HasOne(pattern => pattern.Book).WithMany().HasForeignKey(pattern => pattern.BookId);
        builder.HasOne<LabelScheme>().WithMany().HasForeignKey(pattern => pattern.SchemeId);
        builder.HasIndex(pattern => new { pattern.LibraryId, pattern.BookId }, "UX_BookLabels_Book").IsUnique();
        builder.HasIndex(pattern => new { pattern.LibraryId, pattern.Code }, "UX_BookLabels_Code").IsUnique();
    }

    public void Configure(EntityTypeBuilder<BookLabelRevision> builder)
    {
        builder.Property(revision => revision.Parts).IsJson();
        builder.Property(revision => revision.Code).HasMaxLength(255);
        builder.HasOne(revision => revision.BookLabel).WithMany().HasForeignKey(revision => revision.BookLabelId);
        builder.HasOne<LabelScheme>().WithMany().HasForeignKey(revision => revision.SchemeId);
        builder.HasOne(revision => revision.ChangedBy).WithMany().HasForeignKey(revision => revision.ChangedById);
        builder.HasIndex(revision => new { revision.BookLabelId, revision.RevisionNumber }).IsUnique();
    }
}
