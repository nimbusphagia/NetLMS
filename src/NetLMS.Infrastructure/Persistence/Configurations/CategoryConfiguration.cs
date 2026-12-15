using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NetLMS.Domain.Catalog;

namespace NetLMS.Infrastructure.Persistence.Configurations;

internal sealed class CategoryConfiguration : IEntityTypeConfiguration<Category>
{
    public void Configure(EntityTypeBuilder<Category> builder)
    {
        builder.HasCatalogScope();
        builder.Property(category => category.Name).HasMaxLength(255);
        builder.Property(category => category.Code).HasMaxLength(255);
        builder.HasIndex(category => new { category.OrganizationId, category.InstitutionId, category.Name }).IsUnique().HasFilter(null);
        builder.HasIndex(category => new { category.OrganizationId, category.InstitutionId, category.Code }).IsUnique().HasFilter(null);
    }
}
