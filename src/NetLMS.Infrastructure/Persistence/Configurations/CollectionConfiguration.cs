using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NetLMS.Domain.Catalog;

namespace NetLMS.Infrastructure.Persistence.Configurations;

internal sealed class CollectionConfiguration : IEntityTypeConfiguration<Collection>
{
    public void Configure(EntityTypeBuilder<Collection> builder)
    {
        builder.HasCatalogScope();
        builder.Property(collection => collection.Name).HasMaxLength(255);
        builder.Property(collection => collection.Code).HasMaxLength(255);
        builder.HasOne<Publisher>().WithMany().HasForeignKey(collection => collection.PublisherId);
        builder.HasIndex(collection => new { collection.PublisherId, collection.InstitutionId, collection.Name }).IsUnique().HasFilter(null);
        builder.HasIndex(collection => new { collection.PublisherId, collection.InstitutionId, collection.Code }).IsUnique().HasFilter("[Code] IS NOT NULL");
    }
}
