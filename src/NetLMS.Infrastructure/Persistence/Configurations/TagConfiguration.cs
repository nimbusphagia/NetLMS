using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NetLMS.Domain.Catalog;

namespace NetLMS.Infrastructure.Persistence.Configurations;

internal sealed class TagConfiguration : IEntityTypeConfiguration<Tag>
{
    public void Configure(EntityTypeBuilder<Tag> builder)
    {
        builder.HasCatalogScope();
        builder.Property(tag => tag.Name).HasMaxLength(255);
        builder.HasIndex(tag => new { tag.OrganizationId, tag.InstitutionId, tag.Name }).IsUnique().HasFilter(null);
    }
}
