using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NetLMS.Domain.Catalog;

namespace NetLMS.Infrastructure.Persistence.Configurations;

internal sealed class BookConfiguration : IEntityTypeConfiguration<Book>
{
    public void Configure(EntityTypeBuilder<Book> builder)
    {
        builder.ToTable("Books", table =>
        {
            table.HasCheckConstraint("CK_Books_PageCount", "[PageCount] > 0");
            table.HasCheckConstraint("CK_Books_CollectionVolume", "[CollectionVolume] IS NULL OR ([CollectionVolume] > 0 AND [CollectionId] IS NOT NULL)");
            table.HasCheckConstraint("CK_Books_SeriesVolume", "[SeriesVolume] IS NULL OR ([SeriesVolume] > 0 AND [SeriesId] IS NOT NULL)");
            // The composite keys below only hold when both of their columns are set
            table.HasCheckConstraint("CK_Books_CollectionPublisher", "[CollectionId] IS NULL OR [PublisherId] IS NOT NULL");
            table.HasCheckConstraint("CK_Books_SeriesAuthor", "[SeriesId] IS NULL OR [AuthorId] IS NOT NULL");
            table.HasCheckConstraint("CK_Books_SubcategoryCategory", "[SubcategoryId] IS NULL OR [CategoryId] IS NOT NULL");
            table.HasCheckConstraint(
                "CK_Books_DeweyNumber",
                "[DeweyNumber] LIKE '[0-9][0-9][0-9]' OR ([DeweyNumber] LIKE '[0-9][0-9][0-9].[0-9]%' AND SUBSTRING([DeweyNumber], 5, 255) NOT LIKE '%[^0-9]%')");
        });
        builder.HasCatalogScope();
        builder.Property(book => book.Title).HasMaxLength(255);
        builder.Property(book => book.Country).HasMaxLength(2);
        builder.Property(book => book.Isbn).HasMaxLength(13);
        builder.Property(book => book.DeweyNumber).HasMaxLength(255);

        builder.HasOne(book => book.Author).WithMany().HasForeignKey(book => book.AuthorId);
        builder.HasOne(book => book.Publisher).WithMany().HasForeignKey(book => book.PublisherId);
        builder.HasOne(book => book.Category).WithMany().HasForeignKey(book => book.CategoryId);
        // The collection of its publisher, the series of its first writer, the subcategory of its category
        builder.HasOne(book => book.Collection).WithMany()
            .HasForeignKey(book => new { book.PublisherId, book.CollectionId })
            .HasPrincipalKey(collection => new { collection.PublisherId, collection.Id });
        builder.HasOne(book => book.Series).WithMany()
            .HasForeignKey(book => new { book.AuthorId, book.SeriesId })
            .HasPrincipalKey(series => new { series.AuthorId, series.Id });
        builder.HasOne(book => book.Subcategory).WithMany()
            .HasForeignKey(book => new { book.CategoryId, book.SubcategoryId })
            .HasPrincipalKey(subcategory => new { subcategory.CategoryId, subcategory.Id });

        builder.OwnsMany(book => book.Contributors, contributor =>
        {
            contributor.ToTable("BookContributors");
            contributor.WithOwner().HasForeignKey("BookId");
            contributor.HasKey("BookId", nameof(BookContributor.Position));
            contributor.Property(c => c.Position).ValueGeneratedNever();
            contributor.HasOne(c => c.Author).WithMany().HasForeignKey(c => c.AuthorId);
        });
        builder.HasMany(book => book.Tags).WithMany().UsingEntity(
            "BookTags",
            tag => tag.HasOne(typeof(Tag)).WithMany().HasForeignKey("TagId"),
            book => book.HasOne(typeof(Book)).WithMany().HasForeignKey("BookId"));

        builder.HasIndex(book => new { book.OrganizationId, book.InstitutionId, book.Isbn }).IsUnique().HasFilter("[Isbn] IS NOT NULL");
        // Filtering by class or division is a prefix match
        builder.HasIndex(book => book.DeweyNumber);
    }
}
