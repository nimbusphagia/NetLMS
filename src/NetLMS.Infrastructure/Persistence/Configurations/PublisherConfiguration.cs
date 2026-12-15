using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NetLMS.Domain.Catalog;

namespace NetLMS.Infrastructure.Persistence.Configurations;

internal sealed class PublisherConfiguration : IEntityTypeConfiguration<Publisher>
{
    public void Configure(EntityTypeBuilder<Publisher> builder)
    {
        builder.HasCatalogScope();
        builder.Property(publisher => publisher.Name).HasMaxLength(255);
        builder.HasIndex(publisher => new { publisher.OrganizationId, publisher.InstitutionId, publisher.Name }).IsUnique().HasFilter(null);
    }
}
