using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NetLMS.Domain.Catalog;

namespace NetLMS.Infrastructure.Persistence.Configurations;

internal sealed class SubcategoryConfiguration : IEntityTypeConfiguration<Subcategory>
{
    public void Configure(EntityTypeBuilder<Subcategory> builder)
    {
        builder.HasCatalogScope();
        builder.Property(subcategory => subcategory.Name).HasMaxLength(255);
        builder.Property(subcategory => subcategory.Code).HasMaxLength(255);
        builder.HasOne<Category>().WithMany().HasForeignKey(subcategory => subcategory.CategoryId);
        builder.HasIndex(subcategory => new { subcategory.CategoryId, subcategory.InstitutionId, subcategory.Name }).IsUnique().HasFilter(null);
        builder.HasIndex(subcategory => new { subcategory.CategoryId, subcategory.InstitutionId, subcategory.Code }).IsUnique().HasFilter(null);
    }
}
