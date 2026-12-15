using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NetLMS.Domain.Catalog;

namespace NetLMS.Infrastructure.Persistence.Configurations;

internal sealed class SeriesConfiguration : IEntityTypeConfiguration<Series>
{
    public void Configure(EntityTypeBuilder<Series> builder)
    {
        builder.HasCatalogScope();
        builder.Property(series => series.Name).HasMaxLength(255);
        builder.HasOne<Author>().WithMany().HasForeignKey(series => series.AuthorId);
        builder.HasIndex(series => new { series.AuthorId, series.InstitutionId, series.Name }).IsUnique().HasFilter(null);
    }
}
